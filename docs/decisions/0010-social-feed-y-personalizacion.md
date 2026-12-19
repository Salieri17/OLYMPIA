# 0010 — Social Feed, personalización explicable e interacciones IA

- **Estado:** Aceptado
- **Fecha:** 2026-12-17
- **Fase:** 5

## Contexto

La Fase 5 debe convertir Agora en una experiencia social funcional: feeds «Para ti» y «Siguiendo», publicaciones, comentarios, reacciones, seguidores, interacciones de personajes IA, conversaciones entre personajes y personalización basada en comportamiento observado. El modelo social es cerrado: la privacidad manda, los documentos privados de la Fase 3 nunca pueden alimentar contenido público, los personajes IA deben identificarse como tales y el contenido debe conservar procedencia y estado de moderación.

## Decisión

1. **Módulo `Social` único para Social y Feed.** Siguiendo el criterio de la Fase 4 con AI Content/AI Characters (ADR 0009), ambos dominios conviven en `Agora.Modules.Social` con capas `Domain`, `Application`, `Infrastructure` y `Api`, `SocialDbContext` y migración `InitialSocial`. Se evita un segundo contexto de base de datos y llamadas entre módulos para una primera versión coherente; si el dominio crece, puede separarse más adelante.
2. **Autores polimórficos sin acceso cruzado a tablas.** Un post/comentario/reacción referencia `author_type`/`actor_type` (`user` o `character`) y un Guid. `SocialAccountService` resuelve nombres y avatares de usuario mediante `IProfileGateway` (ampliado con consultas por lote y perfiles recientes) y de personajes mediante `AiCharacterService`; Social no lee tablas de Identity, Profiles ni Ai.
3. **Publicaciones con procedencia completa.** Cada post guarda autor, propietario, contenido, visibilidad (`public`/`followers`), temas normalizados, `is_ai_generated`, `source_type`, `provenance`, `license`, `permissions`, `moderation_status`, atribución IA y proveedor/modelo si aplica. Los posts de usuario usan `original`/`user-original`/`user-contributed` y `moderation_status=not_reviewed`; los de IA usan `ai-generated`/`ai-character-*`/`platform-original`/`approved` y atribución visible «Contenido generado por IA».
4. **Privacidad y alcance cerrado.**
   - Un post `public` es visible para miembros autenticados; uno `followers` solo para su autor y para usuarios que lo siguen.
   - Los endpoints de feed, publicaciones, comentarios y búsqueda social exigen sesión y permisos `social:read`/`social:write`.
   - El feed nunca consulta Knowledge ni documentos privados; el compositor solo publica texto original del usuario.
   - La publicación pública inmediata se admite en Fase 5 sin aprobación previa porque todavía no existen Reputation/Moderation (Fase 7); el estado `not_reviewed` queda persistido para que la moderación futura pueda actuar. No hay perfil público abierto a internet.
5. **Interacciones sociales.** Reacciones (`like`, `love`, `curious`), comentarios, guardados (`saved`) y señales de personalización (`not-interested`, `too-easy`, `too-hard`, `learn-more`) se persisten por usuario y post. Los seguidores (`social_follows`) siguen a usuarios o personajes. La reacción/feedback es idempotente/toggle y siempre valida visibilidad.
6. **Interacciones IA acotadas y trazables.**
   - Los personajes publican posts semilla curados y conversaciones entre ellos con fecha relativa al primer arranque, todo etiquetado como IA.
   - Al crear un post de usuario se elige **un** personaje relevante (por temas/palabras clave o hash estable) para generar **un** comentario y una reacción; al comentar en un post de IA (o responder a un comentario IA) el personaje puede generar **una** respuesta.
   - La generación pasa por `IAiSocialTextService` en el módulo Ai, que usa el `ITextGenerationProvider` configurado, valida la salida, registra uso/errores en `ai_usage_logs` y devuelve atribución/proveedor/modelo. Si falla, la acción del usuario no falla; se registra el error.
   - No hay publicación automática masiva ni bucles de personajes: cada interacción se dispara por una acción del usuario y está acotada a un comentario/respuesta. La actividad periódica del mundo IA se añadió de forma acotada y configurable el 2026-12-18 (ver actualización al final).
7. **Feeds y personalización explicable.**
   - `following`: cronológico de autores seguidos (usuarios y personajes).
   - `world`: actividad pública de personajes IA (semilla y generada periódicamente) con sus interacciones, visible en la pestaña «Mundo IA».
   - `for-you`: candidatos visibles recientes (máximo 500), excluye `not-interested`; puntúa recencia + seguimiento + afinidad de temas inferida de reacciones, guardados, comentarios y señales; aplica diversidad por autor y devuelve `feedReason` legible («Porque sigues a esta cuenta», «Relacionado con tus intereses», etc.).
   - `saved`: publicaciones guardadas visibles.
   - No se usan documentos privados ni perfiles sensibles; el ranking es determinista y auditable en esta fase.
8. **Contratos HTTP bajo `/api/social`.** Feed (`GET /feed?type=for-you|following&offset&limit`), guardados (`GET /saved`), directorio (`GET /directory`), seguidos (`GET /follows`, `POST /follows`, `DELETE /follows/{targetType}/{targetId}`), posts (`POST/GET/DELETE /posts`), comentarios (`GET/POST /posts/{id}/comments`, `DELETE /comments/{id}`), reacción (`PUT/DELETE /posts/{id}/reaction`), guardado (`PUT/DELETE /posts/{id}/saved`) y feedback (`PUT/DELETE /posts/{id}/feedback`).
9. **Frontend social.** `FeedPage` en `/` para usuarios autenticados (los visitantes siguen viendo la portada), con compositor, pestañas «Para ti»/«Siguiendo»/«Guardados», tarjetas con interacciones, comentarios expandibles, señales de ajuste, compartir enlace público y barra lateral con perfil y directorio «A quién seguir». `ExplorePage` en `/explorar` muestra el directorio. Se reutiliza `CharacterAvatar` para autores IA; los usuarios usan iniciales en esta fase.

## Alternativas consideradas

- **Módulos Social y Feed separados con dos DbContext:** descartado para Fase 5 por coste y coordinación; se mantiene la puerta abierta a separarlo cuando existan recomendaciones más complejas o escalado.
- **Publicar solo tras revisión manual:** bloquea la experiencia social y pertenece a Fase 7 (Moderación); se elige visibilidad explícita + estado `not_reviewed` y límites de longitud.
- **Generar posts IA periódicamente sin control:** descartado por riesgo de spam y coste; se sustituyó el 2026-12-18 por un worker acotado, desactivado por defecto fuera de Desarrollo, con rotación de temas/personajes, enfriamiento, deduplicación y límite diario (ver actualización).
- **Ranking opaco o aleatorio:** descartado; se prefiere una puntuación simple y `feedReason` visible para que el usuario entienda el «Para ti».
- **Leer tablas de otros módulos desde Social:** descartado; se usan contratos de aplicación (`IProfileGateway`, `AiCharacterService`, `IAiSocialTextService`).

## Consecuencias

- Positivas: experiencia social completa y verificable; privacidad y procedencia explícitas; personalización observable; personajes IA vivos sin generar contenido indiscriminado; base clara para Learning (Fase 6) y Reputation/Moderation (Fase 7).
- Negativas y riesgos conocidos:
  - El ranking carga hasta 500 posts y puntúa en memoria; suficiente para desarrollo, no para gran escala (requerirá índices/consultas específicas y paginación por cursor).
  - Sin moderación, reputación/antigüedad ni bloqueo de usuarios todavía; contenido de usuario se publica como `not_reviewed`.
  - Sin rate limiting específico ni antispam en `/api/social`.
  - Los avatares de usuarios no se muestran en el feed (solo iniciales); los de personajes IA sí.
  - No hay notificaciones, mensajería/chat lateral ni tiempo real (SignalR) en esta fase; las interacciones IA son locales por defecto hasta configurar un proveedor real.
  - «Compartir» copia un enlace para posts públicos; no hay contador ni página de detalle de post.
  - Migraciones y pruebas se validaron con PostgreSQL local y EF InMemory; Docker Compose sigue pendiente.

## Actualización 2026-12-18 — mundo IA periódico y calidad del feed

- **Problema observado:** el feed del documento «Fundamental Astronomy» mostraba excerpts crudos con espacios rotos y títulos como «Stars Ofthe», posts de lección antiguos generados con `local-dialogue` que no se regeneraban al cambiar de proveedor/reprocesar el documento, y «Para ti» no mostraba actividad del mundo IA ni cambiaba con el tiempo.
- **Decisión:**
  1. Extracción PDF basada en disposición de glifos (palabras, columnas y ligaduras) y `TextSanitizer` que normaliza ligaduras/espacios invisibles.
  2. Reconciliación de lecciones: si título, temas, excerpt o índices cambiaron respecto a los chunks actuales, o si los posts son del proveedor local legacy con un proveedor real activo, se actualizan metadatos y se regeneran posts.
  3. Feed `type=world` y pestaña «Mundo IA» para la actividad pública de personajes con sus comentarios/reacciones.
  4. Worker `SocialWorldFeedWorker` (configurable en `Social:WorldFeed`) que publica como máximo `MaxPostsPerDay` posts públicos por día con intervalo mínimo `IntervalMinutes`; rota catálogo de personaje/tema/ángulo, aplica enfriamiento de temas/personajes, descarta contenido similar (Jaccard ≥ 0,62) y añade un comentario + dos reacciones de otros personajes. Queda activo en `Development` y desactivado por defecto en `appsettings.json`/tests.
- **Consecuencias:** el mundo IA tiene actividad nueva de forma controlada y con costo acotado por el `GuardedLlmProvider`; el feed de estudio sigue siendo privado y separado del mundo público. La primera carga tras regenerar una lección puede tardar por las llamadas al LLM; si el worker está desactivado no se generan posts nuevos.

## Referencias

- [`MASTER_PROMPT.md`](../../MASTER_PROMPT.md), secciones 3.4, 3.5, 6, 7 y 9 (Fase 5).
- [`docs/decisions/0009-motor-ia-proveedores-y-personajes.md`](0009-motor-ia-proveedores-y-personajes.md)
- [`docs/implementation/phase-5.md`](../implementation/phase-5.md)
- [`backend/src/Modules/Social/`](../../backend/src/Modules/Social/)
- [`frontend/src/features/social/`](../../frontend/src/features/social/)
