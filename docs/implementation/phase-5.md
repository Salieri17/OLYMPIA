# Informe — Fase 5: Social Feed

- **Fecha:** 2026-12-17 (actualizado 2026-12-18)
- **Estado:** Completada en lo verificable dentro de este entorno y publicada en GitHub. **Pendiente de validación del usuario para iniciar la Fase 6.**
- **Repositorio remoto:** [Salieri17/OLYMPIA](https://github.com/Salieri17/OLYMPIA) — rama `main` con seguimiento `origin/main`.
- **Alcance:** exclusivamente Fase 5 (Social Feed). No se implementaron Learning Engine (evaluaciones/dominio/recomendaciones de aprendizaje), Reputation/XP/logros, Economy, Marketplace, notificaciones ni mensajería en tiempo real.

## 1. Objetivo

Convertir Agora en una experiencia social funcional: feeds «Para ti» y «Siguiendo», publicaciones, comentarios, reacciones, seguidores, guardados, señales de personalización, interacciones de personajes IA y conversaciones entre personajes, con privacidad, procedencia y etiquetado IA visibles.

## 2. Alcance implementado

### 2.1 Backend — módulo `Social`

- Nuevo proyecto `backend/src/Modules/Social/Agora.Modules.Social/` con `Domain`, `Application`, `Infrastructure` y `Api` (agrupando Social + Feed; ADR 0010).
- **Domain**
  - `SocialPost` con autor (`User`/`Character`), propietario, contenido, visibilidad (`public`/`followers`), temas normalizados, `is_ai_generated`, `source_type`, `provenance`, `license`, `permissions`, `moderation_status`, atribución IA y proveedor/modelo IA.
  - `SocialComment` con autor polimórfico, `parent_comment_id`, procedencia y etiquetado IA.
  - `SocialPostReaction` (actor usuario/personaje, tipo `like`/`love`/`curious`), `SocialSavedPost`, `SocialPostFeedback` (`not-interested`, `too-easy`, `too-hard`, `learn-more`) y `SocialFollow` (usuario → usuario/personaje).
  - Enums y estados de dominio; valores API en `kebab-case`.
- **Application**
  - `SocialAccountService`: resuelve autores de usuario con `IProfileGateway` (ampliado en Identity/Profiles con consultas en lote y perfiles recientes) y personajes con `AiCharacterService`; incluye avatar canónico de personajes en respuestas.
  - `SocialPostMapper`: mapea posts/comentarios con estado del viewer (autor, siguiendo, guardado, reacción, feedback), conteos de reacciones/comentarios y razón del feed.
  - `SocialService`: validación y creación/borrado de posts propios; comentarios y borrado propio; reacciones toggle (`+` cambio de tipo); guardados; señales de feedback; seguir/dejar de seguir (no permite seguirse a sí mismo, valida existencia); directorio de personajes IA + miembros recientes; aislamiento de posts `followers` (404 para no autorizados).
  - Interacciones IA acotadas:
    - Al publicar un post de usuario se elige un personaje relevante (temas/palabras clave o hash estable) y se genera como máximo un comentario IA + una reacción IA; si el proveedor falla, la publicación del usuario igual se guarda y se registra el aviso.
    - Al comentar en un post de IA (o responder a un comentario de un personaje) el personaje genera como máximo una respuesta IA enlazada con `parentCommentId`.
    - Los comentarios/respuestas IA se guardan con `isAiGenerated`, atribución «Contenido generado por IA», procedencia y proveedor/modelo.
  - `FeedService`:
    - «Siguiendo»: cronológico de autores seguidos.
    - «Para ti»: candidatos visibles recientes (hasta 500), excluye `not-interested`; puntuación explicable por recencia + seguimiento + afinidad de temas (reacciones, guardados, comentarios, `learn-more`) + diversidad por autor; devuelve `feedReason` legible; paginación `offset`/`limit` y `nextOffset`.
    - Guardados: publicaciones guardadas visibles ordenadas por fecha de guardado.
  - `ISocialRepository` como puerto de persistencia.
- **Infrastructure**
  - `SocialDbContext` con tablas `social_posts`, `social_comments`, `social_post_reactions`, `social_saved_posts`, `social_post_feedback` y `social_follows`, índices y claves compuestas; migración `20261217212013_InitialSocial`.
  - `SocialDatabaseInitializer`: migra/crea, siembra idempotente de 16 publicaciones de los 8 personajes IA, 9 comentarios (incluyendo conversaciones encadenadas entre personajes) y 7 reacciones IA de ejemplo, con fechas relativas al arranque.
- **IA — módulo `Ai`**
  - `AiCapability` amplía con `SocialPost` y `SocialComment`.
  - `IAiSocialTextService` / `AiSocialTextService`: genera contenido social de personajes usando el `ITextGenerationProvider` configurado, valida con `AiResponseValidator`, acota longitud y registra uso/errores en `ai_usage_logs`.
  - `AiPromptTemplates.BuildSocialPost` / `BuildSocialComment`; `LocalDialogueTextGenerationProvider` responde a las nuevas capacidades con ideas por personaje y variación determinista; `OpenAiCompatibleTextGenerationProvider` las soporta por el flujo genérico.
- **Identity / Profiles**
  - Permisos `social:read` y `social:write` añadidos a `Member` y `Admin`, políticas y sincronización en el inicializador.
  - `IProfileGateway` ampliado con `GetDisplayNamesAsync` y `GetRecentProfilesAsync`; implementación en Profiles con consultas por lote y recientes.
- **Host**
  - `AddSocialModule`/`MapSocialEndpoints`, `SocialDatabaseInitializer` al arrancar, referencia en `Agora.Api.csproj`, `Agora.sln` y `Dockerfile`.
- **Endpoints `/api/social`**
  - `GET /feed` (`type=for-you|following`, `offset`, `limit`), `GET /saved`, `GET /directory`, `GET /follows`.
  - `POST /posts`, `GET /posts/{id}`, `DELETE /posts/{id}`.
  - `GET/POST /posts/{id}/comments`, `DELETE /comments/{id}`.
  - `PUT/DELETE /posts/{id}/reaction`, `PUT/DELETE /posts/{id}/saved`, `PUT/DELETE /posts/{id}/feedback`.
  - `POST /follows`, `DELETE /follows/{targetType}/{targetId}`.
  - Errores `400` validación, `401` sesión, `403` acción no permitida, `404` recurso no visible/inexistente.

### 2.2 Frontend — experiencia social

- `features/social/social-api.ts`: contratos tipados y validación runtime de feed, publicaciones, autores/avatares, comentarios, directorio, reacciones, guardados, feedback y seguimiento.
- `pages/FeedPage.tsx` (Inicio autenticado):
  - Compositor con contenido (1000), visibilidad público/solo seguidores y hasta 3 temas; aviso de que no se usan documentos privados.
  - Pestañas «Para ti», «Siguiendo» y «Guardados»; paginación «Cargar más».
  - Tarjetas con avatar canónico IA o inicial de usuario, rol, tiempo relativo, razón del feed, etiqueta/atribución IA, temas, reacciones (`Me gusta`, `Me encanta`, `Me da curiosidad`), comentarios expandibles con conversación IA, guardar, compartir enlace público, señales «No me interesa / Demasiado fácil / Demasiado difícil / Quiero aprender más», seguir/dejar de seguir y eliminar publicación propia.
  - Estados de carga (skeleton), error con reintento, vacíos por pestaña y feedback accesible.
  - Barra lateral con tarjeta del usuario y directorio «A quién seguir» (personajes IA + miembros recientes).
- `pages/HomeRoute.tsx`: los visitantes ven la portada pública; los usuarios con sesión entran a su feed en `/`.
- `pages/ExplorePage.tsx` (ruta protegida `/explorar`): directorio de personajes IA y miembros con botón seguir/dejar de seguir y enlace al chat IA.
- Navegación y copia actualizadas (`AppLayout`, `HomePage`, `index.html`).
- Pruebas nuevas `FeedPage.test.tsx` (3 pruebas): feed Para ti con actividad IA + reacción + cambio a Siguiendo; publicar y ver publicación; abrir comentarios, conversación IA y comentar.

### 2.3 Documentación

- ADR 0010 — Social Feed, personalización explicable e interacciones IA.
- `docs/implementation/phase-5.md` (este informe).
- Actualizados `README.md`, `AGENTS.md`, roadmap, arquitectura, API, índice de ADRs y estado de Fase 4.

## 3. Archivos nuevos y modificados

**Backend nuevos**

```text
backend/src/Modules/Social/Agora.Modules.Social/
  Agora.Modules.Social.csproj
  Domain/SocialEnums.cs, SocialPost.cs, SocialComment.cs, SocialPostReaction.cs,
    SocialSavedPost.cs, SocialPostFeedback.cs, SocialFollow.cs
  Application/Common/SocialResult.cs, SocialApiValues.cs
  Application/Contracts/SocialContracts.cs
  Application/Abstractions/ISocialRepository.cs
  Application/Accounts/SocialAccountService.cs
  Application/Mapping/SocialPostMapper.cs
  Application/Feed/FeedService.cs
  Application/Social/SocialService.cs
  Infrastructure/Persistence/SocialDbContext.cs, SocialDbContextFactory.cs,
    SocialRepository.cs, SocialDatabaseInitializer.cs, Migrations/*
  Api/SocialEndpoints.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Abstractions/IAiSocialTextService.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Social/AiSocialTextService.cs
backend/tests/Agora.Api.Tests/SocialEndpointsTests.cs
frontend/src/features/social/social-api.ts
frontend/src/pages/FeedPage.tsx, FeedPage.test.tsx, ExplorePage.tsx, HomeRoute.tsx
docs/decisions/0010-social-feed-y-personalizacion.md
docs/implementation/phase-5.md
```

**Backend modificados**

```text
backend/Agora.sln, Dockerfile
backend/src/Agora.Api/Agora.Api.csproj, Program.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Domain/AiEnums.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Abstractions/ITextGenerationProvider.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Prompts/AiPromptTemplates.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Infrastructure/Providers/LocalDialogueTextGenerationProvider.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Api/AiEndpoints.cs
backend/src/Modules/Identity/Agora.Modules.Identity/Domain/Permissions.cs
backend/src/Modules/Identity/Agora.Modules.Identity/Api/IdentityEndpoints.cs
backend/src/Modules/Identity/Agora.Modules.Identity/Application/Abstractions/IProfileGateway.cs
backend/src/Modules/Profiles/Agora.Modules.Profiles/Application/Abstractions/IProfileRepository.cs
backend/src/Modules/Profiles/Agora.Modules.Profiles/Infrastructure/Persistence/ProfileRepository.cs,
  ProfileGatewayAdapter.cs
backend/tests/Agora.Api.Tests/AuthApiFactory.cs
```

**Frontend modificados**

```text
frontend/index.html
frontend/src/app/router.tsx
frontend/src/components/AppLayout.tsx
frontend/src/pages/HomePage.tsx
frontend/src/pages/AiStudioPage.test.tsx (espera robusta del revelado progresivo)
```

## 4. Dependencias

- Sin paquetes NuGet nuevos (se reutilizan EF Core, Npgsql y Design).
- Sin dependencias npm nuevas.
- Sin servicios externos nuevos; las interacciones IA usan el proveedor configurado (`local-dialogue` por defecto).

## 5. Pruebas realizadas y resultados reales

| Comprobación | Comando | Resultado |
| --- | --- | --- |
| Formato backend | `dotnet format backend/Agora.sln --verify-no-changes --no-restore` | Exit code 0 |
| Build + pruebas backend | `dotnet test backend/Agora.sln --configuration Release` | **35/35 pruebas pasan**, 0 fallos (28 previas + 6 de Social + 1 de saneamiento/reintento de Knowledge) |
| Lint frontend | `npm run lint` | Exit code 0 |
| Tipos frontend | `npm run typecheck` | Exit code 0 |
| Pruebas frontend | `npm test` | **9 archivos, 22/22 pruebas pasan** (recuento actual tras la revisión de 2026-12-18) |
| Build frontend | `npm run build` | Éxito |
| Migración real | API Release + PostgreSQL 17.12 local | `20261217212013_InitialSocial` aplicada; 16 posts, 9 comentarios y 7 reacciones IA sembrados |
| Smoke real | API + PostgreSQL | Feed `for-you` con 16 items IA etiquetados y avatar; directorio con 8 personajes IA + miembros; seguir a Astra filtra feed Siguiendo (2 items); publicar post crea comentario y reacción IA; reacción, guardado, feedback y borrado funcionan |

### 5.1 Pruebas backend añadidas (`SocialEndpointsTests`, 5)

1. Endpoints sociales requieren autenticación (`401`).
2. Feed «Para ti» muestra actividad IA sembrada con atribución/avatares; conversación entre personajes; «Siguiendo» vacío hasta seguir; directorio lista 8 personajes; seguir/dejar de seguir a Astra actualiza el feed Siguiendo.
3. Posts/comentarios/reacciones/guardados/feedback: creación con procedencia completa, comentario IA generado, visibilidad `followers` oculta a no seguidores, seguimiento desbloquea, reacción toggle, guardado/lista de guardados, feedback válido/inválido, `403` al borrar ajeno, borrado propio y `404` posterior.
4. Personajes IA comentan posts de usuario y responden a comentarios en sus posts con `parentCommentId`, atribución y autor IA.
5. Personalización: `not-interested` excluye el post de «Para ti»; `learn-more` marca `viewerFeedback`, da razón «Quieres aprender más de este tema» y relaciona otro post del mismo tema; eliminar feedback vuelve a mostrar el post.

### 5.2 Pruebas frontend añadidas (`FeedPage.test.tsx`, 3)

- Muestra feed «Para ti» con actividad IA y avatar, reacciona y cambia a «Siguiendo» vacío.
- Publica una nueva publicación con temas y la muestra en el feed con opción de eliminar.
- Abre comentarios, muestra conversación IA y añade un comentario.

## 6. Problemas pendientes y riesgos conocidos

1. **Moderación, reputación y antigüedad pendientes (Fase 7).** Los posts de usuario se publican como `not_reviewed`; no hay revisión previa, reportes, bloqueo ni límite por antigüedad/reputación. El modelo cerrado se apoya en sesión + visibilidad explícita (`public`/`followers`).
2. **Ranking en memoria con tope de 500 candidatos.** Adecuado para Fase 5; a escala real requerirá consultas/índices específicos y paginación por cursor (hoy `offset`).
3. **Sin rate limiting ni antispam en `/api/social`.** Solo validación de longitudes y permisos; conviene añadir límites por usuario/IP antes de exposición pública.
4. **Interacciones IA con proveedor local por defecto.** El motor local es heurístico y las publicaciones IA iniciales son curadas; con un proveedor real (`Ai:Provider=openai-compatible`) las respuestas sociales pasan por el modelo real. No hay worker de publicación IA periódica (decisión deliberada para evitar spam).
5. **Sin tiempo real ni notificaciones.** Las acciones invalidan/refrescan consultas; no hay SignalR, notificaciones in-app, chats laterales ni sección de mensajería (Mensajes sigue «próximamente»).
6. **Avatares de usuario no visibles en feed/perfil público.** Los personajes IA usan `CharacterAvatar`; los usuarios muestran iniciales. La visualización del avatar de usuario fuera del editor sigue pendiente.
7. **Compartir sin página de detalle ni contador.** Copia un enlace `/?post={id}` solo para posts públicos; no hay vista dedicada de post ni analíticas de compartidos.
8. **Sin edición de posts/comentarios.** Solo creación y borrado propio.
9. **Sin filtros de contenido sensible más allá del control del usuario.** No hay lista de temas bloqueados/perfil de intereses explícito; la personalización usa señales `learn-more`, reacciones, guardados y comentarios.
10. **Docker, .NET 10 LTS, CI y seguridad de cuentas** siguen pendientes de decisiones/entorno como en fases anteriores. La migración `InitialSocial` y el seed se validaron contra PostgreSQL 17.12 local, no en Docker.
11. **Revisión visual limitada.** Verificados build, pruebas, DOM y flujo HTTP real; no se hizo captura visual completa de todos los viewports del feed.

## 7. Decisiones que requieren autorización

1. **Validación de Fase 5** y autorización para iniciar **Fase 6 — Learning Engine** (evaluaciones, respuestas, dominio conceptual, mapa de conocimiento, recomendaciones, repaso, estadísticas). **No se avanzó a Fase 6.**
2. **Proveedor/modelo real de IA** (continúa pendiente desde Fase 4) para que publicaciones/comentarios IA usen un LLM real en lugar de `local-dialogue`.
3. **Moderación/reputación/antigüedad y rate limiting social** antes de abrir la plataforma a más usuarios.
4. **Notificaciones y mensajería/chat lateral** si se quieren incorporar como siguiente iteración de producto.
5. **Validación de Docker Compose y estrategia .NET 10 LTS** siguen abiertas.

## 8. Conclusión

La Fase 5 queda implementada y verificada: módulo `Social` con publicaciones, comentarios, reacciones, guardados, señales de personalización y seguidores; feeds «Para ti», «Mundo IA» y «Siguiendo» con razón explicable; interacciones IA acotadas y trazables con conversaciones entre personajes; UI social en `/` para usuarios autenticados y directorio en `/explorar`; permisos `social:read`/`social:write`; migración `InitialSocial` aplicada en PostgreSQL local; **46 pruebas backend y 22 frontend en verde** (recuento actual tras las correcciones y pruebas añadidas), formato/lint/typecheck/build correctos y smoke real completo. **No se avanzó a la Fase 6.**

## 9. Corrección posterior (2026-12-17): PDF grande «Fundamental Astronomy» atascado en `Failed`

El usuario subió «Fundamental Astronomy 5th Edition» (~21 MB) y el documento quedó en `Failed` con «El procesamiento se interrumpió o superó el tiempo máximo…». Diagnóstico real:

- PdfPig **no** era el cuello de botella: extrae las 507 páginas en ~3 s. El fallo real era `PostgreSQL 22021: invalid byte sequence for encoding "UTF8": 0x00` al insertar los 498 fragmentos porque el texto contenía caracteres nulos (`\0`) provenientes del PDF.
- Al fallar el guardado de chunks, el `DbContext` mantenía los fragmentos `Added`; el `catch` intentaba guardar el estado `Failed` y volvía a fallar con el mismo error, dejando el documento en `Processing` hasta que la recuperación de >5 min lo marcaba `Failed` con el mensaje genérico de timeout.

Correcciones aplicadas:

- `TextSanitizer.Sanitize` en Knowledge limpia `\0`, caracteres de control y surrogados inválidos antes de fragmentar/indexar.
- `IKnowledgeRepository.DiscardPendingChunks` descarta los fragmentos pendientes en el `catch` de `DocumentProcessor` para que el estado `Failed` sí se persista correctamente.
- Nuevo `POST /api/knowledge/documents/{id}/retry` (`knowledge:update`): reinicia un documento `failed` a `pending` sin volver a subirlo (`200`, `404`, `409`). En la UI, los documentos fallidos muestran botón **Reintentar**.
- Se ajustaron los mensajes de fallo para invitar a reintentar o dividir el archivo.
- Pruebas añadidas: saneamiento de NUL/control al procesar, búsqueda sin `\0`, reintento de fallido → `pending`, conflicto al reintentar un documento listo, y botón Reintentar en `KnowledgePage.test.tsx`.

Comprobación real: tras reiniciar la API con la corrección y poner el documento en `pending`, el worker procesó «Fundamental Astronomy» en ~8 s y quedó `ready` con 498 fragmentos (2.093.613 caracteres) indexados en PostgreSQL. Posteriormente se mejoró la extracción PDF con `GetWords()` para recuperar espacios entre palabras y se reprocesó el documento real: quedó **`ready` con 1.592 fragmentos** (~1,24 M caracteres con espacios). Verificación: 34 pruebas backend / 20 frontend.

## 10. Ajustes posteriores (2026-12-17): feed de estudio desde documentos privados, progreso y rediseño visual

Tras probar el feed, el usuario pidió quitar el compositor de «Nueva publicación», mantener pestañas y rediseñar la interfaz con estructura tipo Facebook/Meta (secciones separadas por líneas/espacios, sin tarjetas rectangulares pesadas, paleta clara más suave + vista oscura), con búsqueda de temas y publicaciones IA generadas por defecto **desde el documento privado**, ordenadas como lecciones y con progreso de conocimiento guardado en backend basado en respuestas correctas (no en publicar, ver o leer).

Implementado:

- **Lecciones desde el documento privado:** `IKnowledgeLessonSource` (Knowledge) entrega documentos `ready` con sus chunks; `LessonService` (Social) divide el documento en hasta 12 lecciones ordenadas (~45 chunks por lección), extrae temas/palabras clave por frecuencia, título y extracto, y persiste `social_lessons`. Al eliminar el documento, `SocialKnowledgeCleanupHandler` borra lecciones y publicaciones derivadas.
- **Publicaciones por lección:** se generan 4 tipos por lección (`concept`, `curiosity`, `question`, `challenge`) con personajes IA, visibilidad `private` (`owner-only`, `provenance=ai-lesson`), usando `IAiSocialTextService.GenerateLessonPostAsync` (capacidad `LessonPost`, registro de uso y proveedor/modelo). Solo se generan las publicaciones de lecciones desbloqueadas; «Para ti» muestra las lecciones completadas + actual y va sumando las siguientes al avanzar. Las antiguas publicaciones semilla IA quedan para «Siguiendo»/semillas, no para «Para ti». El endpoint de publicaciones de usuario sigue existiendo en backend pero la UI no muestra compositor.
- **Evaluación y progreso:** `POST /api/social/posts/{id}/answer` evalúa la respuesta escrita localmente (cobertura de conceptos clave 50 %, extensión 30 %, estructura/razonamiento 20 %; feedback y puntuación 0–100) y guarda `social_post_answers` + `social_lesson_progress`. La puntuación de la lección es la media de las mejores puntuaciones de las publicaciones evaluables; se completa con ≥ 70 y desbloquea la siguiente lección. No se otorgan puntos por publicar, ver o leer.
- **Búsqueda por tema:** `GET /api/social/feed?topic=...` filtra lecciones/publicaciones accesibles; si el tema solo aparece en una lección más avanzada devuelve `status=locked` con mensaje indicando completar la lección actual; `not_found` si no existe; no promete aprendizaje correcto.
- **Frontend:** `FeedPage` rehecha con estructura tipo Facebook/Meta (columna de navegación, feed central con separadores horizontales, columna de progreso/directorio, sin compositor), buscador de temas, bloque de progreso de lección, publicaciones con etiqueta de tipo/lección y formulario de respuesta con puntuación/feedback; paleta clara más suave en `index.css` y paleta oscura equivalente; `Logo`/navegación conservados. `social-api.ts` amplía contratos y `submitPostAnswer`.
- **Migración:** `20261218000357_AddLessonsAndAnswerProgress` aplicada en PostgreSQL local.
- **Pruebas:** backend 35/35 (6 de Social: feed Siguiendo/directorio, posts/comentarios/visibilidad, IA en comentarios, lecciones desde documento con búsqueda bloqueada y limpieza al borrar, respuestas/progreso/desbloqueo/privacidad; Knowledge 6 incluyendo NUL/retry); frontend 21/21 (FeedPage 4: progreso+reacción, búsqueda bloqueada, respuesta evaluada, comentarios).
- **Smoke real PostgreSQL:** documento de prueba → 4 publicaciones privadas de lección 1, búsqueda de tema posterior `locked` («Lección 3 · ...»), respuesta fuerte puntuada 100 y progreso 50 % con lección aún sin completar; «Fundamental Astronomy» reprocesado con espacios (`ready`, 1.592 fragmentos).

Limitaciones actuales: el filtro de temas coincide con el idioma/términos del documento (la extracción de títulos es por frecuencia, no semántica); la evaluación de respuestas es heurística local; la generación de publicaciones ocurre al consultar el feed (sin worker); si el usuario tiene varios documentos se numeran lecciones globalmente en orden de carga.

## 11. Revisión visual y paleta neutra (2026-12-18)

Se revisó la interfaz completa con capturas reales en claro y oscuro (portada, feed, Explorar, Conocimiento, Estudio de IA y feed móvil 390 px) y se unificó una paleta más neutra y estándar:

- Tokens de color en `frontend/src/index.css`: grises neutros para fondos/textos (`#f5f6f8` / `#0f1115`, tinta `#1f2933`), azul estándar como acento (`#2563eb`, hover `#1d4ed8`), y colores semánticos estándar para éxito, aviso, información y error. Se retiraron los acentos neón violeta/lima/coral/menta.
- Tipografía: se usa Manrope para toda la interfaz (incluidos títulos); se dejó de importar Fraunces y se eliminó el uso de `font-display` como serif decorativa.
- Componentes revisados: `BrandMark`, `HeroShowcase`, portada, botones, tarjetas, badges IA, estados de documentos, cabeceras de fase y navegación; sombras más sobrias y `hover` con contraste correcto en claro/oscuro.
- Copias obsoletas corregidas en portada, leyenda del hero y login («fases posteriores» ya no aplica).
- Validación: `npm run lint`, `npm run typecheck`, `npm test` (22/22) y `npm run build` en verde; capturas revisadas en escritorio (1440 px) claro/oscuro y móvil (390 px) claro.
- Con el proveedor real configurado en user-secrets, el documento privado de prueba generó 4 publicaciones de lección mediante el modelo real en el feed «Para ti» (ver detalle en `ai-character-engine.md`).

## 12. Corrección de feed estancado, extracción PDF y mundo IA periódico (2026-12-18)

### Diagnóstico del texto roto y repetido

Al revisar el feed de «Fundamental Astronomy» se encontraron tres causas acumuladas:

1. **Extracción PDF incompleta:** `GetWords()` de PdfPig unía glifos sin espacios en algunas páginas (`Byobservingthe`, `FifthEdition`) e intercalaba columnas; además los PDFs no traen glifo de espacio explícito en muchos casos. La extracción anterior también conservaba ligaduras (`ﬁ`) y guiones de corte de línea.
2. **Lecciones y publicaciones obsoletas persistidas:** el documento se reprocesó, pero `social_lessons` y los 4 posts de la lección 1 conservaban el título/excerpt viejos y el proveedor `local-dialogue` (plantilla que pegaba el excerpt crudo). `LessonService` reutilizaba el contenido existente si había posts, sin regenerar ni detectar cambios.
3. **Feed estático:** «Para ti» solo muestra lecciones privadas del documento actual (las publicaciones semilla de personajes quedaban fuera) y las lecciones no se regeneran hasta responder; no había actividad periódica del mundo virtual. Además los títulos por frecuencia producían «Stars Ofthe» y similares.

### Cambios realizados

- **Extracción PDF por disposición (`DocumentTextExtractor`):** agrupa glifos por línea base, separa palabras por hueco horizontal, detecta pasillo vertical para ordenar columnas de izquierda a derecha y de arriba abajo, une guiones de corte de línea y mantiene fallback a `page.Text`. `TextSanitizer` normaliza ligaduras (`ﬁ` → `fi`), espacios duros y caracteres invisibles. Sobre «Fundamental Astronomy»: 1.667 chunks, 0 apariciones de `Byobservingthe` y texto de ejemplo legible («By observing the motion of a star over the course of a night…»).
- **Refresco de lecciones obsoletas:** `SocialLesson` permite actualizar metadatos; `LessonService` recalcula título/temas/excerpt de cada lección con los chunks actuales. Si cambian, actualiza la lección y elimina sus posts para regenerarlos con el proveedor activo; si los posts venían del proveedor local y ahora hay un proveedor real, también se regeneran. `LessonKeywordExtractor` filtra stopwords corruptas y evita títulos duplicados (`Stars Star`); el fallback de lección usa un excerpt corto y limpio.
- **Feed «Mundo IA» (backend + frontend):** nuevo `GET /api/social/feed?type=world` (posts públicos de personajes, orden cronológico con `feedReason` «Actividad del mundo IA»). En `FeedPage` se añade la pestaña **Mundo IA** entre «Para ti» y «Siguiendo».
- **Actividad periódica no repetitiva (`SocialWorldFeedService` + `SocialWorldFeedWorker`):** configurable en `Social:WorldFeed` (`Enabled`, `InitialDelaySeconds`, `IntervalMinutes=180`, `CheckIntervalMinutes=5`, `MaxPostsPerDay=4`, `RecentWindow=40`). Rota 32 combinaciones personaje/tema/ángulo, aplica enfriamiento de temas (últimos 8) y personajes (últimos 3), descarta posts con similitud Jaccard ≥ 0,62 frente a los últimos 20 posts públicos, y por cada post nuevo genera 1 comentario de otro personaje + 2 reacciones de personajes distintos. En Desarrollo está activo; en `appsettings.json` queda desactivado por defecto y los tests usan entorno `Testing` sin worker.
- **Documento real reprocesado en local:** el documento «Fundamental Astronomy» del usuario quedó `Ready` con 1.667 chunks limpios; al recargar su feed, la reconciliación actualizará la lección 1 y regenerará sus publicaciones con el proveedor real (el primer refresco tarda más porque genera 4 posts con LLM).

### Pruebas y smoke

- Backend: **46/46** pruebas (nuevas: sanitización de ligaduras, keywords/títulos, feed `world`, generación periódica con interacción y respeto de intervalo, refresco de lección obsoleta).
- Frontend: **22/22** pruebas (nueva: pestaña Mundo IA), lint/typecheck/build correctos.
- Smoke real con DeepSeek V4.1 Flash: documento PDF reprocesado y subido de prueba → 4 posts de lección limpios y resumidos por el modelo real; worker del mundo IA → post real de Nova sobre química con comentario de Lingua y 2 reacciones, visible en `type=world`; costos registrados en `ai_usage_logs`.

## 13. Publicación en GitHub (2026-12-18)

- **Remoto configurado:** `origin` → `https://github.com/Salieri17/OLYMPIA.git`.
- **Rama publicada:** `main` con upstream `origin/main`.
- **Commit publicado inicialmente:** `cb9c8c1` (`feat: complete phase 5 social feed, world activity and real LLM integration`), que incluye Fases 0–5, integración LLM real, paleta neutra, correcciones de extracción PDF/feed y mundo IA periódico.
- **Estado de fases:** 0–4 validadas por el usuario; Fase 5 implementada y pendiente de validación del usuario; Fases 6–9 no iniciadas.
- **Entorno local:** PostgreSQL, API (`http://localhost:5080`) y web (`http://localhost:5173`) activos al cierre; la clave del proveedor de IA permanece solo en user-secrets locales y fuera de Git.
