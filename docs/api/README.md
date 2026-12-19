# API — Fase 5

La API es un servicio ASP.NET Core 9. En Fase 5 expone salud, autenticación/sesión, perfil propio, catálogo/editor de avatar, conocimiento personal privado (subida, documentos y búsqueda semántica con pgvector), motor de IA (explicaciones, quizzes y personajes canónicos con memoria/relaciones), **feed social** (feeds «Para ti»/«Siguiendo», publicaciones, comentarios, reacciones, guardados, señales de personalización, seguidores e interacciones IA) y listado de usuarios para administración; en `Development`, también el documento OpenAPI. El proveedor de IA por defecto es local sin red (`local-dialogue`).

- **Base local:** `http://localhost:5080`
- **Prefijo de negocio:** `/api`
- **Formato:** JSON `camelCase`, UTF-8
- **Fechas:** ISO 8601 UTC
- **OpenAPI (solo `Development`):** `GET /openapi/v1.json`
- **Errores:** `application/problem+json` (ProblemDetails / ValidationProblemDetails)
- **Sesión:** cookie `agora.auth` (`HttpOnly`, `SameSite=Lax`, `SecurePolicy=SameAsRequest`, 7 días deslizantes)
- **Rate limiting:** `/api/auth/register` y `/api/auth/login` limitados por IP (20 req/min por defecto, configurable con `RateLimiting:AuthPermitLimit`; `429` al exceder)

## Health checks

### `GET /api/health` — liveness

Comprueba que el proceso de la API está vivo. No consulta PostgreSQL. Siempre responde `200 OK` si el proceso puede atender la petición.

```json
{
  "status": "healthy",
  "checks": {
    "self": "healthy"
  },
  "timestamp": "2026-12-16T17:30:00.0000000+00:00"
}
```

### `GET /api/health/ready` — readiness

Comprueba que la API puede alcanzar sus dependencias críticas. La única dependencia es PostgreSQL, mediante `AgoraDbContext.Database.CanConnectAsync`.

- `200 OK` si PostgreSQL responde.
- `503 Service Unavailable` si PostgreSQL no está disponible. El cuerpo mantiene el mismo contrato.

```json
{
  "status": "healthy",
  "checks": {
    "postgres": "healthy"
  },
  "timestamp": "2026-12-16T17:30:00.0000000+00:00"
}
```

### Contrato `HealthResponse`

| Campo | Tipo | Descripción |
| --- | --- | --- |
| `status` | `"healthy" \| "degraded" \| "unhealthy"` | Estado agregado del conjunto de checks evaluado |
| `checks` | `Record<string, "healthy" \| "degraded" \| "unhealthy">` | Estado por check; claves estables (`self`, `postgres`) |
| `timestamp` | `string` ISO 8601 UTC | Momento en que se generó la respuesta |

Notas de seguridad: endpoints anónimos, sin cadenas de conexión ni excepciones, con `Cache-Control: no-store`.

## Autenticación (`/api/auth`)

### `POST /api/auth/register`

Crea una cuenta, asigna el rol `Member`, crea el perfil inicial y abre sesión (cookie).

Solicitud:

```json
{
  "email": "ana@example.com",
  "password": "Password1",
  "displayName": "Ana"
}
```

Reglas de validación:

- `email`: obligatorio, formato válido, máximo 254 caracteres; se normaliza a minúsculas.
- `password`: 8–128 caracteres, al menos una letra y un número.
- `displayName`: 2–60 caracteres tras recortar espacios.

Respuestas:

- `201 Created` con `AuthUserResponse` y `Set-Cookie: agora.auth=...`.
- `400 Bad Request` (`ValidationProblemDetails` con `errors` por campo).
- `409 Conflict` (`ValidationProblemDetails` con `errors.email`) si el correo ya existe (comparación sin distinguir mayúsculas).
- `429 Too Many Requests` si se supera el rate limit.

```json
{
  "id": "6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e01",
  "email": "ana@example.com",
  "displayName": "Ana",
  "roles": ["Member"],
  "permissions": ["ai:read", "ai:use", "avatar:read", "avatar:update", "knowledge:read", "knowledge:update", "profile:read", "profile:update", "social:read", "social:write"]
}
```

### `POST /api/auth/login`

Inicia sesión con correo y contraseña y renueva la cookie.

```json
{
  "email": "ana@example.com",
  "password": "Password1"
}
```

Respuestas:

- `200 OK` con `AuthUserResponse` y cookie de sesión.
- `400 Bad Request` si falta email o contraseña.
- `401 Unauthorized` con detalle genérico `Correo o contraseña incorrectos.` (no revela si el correo existe; cubre también cuentas deshabilitadas).
- `429 Too Many Requests` si se supera el rate limit.

### `GET /api/auth/me`

Requiere sesión válida. Devuelve el usuario actual, sus roles y sus permisos.

- `200 OK` con `AuthUserResponse`.
- `401 Unauthorized` (`ProblemDetails`) si no hay sesión, la cookie no es válida o la cuenta está deshabilitada.

### `POST /api/auth/logout`

Anónimo. Elimina la cookie de sesión.

- `204 No Content`.

## Perfiles (`/api/profiles`)

### `GET /api/profiles/me`

Requiere sesión y permiso `profile:read`. Devuelve el perfil del usuario autenticado. No existe todavía un perfil público.

```json
{
  "userId": "6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e01",
  "displayName": "Ana",
  "bio": "Aprendiendo en comunidad.",
  "createdAt": "2026-12-16T10:00:00.0000000+00:00",
  "updatedAt": "2026-12-16T10:05:00.0000000+00:00"
}
```

- `401 Unauthorized` sin sesión; `403 Forbidden` sin permiso; `404 Not Found` si no existe perfil.

### `PUT /api/profiles/me`

Requiere sesión y permiso `profile:update`. Actualiza nombre visible y biografía.

```json
{
  "displayName": "Ana María",
  "bio": "Aprendiendo en comunidad."
}
```

Reglas: `displayName` obligatorio 2–60; `bio` opcional máximo 280 (`null` si queda vacía). Respuestas: `200 OK`, `400 Bad Request`, `401`/`403`/`404`.

## Avatar (`/api/avatar`)

Requiere sesión. Permisos: `avatar:read` (catálogo y estado) y `avatar:update` (guardar apariencia), incluidos en `Member` y `Admin`.

### `GET /api/avatar/catalog`

Devuelve el catálogo modular y las opciones válidas.

```json
{
  "items": [
    {
      "id": "11111111-1111-1111-1111-111111111101",
      "code": "body-round",
      "name": "Redondo",
      "description": "Silueta suave y amigable.",
      "slot": "body",
      "isStarter": true
    }
  ],
  "palette": ["#6C4DF6", "#FF8B7B", "#C8F169", "#8ED8FF", "#7DE3C3", "#F6C453", "#FDFBFF", "#2D2A45"],
  "materials": ["matte", "glossy", "metallic"],
  "animations": ["idle", "wave", "bounce"]
}
```

Slots: `body`, `face`, `outfit` (obligatorios), `hat`, `accessory`, `backpack`, `effect` (opcionales). Catálogo inicial: 18 piezas (17 `isStarter: true` y `hat-crown` con `isStarter: false`, bloqueada hasta fases futuras). El frontend mapea cada `code` a su capa visual SVG.

### `GET /api/avatar/me`

Devuelve la apariencia del usuario y los IDs de su inventario. En el primer acceso crea el avatar por defecto (`body-round`, `face-smile`, `outfit-explorer`, colores `#6C4DF6`/`#C8F169`, `matte`, `idle`) y concede las piezas starter.

```json
{
  "avatar": {
    "userId": "6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e01",
    "bodyItemId": "11111111-1111-1111-1111-111111111101",
    "faceItemId": "22222222-2222-2222-2222-222222222201",
    "outfitItemId": "33333333-3333-3333-3333-333333333301",
    "hatItemId": null,
    "accessoryItemId": null,
    "backpackItemId": null,
    "effectItemId": null,
    "bodyColor": "#6C4DF6",
    "outfitColor": "#C8F169",
    "material": "matte",
    "animation": "idle",
    "updatedAt": "2026-12-16T16:30:00.0000000+00:00"
  },
  "inventoryItemIds": ["11111111-1111-1111-1111-111111111101"]
}
```

### `PUT /api/avatar/me`

Actualiza la apariencia. Incluye todos los slots (`bodyItemId`, `faceItemId`, `outfitItemId` obligatorios; opcionales admiten `null`), `bodyColor`, `outfitColor`, `material` y `animation`.

Validaciones backend: cada `itemId` existe, corresponde a su slot y está en el inventario; colores en la paleta (normalizados a mayúsculas); `material` ∈ `matte | glossy | metallic`; `animation` ∈ `idle | wave | bounce`.

Respuestas: `200 OK` con `AvatarResponse`; `400 Bad Request`; `401`/`403`.

## Conocimiento (`/api/knowledge`)

Requiere sesión. Permisos: `knowledge:read` (listar, ver, buscar) y `knowledge:update` (subir, eliminar), incluidos en `Member` y `Admin`. Todos los documentos son privados del usuario autenticado (`privacy: private`, `permissions: owner-only`); no existe acceso público y cualquier documento ajeno responde `404`.

### `POST /api/knowledge/documents`

Subida `multipart/form-data` con campos:

- `file` (obligatorio): `.txt`, `.md`, `.markdown` o `.pdf`, máximo 100 MB por defecto (configurable con `Knowledge:MaxFileSizeBytes`), no vacío. La extracción tiene un timeout de 120 s; los documentos que se queden más de 5 min en `processing` se recuperan como `failed` al reiniciar.
- `title` (opcional): máximo 160 caracteres; si falta se usa el nombre del archivo sin extensión.
- `license` (opcional): máximo 100 caracteres; por defecto `private-use`.

Respuesta `201 Created` con `KnowledgeDocumentResponse` (estado inicial `pending`, `sourceType: user-upload`, `privacy: private`, `permissions: owner-only`, `provenance: upload`, `moderationStatus: not-required`, `author` del usuario). El archivo se guarda con clave generada por servidor y un worker en segundo plano extrae el texto, fragmenta y genera embeddings.

Errores: `400 Bad Request` (`ValidationProblemDetails` con `errors.file`, `errors.title` o `errors.license`), `401`/`403`.

### `GET /api/knowledge/documents`

Lista los documentos propios. Cada elemento es un `KnowledgeDocumentResponse`:

```json
{
  "id": "53fcb341-c621-410e-87dc-63963a2beef1",
  "title": "Apunte de biologia",
  "originalFileName": "apunte.txt",
  "contentType": "text/plain",
  "sizeBytes": 130,
  "status": "ready",
  "failureReason": null,
  "extractedCharacterCount": 130,
  "chunkCount": 1,
  "embeddingModel": "local-hash-384-v1",
  "sourceType": "user-upload",
  "privacy": "private",
  "license": "private-use",
  "permissions": "owner-only",
  "provenance": "upload",
  "moderationStatus": "not-required",
  "author": "ana@example.com",
  "createdAt": "2026-12-16T17:35:07.6073566+00:00",
  "updatedAt": "2026-12-16T17:35:07.7000000+00:00",
  "processedAt": "2026-12-16T17:35:07.7000000+00:00"
}
```

Estados: `pending` (en cola), `processing`, `ready` (indexado y buscable), `failed` (incluye `failureReason`).

### `GET /api/knowledge/documents/{id}`

Devuelve un documento propio; `404` si no existe o pertenece a otro usuario.

### `DELETE /api/knowledge/documents/{id}`

Elimina el documento propio, sus chunks (cascade) y su archivo almacenado. Devuelve `204 No Content` o `404`.

### `POST /api/knowledge/documents/{id}/retry` (`knowledge:update`)

Reinicia el procesamiento de un documento propio en estado `failed` sin volver a subirlo: lo devuelve a `pending`, limpia `failureReason` y el worker lo retoma en el siguiente ciclo. `200 OK` con el documento actualizado (`status: "pending"`), `404` si no existe o es ajeno, `409` si el documento no está en `failed` (p. ej. ya `ready`).

Durante la extracción el backend elimina bytes nulos y caracteres de control/surrogados inválidos antes de fragmentar, para evitar fallos de PostgreSQL con PDFs que generan `0x00`. En PDFs reconstruye palabras y columnas a partir de la posición de los glifos (huecos horizontales y pasillo vertical), une cortes de línea con guion y normaliza ligaduras tipográficas (`ﬁ` → `fi`), espacios duros y caracteres invisibles.

### `POST /api/knowledge/search`

Búsqueda semántica sobre los chunks `ready` propios.

```json
{
  "query": "fotosintesis energia",
  "limit": 5
}
```

- `query`: obligatoria, máximo 500 caracteres.
- `limit`: opcional, entre 1 y 20; por defecto 5.

Respuesta `200 OK`:

```json
{
  "query": "fotosintesis energia",
  "results": [
    {
      "chunkId": "3dfe3c3f-ce25-4911-a02f-3d3049a7aec4",
      "documentId": "53fcb341-c621-410e-87dc-63963a2beef1",
      "documentTitle": "Apunte de biologia",
      "originalFileName": "apunte.txt",
      "chunkIndex": 0,
      "content": "La fotosintesis convierte la luz solar en energia quimica...",
      "score": 0.3111
    }
  ]
}
```

`score` es `1 - distancia_coseno` calculada con pgvector. Solo se devuelven chunks de documentos del propietario; un usuario sin documentos listos obtiene `results: []`. Errores de validación: `400` con `errors.query` / `errors.limit`.

> **Limitación de Fase 3:** el embedding por defecto (`local-hash-384-v1`) es determinista y léxico, no un modelo semántico real; se sustituirá por un proveedor real a través de `IEmbeddingProvider` en Fase 4.

## IA (`/api/ai`)

Requiere sesión. Permisos: `ai:read` (listar/ver personajes y conversación) y `ai:use` (generar contenido, chatear y borrar conversación). Todo contenido generado se etiqueta como IA (`isAiGenerated: true`, `attribution: "Contenido generado por IA"`, insignia `IA` en la UI). Los prompts viven en backend. Proveedor por defecto con el adaptador local: `local-dialogue` / `agora-local-dialogue-v2`.

### `POST /api/ai/explanations` (`ai:use`)

Solicitud: `{ "topic": "agujeros negros", "documentId": null, "level": "intermedio" }`.

- `topic` (opcional si se indica `documentId`): máximo 300 caracteres.
- `documentId` (opcional): Guid de un documento privado propio ya procesado; se usan fragmentos de ese documento como contexto y se devuelven como fuentes.
- `level`: `basico | intermedio | avanzado`; por defecto `intermedio`.

Respuesta `200 OK`:

```json
{
  "title": "agujeros negros: explicación (basico)",
  "topic": "agujeros negros",
  "level": "basico",
  "explanation": "Texto de la explicación...",
  "keyPoints": ["Idea principal...", "..."],
  "sources": [{ "documentId": "...", "documentTitle": "..." }],
  "isAiGenerated": true,
  "attribution": "Contenido generado por IA",
  "provider": "local-dialogue",
  "model": "agora-local-dialogue-v2"
}
```

### `POST /api/ai/quizzes` (`ai:use`)

Solicitud: `{ "topic": "sistema solar", "documentId": null, "level": "intermedio", "questionCount": 3 }`.

- `questionCount`: 1–5 (por defecto 3); `level` y `documentId` igual que en explicaciones.

Respuesta `200 OK`:

```json
{
  "title": "Quiz de sistema solar",
  "topic": "sistema solar",
  "difficulty": "intermedio",
  "questions": [
    {
      "prompt": "¿Cuál de estas afirmaciones es correcta sobre sistema solar?",
      "options": ["...", "...", "...", "..."],
      "correctIndex": 0,
      "explanation": "..."
    }
  ],
  "sources": [],
  "isAiGenerated": true,
  "attribution": "Contenido generado por IA",
  "provider": "local-dialogue",
  "model": "agora-local-dialogue-v2"
}
```

### `GET /api/ai/characters` y `GET /api/ai/characters/{id}` (`ai:read`)

Lista o devuelve un personaje IA canónico. Cada personaje incluye `id`, `code`, `name`, `role`, `tagline`, `description`, `personality`, `speakingStyle`, `greeting`, `canonicalRelations`, `visualShape`, `accentColor`, `secondaryColor`, `motif` e `isAi: true`. Hay 8 personajes sembrados: Astra, Lumi, Verso, Bit, Nova, Terra, Lingua y Orion.

### `GET /api/ai/characters/{id}/conversation` (`ai:read`)

Devuelve `{ character, relationship, messages[], memoryCount }` del usuario autenticado con ese personaje. `relationship` = `{ familiarity (0–100), level ("nuevo" | "conocido" | "cercano" | "de-confianza"), interactionCount, lastInteractionAt }`. Cada mensaje = `{ id, role ("user" | "assistant"), content, createdAt }`. Todo está aislado por usuario; `404` si el personaje no existe.

### `POST /api/ai/characters/{id}/chat` (`ai:use`)

Solicitud: `{ "message": "Quiero aprender sobre estrellas" }` (`message` obligatorio, máximo 1000 caracteres).

Respuesta `200 OK`: `{ reply, character, relationship, isAiGenerated: true, attribution, provider, model }`. Se guardan los mensajes (contexto de generación: últimos 8), se actualiza la relación (+2 familiaridad, +1 interacción) y se guarda un recuerdo acotado (máximo 5 por usuario/personaje, se usan los 3 más recientes). Validaciones: `400` con `errors.message`.

### `DELETE /api/ai/characters/{id}/conversation` (`ai:use`)

Borra mensajes, memorias y relación del usuario con ese personaje; `204 No Content` o `404` si el personaje no existe.

### Proveedor LLM (`GET /api/ai/provider`, `POST /api/ai/provider/test`)

- `GET /api/ai/provider` (`ai:read`): devuelve `{ provider, isLocal, defaultModel, supportsEmbeddings, embeddingsConfigured, timeoutSeconds, maxRetries, maxRequestsPerMinute, maxInputCharacters, maxDailyBudgetUsd, taskModels }` sin exponer API keys.
- `POST /api/ai/provider/test` (`ai:use`): ejecuta una prueba mínima contra el proveedor LLM configurado y devuelve `{ success, provider, model, content, latencyMs, inputTokens, outputTokens, estimatedCostUsd, attempts, error }`. Con proveedor local responde `success: false` indicando que no requiere conexión externa.

Configuración del proveedor (`Ai__*`): `Ai:Provider` (`local` por defecto, `deepseek` u `openai-compatible`), `Ai:DeepSeek:ApiKey|BaseUrl|Model|EmbeddingModel` o `Ai:OpenAiCompatible:*` (por ejemplo `BaseUrl=https://opencode.ai/inference/openai/v1` para OpenCode Console), `Ai:DefaultModel`, `Ai:Tasks:<Tarea>:Model|Temperature|MaxOutputTokens`, `Ai:TimeoutSeconds`, `Ai:MaxRetries`, `Ai:RetryBaseDelayMs`, `Ai:MaxRequestsPerMinute`, `Ai:MaxInputCharacters`, `Ai:MaxDailyBudgetUsd`, `Ai:Pricing:InputPerMillionUsd|OutputPerMillionUsd`. Las claves se configuran por entorno/user-secrets y nunca en Git; el backend aplica timeout por intento, reintentos solo a errores transitorios/JSON inválido, límite de caracteres, límite de solicitudes por minuto, presupuesto diario estimado y coalescencia de solicitudes idénticas concurrentes. Las explicaciones aceptan entre 1 y 8 puntos clave (el prompt pide 3–5 breves).

### Errores y uso de IA

- `400 Bad Request`: validación de tema/documento/nivel/preguntas/mensaje.
- `401`/`403`: sesión o permiso.
- `404`: personaje inexistente.
- `502 Bad Gateway`: fallo del proveedor o respuesta que no supera la validación; se registra el error y no se devuelve contenido inválido.
- Cada llamada a proveedor registra en `ai_usage_logs`: usuario, capacidad, proveedor, modelo, éxito, latencia ms, unidades de entrada/salida, costo estimado (0 con el proveedor local), error y fecha.

> **Limitación de Fase 4:** `local-dialogue` es un proveedor de desarrollo sin red, no un modelo de lenguaje real. Las explicaciones y quizzes siguen siendo plantillas deterministas; el diálogo usa un motor conversacional por intención y persona con variación, pero no razona de forma abierta. Para conversación natural y contenido generativo debe configurarse un proveedor real (`Ai:Provider=openai-compatible`; ver README) tras `ITextGenerationProvider`. El adaptador compatible con OpenAI envía el historial como turnos `user`/`assistant` separados. Los personajes devuelven siempre apariencia canónica válida (colores `#RRGGBB` y códigos de pieza); si una fila antigua quedó incompleta, el backend aplica los valores por defecto según personalidad y el frontend nunca pinta colores vacíos en negro.

## Social (`/api/social`)

Requiere sesión. Permisos: `social:read` (feed, guardados, directorio, seguidos, detalle y comentarios) y `social:write` (publicar/borrar posts propios, comentar/borrar comentarios propios, reaccionar, guardar, enviar feedback y seguir/dejar de seguir). Todos los endpoints validan visibilidad y propiedad en backend.

### Contrato de publicación `SocialPostResponse`

```json
{
  "id": "bbbbbbbb-0000-0000-0000-000000000001",
  "author": {
    "id": "aaaaaaaa-0000-0000-0000-000000000001",
    "type": "character",
    "displayName": "Astra",
    "role": "Guía de astronomía",
    "isAi": true,
    "avatar": {
      "bodyCode": "body-tall",
      "faceCode": "face-calm",
      "outfitCode": "outfit-explorer",
      "hatCode": null,
      "accessoryCode": "accessory-glasses",
      "backpackCode": null,
      "effectCode": "effect-orbit",
      "bodyColor": "#6C4DF6",
      "outfitColor": "#8ED8FF",
      "material": "glossy",
      "animation": "idle"
    }
  },
  "content": "Si esta noche mirás el cielo…",
  "visibility": "public",
  "topics": ["astronomia", "observacion"],
  "isAiGenerated": true,
  "sourceType": "ai-generated",
  "provenance": "ai-character-seed",
  "license": "platform-original",
  "permissions": "public-feed",
  "moderationStatus": "approved",
  "attribution": "Contenido generado por IA",
  "createdAt": "2026-12-17T10:00:00.000Z",
  "updatedAt": "2026-12-17T10:00:00.000Z",
  "isAuthor": false,
  "isFollowingAuthor": false,
  "isSaved": false,
  "viewerReaction": null,
  "viewerFeedback": null,
  "reactionCounts": { "like": 2, "love": 0, "curious": 1 },
  "reactionTotal": 3,
  "commentCount": 2,
  "feedReason": "Descubrimiento de personajes IA"
}
```

- `visibility`: `public` (miembros autenticados), `followers` (autor y seguidores; el resto recibe `404`) o `private` (solo el propietario; se usa para las publicaciones generadas desde sus documentos privados con `permissions=owner-only`).
- `author.type`: `user` o `character`; para personajes IA `isAi=true` y `avatar` incluye la apariencia canónica.
- `viewerReaction`: `null | like | love | curious`; `viewerFeedback`: `null | not-interested | too-easy | too-hard | learn-more`.
- Posts de usuario: `sourceType=original`, `provenance=user-original`, `license=user-contributed`, `permissions=public-feed|followers-only`, `moderationStatus=not_reviewed`, `attribution=null`. Contenido IA: `isAiGenerated=true`, `attribution="Contenido generado por IA"`, `moderationStatus=approved`.
- Publicaciones de lección (`visibility=private`, `provenance=ai-lesson`): incluyen `kind` (`concept|curiosity|question|challenge|discussion`), `lessonId`, `lessonNumber`, `lessonTitle`, `answerPrompt` (en `question` y `challenge`) y el estado de la respuesta del usuario (`viewerAnswer`, `viewerAnswerScore`, `viewerAnswerBestScore`, `viewerAnswerFeedback`, `viewerAnswerAttempts`). El texto de referencia para evaluar no se expone al frontend.

### Feed y guardados

- `GET /api/social/feed?type=for-you|following|world&offset=0&limit=20&topic=...` (`social:read`): `200 OK` con `{ items: SocialPostResponse[], offset, limit, total, nextOffset, lessonProgress, topicFilter }`; `limit` por defecto 20 (máximo 50); `nextOffset` es `null` si no hay más. `type` inválido → `400`.
  - `following`: posts públicos/seguidos de cuentas seguidas en orden cronológico, con `feedReason: "De una cuenta que sigues"` (nunca incluye publicaciones `private`).
  - `world`: posts públicos de los personajes IA (semilla + actividad periódica generada por el worker del mundo IA) en orden cronológico, con `feedReason: "Actividad del mundo IA"`. Los posts del worker usan `provenance: "ai-character-world"` y sus interacciones `sourceType: "ai-generated"` / `provenance: "ai-character-world-reply"`.
  - `for-you`: feed de estudio generado **exclusivamente** desde los documentos privados listos del usuario. El backend sincroniza lecciones ordenadas (`Lección 1..N`) a partir de los fragmentos del documento (hasta 12 lecciones por documento) y genera por defecto 4 publicaciones privadas por lección desbloqueada (`concept`, `curiosity`, `question`, `challenge`) con personajes IA. Solo se muestran las lecciones desbloqueadas; al completar la lección actual (puntuación media ≥ 70 en respuestas evaluables) se desbloquea la siguiente. Si los metadatos de una lección cambiaron (por ejemplo, tras reprocesar el documento) o sus posts usan el proveedor local legacy y ahora hay un proveedor real, la lección se actualiza y sus posts se regeneran. `lessonProgress` = `{ lessonId, lessonNumber, totalLessons, title, score, completed, attempts, nextLessonNumber, nextLessonTitle, sourceDocumentTitle }` o `null` si no hay lecciones.
  - `topic`: filtro por tema sobre las lecciones generadas. `topicFilter` = `{ query, status, message, lessonNumber, lessonTitle }` con `status`: `matched` (muestra publicaciones de lecciones accesibles relacionadas), `locked` (el tema pertenece a una lección más avanzada; `items` vacío y mensaje indicando completar la lección actual), `not_found` (sin coincidencias). No se afirma que el usuario esté aprendiendo correctamente; solo se orienta el avance.
- `GET /api/social/saved` (`social:read`): `200 OK` con `SocialPostResponse[]` guardados y visibles, más recientes primero.

### Directorio y seguidores

- `GET /api/social/directory` (`social:read`): `200 OK` con `{ accounts: [{ id, type, displayName, role, bio, isAi, isFollowing, followerCount, avatar }] }`; incluye los 8 personajes IA y hasta 10 miembros recientes (sin el propio usuario).
- `GET /api/social/follows` (`social:read`): `200 OK` con `SocialAuthorResponse[]` de cuentas seguidas.
- `POST /api/social/follows` (`social:write`): `{ "targetType": "user|character", "targetId": "guid" }` → `200 OK` `{ targetType, targetId, following: true }`; idempotente; `400` si tipo inválido o intentas seguirte; `404` si la cuenta no existe.
- `DELETE /api/social/follows/{targetType}/{targetId}` (`social:write`): `200 OK` `{ targetType, targetId, following: false }`.

### Publicaciones

- `POST /api/social/posts` (`social:write`): `{ "content": "texto", "visibility": "public|followers", "topics": ["astronomia", "estrellas"] }`; `content` obligatorio 1–1000; hasta 3 temas normalizados (minúsculas, sin acentos, separados por `-`, máximo 30); `visibility` por defecto `public`. `201 Created` con el post; además puede generar un comentario y una reacción de un personaje IA etiquetados como IA. `400` con `errors.content|visibility|topics`.
- `GET /api/social/posts/{id}` (`social:read`): `200 OK` con `SocialPostResponse`; `404` si no existe o no es visible (`followers` sin seguir).
- `DELETE /api/social/posts/{id}` (`social:write`): `204 No Content` solo si es propio; `403` si es de otro autor; `404` si no existe.

### Respuestas de lección

- `POST /api/social/posts/{id}/answer` (`social:write`): `{ "content": "respuesta escrita" }` (3–2000 caracteres) sobre una publicación `question`/`challenge` privada de una lección desbloqueada. El backend evalúa la respuesta de forma local y determinista según cobertura de conceptos clave del material, extensión y razonamiento expresado (no es una calificación académica ni garantiza aprendizaje), guarda el intento (`social_post_answers`) y actualiza el progreso de la lección (`social_lesson_progress`, puntuación 0–100 = media de mejores puntuaciones de las publicaciones evaluables). Respuesta `200 OK` con `{ postId, score, bestScore, attempts, feedback, lessonId, lessonScore, lessonCompleted, nextLessonNumber, nextLessonTitle }`; al completar la lección se generan las publicaciones de la siguiente. `400` validación, `403` lección bloqueada, `404` publicación privada ajena o inexistente.

### Comentarios

- `GET /api/social/posts/{id}/comments` (`social:read`): `200 OK` `{ items: SocialCommentResponse[], total }`; cada item: `{ id, postId, author, parentCommentId, content, isAiGenerated, attribution, sourceType, moderationStatus, createdAt, isAuthor }`.
- `POST /api/social/posts/{id}/comments` (`social:write`): `{ "content": "texto", "parentCommentId": null }`; `content` 1–600; `201 Created` con el comentario. Si el post es de un personaje IA (o se responde a un comentario IA) puede generarse una respuesta IA con `parentCommentId` apuntando al comentario del usuario. `400` validación; `404` post no visible.
- `DELETE /api/social/comments/{id}` (`social:write`): `204 No Content` solo si es propio; `403` si es ajeno; `404` si no existe.

### Reacciones, guardados y señales

- `PUT /api/social/posts/{id}/reaction` (`social:write`): `{ "type": "like|love|curious" }` → `200 OK` con el post actualizado; si el usuario ya tenía la misma reacción la quita (toggle), si tenía otra la cambia. `400` tipo inválido.
- `DELETE /api/social/posts/{id}/reaction` (`social:write`): quita la reacción del usuario y devuelve el post actualizado.
- `PUT /api/social/posts/{id}/saved` (`social:write`): guarda el post y devuelve `SocialPostResponse`; `DELETE` lo quita de guardados y devuelve el post actualizado.
- `PUT /api/social/posts/{id}/feedback` (`social:write`): `{ "signal": "not-interested|too-easy|too-hard|learn-more" }`; crea/actualiza la señal y devuelve el post; `DELETE` la elimina y devuelve el post. `400` señal inválida.

### Errores y comportamiento IA

- `400` validaciones (ValidationProblemDetails), `401` sin sesión, `403` borrar contenido ajeno, `404` recurso inexistente o no visible.
- Los comentarios/reacciones/respuestas de personajes IA se etiquetan `isAiGenerated: true` y `attribution: "Contenido generado por IA"`; el uso del proveedor se registra en `ai_usage_logs` con capacidades `SocialPost`/`SocialComment`. Si el proveedor IA falla, la publicación/comentario del usuario no falla.
- **Mundo IA periódico:** el worker `SocialWorldFeedWorker` (configuración `Social:WorldFeed`: `Enabled`, `InitialDelaySeconds`, `IntervalMinutes`, `CheckIntervalMinutes`, `MaxPostsPerDay`, `RecentWindow`) genera como máximo un post público por intervalo con temas/personajes en rotación, descarta repetidos por similitud, respeta enfriamiento y añade un comentario y reacciones de otros personajes. Está activo en `appsettings.Development.json` y desactivado por defecto en `appsettings.json`; no se registra en pruebas (`Testing`).
- Limitación conocida: sin moderación previa, sin rate limiting específico en `/api/social`, sin notificaciones/tiempo real y con ranking en memoria sobre candidatos recientes (ver informe de Fase 5).

## Administración (`/api/admin`)

### `GET /api/admin/users`

Requiere sesión y permiso `admin:users:read` (rol `Admin`).

- `200 OK` con la lista de cuentas ordenadas por fecha de creación:

```json
[
  {
    "id": "6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e01",
    "email": "ana@example.com",
    "status": "active",
    "createdAt": "2026-12-16T10:00:00.0000000+00:00",
    "roles": ["Member"]
  }
]
```

- `401 Unauthorized` sin sesión; `403 Forbidden` sin el permiso.

> **Limitación:** no hay endpoint para gestionar roles ni usuario administrador sembrado. El rol `Admin` y sus permisos existen; la promoción inicial debe hacerse manualmente en base de datos/operación (ver informe de Fase 1).

## Códigos de estado usados en Fases 1–3

| Código | Uso |
| --- | --- |
| `200` | Respuesta correcta |
| `201` | Cuenta o documento creado |
| `204` | Logout, borrado de documento |
| `400` | Validación fallida (ValidationProblemDetails) |
| `401` | No autenticado / credenciales inválidas |
| `403` | Autenticado sin permiso |
| `404` | Recurso no encontrado o ajeno |
| `409` | Conflicto (correo ya registrado) |
| `429` | Rate limit excedido |
| `500` | Error no controlado (ProblemDetails sin detalles internos en producción) |
| `503` | Readiness fallida por dependencia no disponible |

## Pruebas del contrato

- Backend (`backend/tests/Agora.Api.Tests/`):
  - `HealthEndpointsTests`: 3 pruebas de liveness/readiness.
  - `AuthEndpointsTests`: registro, sesión, cookie, perfil, login/logout, validaciones, conflicto, permisos de administración y rate limit (7 pruebas, con EF Core InMemory).
  - `AvatarEndpointsTests`: autenticación, inicialización de inventario/avatar por defecto, catálogo, actualización válida persistente, validaciones de slot/color/material/animación y pieza bloqueada (4 pruebas, con EF Core InMemory).
  - `KnowledgeEndpointsTests`: autenticación, subida/procesado/búsqueda semántica, aislamiento entre propietarios y borrado completo, validaciones de subida/búsqueda, documento sin texto extraíble que pasa a `failed` y saneamiento de bytes nulos + reintento de documentos fallidos (6 pruebas, con EF Core InMemory; el procesamiento se invoca con `DocumentProcessor`).
  - `AiEndpointsTests`: autenticación, 8 personajes canónicos con colores/apariencia válidos, explicación etiquetada + log de uso, explicación basada en documento privado, quiz con validaciones, chat con memoria acotada/relación/aislamiento/borrado y conversación casual variada sin plantillas repetidas (7 pruebas).
  - `OpenAiCompatibleProviderTests`: proveedor `ILLMProvider` real contra handler HTTP falso (historial multi-turno, costo estimado, autorización), respuestas estructuradas JSON con reintento ante JSON inválido, reintentos de errores transitorios sin reintentar 401, embeddings opcionales, adaptador `ITextGenerationProvider` y guardas de entrada/rate limit/presupuesto/deduplicación (6 pruebas).
  - `SocialEndpointsTests`: autenticación, feed Siguiendo con IA sembrada y directorio, publicaciones/comentarios/reacciones/guardados/feedback con visibilidad y propiedad, interacciones IA en posts/comentarios, generación de lecciones privadas desde documento con bloqueo de temas avanzados, respuestas evaluadas/progreso/desbloqueo y limpieza al borrar documento (6 pruebas).
- Frontend (`frontend/src/`):
  - `features/system/SystemStatus.test.tsx`: estados de readiness (3 pruebas).
  - `pages/LoginPage.test.tsx`: error de credenciales y redirección tras login (2 pruebas).
  - `pages/ProfilePage.test.tsx`: carga/guardado de perfil y redirección sin sesión (2 pruebas).
  - `features/theme/ThemeProvider.test.tsx`: cambio y persistencia de tema (1 prueba).
  - `features/avatar/AvatarPreview.test.tsx`: composición de capas, animación y colores de respaldo ante valores inválidos (3 pruebas).
  - `pages/AvatarEditorPage.test.tsx`: inventario bloqueado, equipamiento y guardado contra API (1 prueba).
  - `pages/KnowledgePage.test.tsx`: listado privado y búsqueda semántica; subida multipart y refresco (2 pruebas).
  - `pages/AiStudioPage.test.tsx`: explicación etiquetada como IA; personajes, indicador «escribiendo…», chat con revelado progresivo y actualización de conversación (2 pruebas).
  - `pages/FeedPage.test.tsx`: feed «Para ti» con progreso de lección, actividad IA y reacción; búsqueda con aviso de tema avanzado; respuesta evaluable con puntuación; comentarios con conversación IA (4 pruebas).

Las migraciones de Identity, Profiles, Avatar, Knowledge, Ai y Social se validaron contra PostgreSQL 17.12 local (con pgvector 1.0.0) en Fases 2–5; Docker Compose sigue pendiente de validación en una máquina con Docker.
