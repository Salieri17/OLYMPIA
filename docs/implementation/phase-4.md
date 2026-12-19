# Informe — Fase 4: AI Engine

- **Fecha:** 2026-12-16
- **Estado:** Completada y validada por el usuario. **Fase 5 — Social Feed implementada (pendiente de validación; ver [phase-5.md](phase-5.md)).**
- **Alcance:** exclusivamente Fase 4. No se implementaron feed social, publicaciones comunitarias, aprendizaje adaptativo, economía ni marketplace.

## 1. Objetivo

Incorporar generación educativa (explicaciones y quizzes) con validación, abstracción de proveedores, registro de uso/errores/latencia, y personajes IA funcionales con identidad canónica, memoria acotada, relaciones y etiquetado IA, usando de forma privada el conocimiento del usuario cuando se seleccione un documento.

## 2. Incidencia previa: PDF grande atascado en `Processing`

El documento **«Fundamental Astronomy»** (PDF de ~21 MB) subido por el usuario quedó en estado `Processing` desde las 11:45 porque PdfPig se bloqueó en ese PDF (proceso sin CPU y sin avanzar).

Correcciones aplicadas:

- **Timeout de extracción de 120 s** en `DocumentProcessor`: si la extracción se bloquea, el documento pasa a `failed` con motivo claro en vez de quedar colgado indefinidamente.
- **Recuperación al arrancar** en `KnowledgeDatabaseInitializer`: documentos que llevan más de 5 minutos en `Processing` se marcan como `failed` con mensaje «El procesamiento se interrumpió o superó el tiempo máximo…».
- Al reiniciar la API con la Fase 4, ese documento pasó automáticamente a `failed` con ese motivo visible en la UI. El usuario puede eliminarlo y volver a subirlo dividido o en un PDF más ligero.

### 2.1 Ajustes posteriores a la primera validación

- **Timeout PDF real:** la extracción PDF síncrona de PdfPig bloqueaba el hilo del worker antes de que `WaitAsync` pudiera actuar. Ahora `DocumentTextExtractor` ejecuta la extracción PDF dentro de `Task.Run` para que el timeout de 120 s funcione, y el worker además recupera cada minuto documentos que lleven >5 min en `Processing`. El documento atascado del usuario quedó en `Failed` con motivo visible.
- **Reglas de personajes en Markdown:** nueva carpeta backend `Prompts/Shared/rules.md` + `Prompts/Characters/<code>.md` (8 personajes) cargada por `FileCharacterPromptCatalog`; incluye edad, personalidad, tono, reacciones, límites y ejemplos. `AiPromptTemplates` inyecta esas reglas en el prompt de sistema.
- **Proveedor real opcional:** `OpenAiCompatibleTextGenerationProvider` para OpenAI/Ollama/LM Studio/vLLM mediante `Ai:Provider=openai-compatible`, `Ai:OpenAiCompatible:BaseUrl`, `ApiKey`, `Model`, `Temperature`, `MaxTokens`; por defecto sigue `local-template` sin claves.
- **Respuestas locales menos rígidas:** el proveedor local detecta saludos, críticas, respuestas cortas y preguntas de edad/identidad, evita repetir plantillas y usa una voz por personaje.
- **Mismo motor de cuerpo para personajes IA:** nueva migración `AddCharacterAvatarSpecs` añade edad y códigos de cuerpo/rostro/traje/complementos/colores/material/animación a `ai_characters`; el inicializador sincroniza la identidad canónica y `CharacterAvatar` reutiliza `AvatarPreview` del motor de avatares de usuario.

## 3. Alcance implementado

### 3.1 Backend — módulo `Ai`

- Nuevo proyecto `backend/src/Modules/Ai/Agora.Modules.Ai/` con `Domain`, `Application`, `Infrastructure` y `Api`, que agrupa AI Content y AI Characters en Fase 4 (ADR 0009).
- **Abstracción de proveedor**
  - `ITextGenerationProvider` con petición estructurada (capacidad, prompts de backend, contexto, parámetros de personaje) y respuesta con proveedor/modelo/unidades.
  - `LocalTemplateTextGenerationProvider` (`local-template` / `agora-local-template-v1`): proveedor local determinista de desarrollo por plantillas; no usa claves ni red. Sustituible por un adaptador real sin tocar Application/API.
  - Prompts de sistema y usuario en backend (`AiPromptTemplates`), nunca en frontend.
- **Generación y validación**
  - Explicaciones: `AiContentService.GenerateExplanationAsync`; verifica tema/documento/nivel, recupera contexto privado opcional vía `IKnowledgeContextService` (búsqueda filtrada por propietario y `documentId`), valida JSON (título, explicación, 1–6 puntos clave) y devuelve fuentes privadas usadas.
  - Quizzes: `GenerateQuizAsync`; 1–5 preguntas, 4 opciones distintas, `correctIndex` 0–3 y explicación por pregunta; valida estructura exacta y número de preguntas.
  - `AiResponseValidator`: todas las salidas se validan; si fallan se responde `502 ProblemDetails` y se registra el error, sin devolver contenido inválido.
  - `ai_usage_logs`: registro de usuario, capacidad, proveedor, modelo, éxito, latencia ms, unidades entrada/salida, costo estimado (0 con proveedor local), error y fecha, tanto en éxitos como en fallos.
- **Personajes IA canónicos**
  - 8 personajes sembrados idempotentemente (`Astra`, `Lumi`, `Verso`, `Bit`, `Nova`, `Terra`, `Lingua`, `Orion`) con nombre, rol, tagline, descripción, personalidad, estilo, saludo, relaciones canónicas, forma visual, colores y motivo; identidad fija no editable y `isAi: true`.
  - `AiCharacterService`: listado/detalle, conversación, chat y borrado de conversación.
  - **Memoria acotada**: últimos 8 mensajes usados como contexto, 3 recuerdos más recientes en el prompt, máximo 5 recuerdos guardados por usuario/personaje (se eliminan los más antiguos); resumen simple del mensaje del usuario.
  - **Relaciones**: familiaridad 0–100 (+2 por interacción), contador de interacciones, última interacción, nivel (`nuevo`, `conocido`, `cercano`, `de-confianza`).
  - **Aislamiento por usuario**: conversaciones, memorias y relaciones filtran por `UserId`; otro usuario no ve las ajenas.
  - **Borrado**: `DELETE /api/ai/characters/{id}/conversation` elimina mensajes, memorias y relación del usuario con ese personaje.
- **Persistencia**: `AiDbContext` con tablas `ai_characters`, `ai_messages`, `ai_memories`, `ai_relationships`, `ai_usage_logs` y migración `InitialAi` (aplicada en PostgreSQL local).
- **Permisos**: `ai:read` y `ai:use` añadidos a `Member` y `Admin` y sincronizados en el inicializador; políticas registradas.
- **Endpoints**
  - `POST /api/ai/explanations` (`ai:use`)
  - `POST /api/ai/quizzes` (`ai:use`)
  - `GET /api/ai/characters` y `GET /api/ai/characters/{id}` (`ai:read`)
  - `GET /api/ai/characters/{id}/conversation` (`ai:read`)
  - `POST /api/ai/characters/{id}/chat` y `DELETE /api/ai/characters/{id}/conversation` (`ai:use`)
- **Knowledge**: `IKnowledgeContextService` expuesto desde `KnowledgeService`; `SearchKnowledgeRequest` admite `DocumentId` opcional para acotar fuentes; todo sigue filtrado por propietario.

### 3.2 Frontend — Estudio de IA

- `features/ai/ai-api.ts`: contratos y validación runtime de explicaciones, quizzes, personajes, conversaciones, relaciones y chat.
- `features/ai/CharacterAvatar.tsx`: avatar canónico por personaje que reutiliza el mismo motor modular `AvatarPreview` de los avatares de usuario (`bodyCode`, `faceCode`, `outfitCode`, complementos, colores, material y animación canónicos), con insignia visible `IA`.
- `pages/AiStudioPage.tsx` (ruta protegida `/ia`, accesible desde perfil «Abrir estudio de IA» y portada):
  - **Explicaciones**: tema, documento privado listo opcional, nivel; resultado con etiqueta visible de IA, puntos clave, fuentes usadas y proveedor/modelo.
  - **Quizzes**: tema, documento opcional, dificultad, 1–5 preguntas; render de preguntas, corrección local con puntuación y explicación por pregunta, etiqueta IA.
  - **Personajes IA**: selector de los 8 personajes con avatar canónico e insignia IA; ficha de personalidad/estilo/relaciones canónicas; chat con historial, estado de relación y recuento de recuerdos; botón para borrar conversación/memoria; errores, carga y estados vacíos.
- Navegación y copia actualizadas a Fase 4 (`HomePage`, `ProfilePage`, `AppLayout`, `index.html`).
- Pruebas nuevas: `AiStudioPage.test.tsx` (explicación etiquetada; personajes/chat/actualización de conversación).

### 3.3 Documentación

- ADR 0009 — Motor de IA desacoplado, contenido validado y personajes canónicos.
- `docs/implementation/phase-4.md` (este informe).
- Actualizados `README.md`, `AGENTS.md`, roadmap, arquitectura, API e índice de ADRs.

## 4. Archivos nuevos y modificados

**Backend nuevos**

```text
backend/src/Modules/Ai/Agora.Modules.Ai/
  Agora.Modules.Ai.csproj
  Domain/AiEnums.cs, AiCharacter.cs, AiConversationMessage.cs, AiCharacterMemory.cs,
    AiCharacterRelationship.cs, AiUsageLog.cs
  Application/Abstractions/ITextGenerationProvider.cs, IAiRepository.cs
  Application/Common/AiResult.cs
  Application/Contracts/AiContracts.cs
  Application/Prompts/AiPromptTemplates.cs
  Application/Validation/AiResponseValidator.cs
  Application/Content/AiContentService.cs
  Application/Characters/AiCharacterService.cs
  Infrastructure/Persistence/AiDbContext.cs, AiDbContextFactory.cs, AiRepository.cs,
    AiDatabaseInitializer.cs, Migrations/*
  Infrastructure/Providers/LocalTemplateTextGenerationProvider.cs
  Api/AiEndpoints.cs
backend/tests/Agora.Api.Tests/AiEndpointsTests.cs
frontend/src/features/ai/ai-api.ts, CharacterAvatar.tsx
frontend/src/pages/AiStudioPage.tsx, AiStudioPage.test.tsx
docs/decisions/0009-motor-ia-proveedores-y-personajes.md
docs/implementation/phase-4.md
```

**Backend modificados**

```text
backend/Agora.sln
backend/Dockerfile
backend/src/Agora.Api/Agora.Api.csproj
backend/src/Agora.Api/Program.cs
backend/src/Modules/Identity/Agora.Modules.Identity/Domain/Permissions.cs
backend/src/Modules/Identity/Agora.Modules.Identity/Api/IdentityEndpoints.cs
backend/src/Modules/Knowledge/Agora.Modules.Knowledge/Application/KnowledgeService.cs
backend/src/Modules/Knowledge/Agora.Modules.Knowledge/Application/DocumentProcessor.cs
backend/src/Modules/Knowledge/Agora.Modules.Knowledge/Application/Contracts/KnowledgeContracts.cs
backend/src/Modules/Knowledge/Agora.Modules.Knowledge/Application/Abstractions/IKnowledgeRepository.cs,
  IKnowledgeContextService.cs
backend/src/Modules/Knowledge/Agora.Modules.Knowledge/Infrastructure/Persistence/KnowledgeRepository.cs,
  KnowledgeDatabaseInitializer.cs
backend/src/Modules/Knowledge/Agora.Modules.Knowledge/Api/KnowledgeEndpoints.cs
backend/tests/Agora.Api.Tests/AuthApiFactory.cs
```

**Frontend modificados**

```text
frontend/index.html
frontend/src/app/router.tsx
frontend/src/components/AppLayout.tsx
frontend/src/pages/HomePage.tsx
frontend/src/pages/ProfilePage.tsx
```

**Documentación modificada**

```text
README.md
AGENTS.md
docs/decisions/README.md
docs/architecture/overview.md
docs/api/README.md
docs/product/roadmap.md
```

## 5. Dependencias

- Sin paquetes NuGet nuevos (se reutilizan EF Core, Npgsql y Design).
- Sin dependencias npm nuevas.
- Sin claves ni servicios externos de IA: el proveedor local no requiere red.

## 6. Pruebas realizadas y resultados reales

| Comprobación | Comando | Resultado |
| --- | --- | --- |
| Formato backend | `dotnet format backend/Agora.sln --verify-no-changes --no-restore` | Exit code 0 |
| Build + pruebas backend | `dotnet test backend/Agora.sln --configuration Release` | **25/25 pruebas pasan**, 0 fallos, sin warnings |
| Lint frontend | `npm run lint` | Exit code 0 |
| Tipos frontend | `npm run typecheck` | Exit code 0 |
| Pruebas frontend | `npm test` | **8 archivos, 15/15 pruebas pasan** |
| Build frontend | `npm run build` | Éxito; 98 módulos; JS 455.95 kB (132.58 kB gzip), CSS 56.22 kB (13.27 kB gzip) |
| Migración real | API + PostgreSQL local | `ai_characters` con 8 personajes y tablas `ai_messages`, `ai_memories`, `ai_relationships`, `ai_usage_logs` creadas |
| Smoke real IA | proxy Vite + API | Explicación `ai=True`/3 puntos; quiz 2 preguntas/4 opciones; chat con Astra (`conocido`, familiaridad 2, 1 interacción); conversación 2 mensajes/1 recuerdo; borrado `204` |

### 6.1 Pruebas backend añadidas (`AiEndpointsTests`, 6)

1. Endpoints de IA requieren autenticación.
2. Listado de 8 personajes canónicos con `isAi`, identidad visual y relaciones; detalle y 404 para ID desconocido.
3. Explicación validada y etiquetada como IA; registro de uso exitoso con latencia/unidades/costo 0.
4. Explicación apoyada en documento privado procesado: devuelve ese documento como fuente y usa su contenido.
5. Quiz con 3 preguntas/4 opciones válidas; validaciones de número de preguntas, tema ausente y nivel inválido.
6. Chat de personaje: validación de mensaje vacío, 6 interacciones con familiaridad/nivel esperados, memoria acotada a 5, aislamiento de conversación entre usuarios, borrado completo y 6 logs de uso.

### 6.2 Pruebas frontend añadidas (2)

- `AiStudioPage`: genera explicación, muestra etiqueta de IA, puntos clave y datos del proveedor.
- `AiStudioPage`: carga personajes IA con avatar canónico, envía mensaje, refresca la conversación y muestra relación/recuerdos.

## 7. Problemas pendientes y riesgos conocidos

1. **Proveedor local, no IA generativa real.** `LocalTemplateTextGenerationProvider` es determinista y por plantillas; las explicaciones/quizzes son funcionales pero básicos y las respuestas de personaje son guiones. Falta decidir e integrar un proveedor/modelo real (claves, presupuesto, política de datos) detrás de `ITextGenerationProvider`.
2. **Embeddings de conocimiento siguen siendo léxicos** (`local-hash-384-v1`); conviene sustituirlos por un modelo real usando el puerto `IEmbeddingProvider` en la misma fase de proveedor.
3. **Sin generación de publicaciones para feed ni persistencia de explicaciones/quizzes**: se devuelven al cliente y solo se registra el uso; las publicaciones llegarán en Fase 5/7.
4. **Sin moderación de contenido IA ni rate limiting específico en `/api/ai`**: añadir antes de exposición pública.
5. **Costos/uso sin panel de administración:** los logs están en base de datos; el costo es 0 con el proveedor local y los adaptadores reales deberán calcularlo.
6. **Memoria/relaciones heurísticas:** resumen truncado del mensaje y familiaridad fija +2; no hay olvido programado por antigüedad salvo el límite de 5.
7. **Identidad visual 2D canónica:** SVG por especificaciones sembradas; sin assets 3D ni animaciones propias por personaje.
8. **PDF problemáticos:** el PDF de 21 MB del usuario quedó fallido tras el bloqueo de PdfPig; se añadió timeout de 120 s y recuperación de estados `Processing` >5 min, pero siguen sin OCR ni extracción robusta para todos los PDFs.
9. **Docker, .NET 10 LTS, CI y seguridad de cuentas** siguen pendientes de decisiones/entorno como en fases anteriores.
10. **Revisión visual limitada:** verificados build, pruebas, DOM y flujo HTTP real; no se hizo revisión visual completa con capturas de todos los viewports de `/ia`.

## 8. Decisiones que requieren autorización

1. **Inicio de la Fase 5 — Social Feed** (feed Para ti/Siguiendo, publicaciones, comentarios, reacciones, seguidores, interacciones IA, personalización, UI tipo red social con chats laterales en escritorio y sección separada en móvil, notificaciones y evolución de lecciones/unidades). **No se avanzó a Fase 5.**
2. **Proveedor/modelo real de IA y embeddings** (proveedor, modelo, claves, presupuesto, límites, política de datos privados).
3. **Moderación y límites de uso de IA** antes de abrir contenido generado a más usuarios.
4. **Validación de Docker Compose** con `pgvector/pgvector:pg17`.
5. **Estrategia .NET 10 LTS** y gestión de roles/administrador.

## 9. Conclusión

La Fase 4 queda implementada y verificada: módulo `Ai` con proveedor desacoplado y adaptador local documentado como limitación, explicaciones y quizzes validados, etiquetado IA, registro de uso, 8 personajes canónicos con memoria acotada, relaciones, aislamiento, borrado y UI `/ia`; 25 pruebas backend y 15 frontend en verde, migración aplicada y flujo real completo verificado contra PostgreSQL local. Además se corrigió el bloqueo del PDF grande con timeout y recuperación de documentos atascados. **No se avanzó a la Fase 5.**

## 10. Ajustes posteriores (2026-12-17): conversación casual, espera/revelado progresivo y apariencia de personajes

Tras la validación de la Fase 4, el usuario señaló que las conversaciones sonaban robóticas, que la respuesta aparecía de golpe y que algunos personajes se veían en negro o sin modelo. Se corrigieron antes de iniciar la Fase 5:

### 10.1 Conversación de personajes

- **Proveedor local renovado:** `LocalDialogueTextGenerationProvider` (`local-dialogue` / `agora-local-dialogue-v2`) sustituye a `LocalTemplateTextGenerationProvider`. Usa un motor por intención y persona con variación para evitar repetir respuestas: saludos, cómo estás, gratitud, despedida, identidad/edad/IA, capacidades, emociones positivas/negativas, cumplidos, críticas, chistes, anécdotas, actividad, gustos, opiniones, preguntas, respuestas cortas sí/no, gustos/planes del usuario, charla cotidiana y recuerdos. Sigue siendo un proveedor local sin red y **no un LLM real**; las explicaciones y quizzes continúan siendo plantillas deterministas.
- **Historial multi-turno tipado:** `AiCharacterDialogueContext` usa `AiDialogueTurn` (`user`/`assistant`). `OpenAiCompatibleTextGenerationProvider` envía el historial reciente como mensajes separados `system`/`user`/`assistant` y el contexto de personalidad, relación y recuerdos en el prompt de sistema, para que un modelo real mantenga el hilo. Se añadieron pruebas unitarias del payload enviado.
- **Prompts más naturales:** `Prompts/Shared/rules.md` y `AiPromptTemplates.BuildCharacterDialogue` refuerzan tono de chat, longitud variable, evitar listas/muletillas y recitar recuerdos.
- **Proveedor real documentado:** `README.md` explica cómo activar `Ai:Provider=openai-compatible` con OpenAI/Ollama/LM Studio (`Ai:OpenAiCompatible:BaseUrl`, `ApiKey`, `Model`, `Temperature`, `MaxTokens`) sin versionar claves. No había credenciales externas configuradas en el entorno, por lo que la verificación real se hizo con el proveedor local.

### 10.2 Experiencia de chat (frontend)

- `AiStudioPage` muestra el mensaje del usuario de forma optimista, un indicador visual y accesible «{personaje} está escribiendo…» con puntos animados y una **espera mínima de 1 s**, y después revela la respuesta de forma progresiva con chunking (~60 ticks máx., 24 ms) y cursor parpadeante.
- Se respeta `prefers-reduced-motion` (la respuesta se muestra completa), hay autoscroll, se bloquean envío/borrado/cambio de personaje mientras se responde, y si el envío falla se restaura el texto al campo. La caché de conversación se actualiza de forma optimista y se invalida/refresca en segundo plano.

### 10.3 Apariencia canónica de personajes (corrección del negro)

- **Causa raíz:** las filas sembradas antes de `AddCharacterAvatarSpecs` quedaron con `body_color`/`outfit_color` y códigos vacíos (`""`); un `fill=""` en SVG se pinta en negro. Además `Orion` usaba un color de cuerpo casi negro (`#2D2A45`).
- **Fuente única de defaults por personalidad:** `CharacterVisualDefaults` define edad, cuerpo, rostro, traje, complementos, efecto, colores, material y animación de los 8 personajes; `AiDatabaseInitializer` lo usa para sembrar/sincronizar y `AiCharacterService` lo aplica como respaldo si una fila trae un valor alfa/color inválido. Se cambió el color de Orion a `#5C6BFF` (acento) manteniendo su apariencia canónica.
- **Migración de reparación:** `20261217100000_BackfillCharacterAvatarDefaults` actualiza las filas existentes de los 8 personajes con sus valores canónicos; aplicada en el PostgreSQL local.
- **Defensa en frontend:** `AvatarPreview` valida `#RRGGBB` y sustituye colores vacíos/inválidos por los colores por defecto, por lo que ningún avatar (usuario o IA) puede volver a pintarse en negro por un valor vacío.

### 10.4 Verificación real de estos ajustes

| Comprobación | Comando | Resultado |
| --- | --- | --- |
| Formato backend | `dotnet format backend/Agora.sln --verify-no-changes --no-restore` | Exit code 0 |
| Build + pruebas backend | `dotnet test backend/Agora.sln --configuration Release` | **28/28 pruebas pasan**, 0 fallos (25 previas + 1 de conversación casual y apariencia + 2 del adaptador OpenAI-compatible) |
| Lint frontend | `npm run lint` | Exit code 0 |
| Tipos frontend | `npm run typecheck` | Exit code 0 |
| Pruebas frontend | `npm test` | **8 archivos, 16/16 pruebas pasan** |
| Build frontend | `npm run build` | Éxito; JS 460.11 kB (133.79 kB gzip), CSS 57.08 kB (13.46 kB gzip) |
| Migración real | API + PostgreSQL 17.12 local | `20261217100000_BackfillCharacterAvatarDefaults` aplicada; filas reparadas |
| Smoke real | proxy/API + PostgreSQL | 8 personajes con colores válidos (`Astra #6C4DF6/#8ED8FF`, `Orion #5C6BFF/#8ED8FF`); conversación `Hola` → `¿Cómo estás?` → `Hoy estoy cansado` → `Me gusta leer sobre estrellas` → `sí` → `Gracias` con respuestas distintas y contextuales; proveedor `local-dialogue/agora-local-dialogue-v2` |

> **Nota de entorno:** en la terminal de VS Code hay variables `CustomAfterMicrosoftCommonTargets`/`CustomAfterMicrosoftCommonCrossTargetingTargets` que apuntan a una tarea de la extensión C# DevKit compilada para .NET 10 y rompen `dotnet test` con SDK 9; las verificaciones se ejecutaron limpiando esas dos variables en la sesión. No se modificó el repositorio por ello.
