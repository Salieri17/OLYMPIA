# API — Fase 4

La API es un servicio ASP.NET Core 9. En Fase 4 expone salud, autenticación/sesión, perfil propio, catálogo/editor de avatar, conocimiento personal privado (subida, documentos y búsqueda semántica con pgvector), motor de IA (explicaciones, quizzes y personajes canónicos con memoria/relaciones) y listado de usuarios para administración; en `Development`, también el documento OpenAPI. No hay feed social ni otros recursos de negocio. El proveedor de IA por defecto es local por plantillas (`local-template`).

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
  "permissions": ["avatar:read", "avatar:update", "knowledge:read", "knowledge:update", "profile:read", "profile:update"]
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

Requiere sesión. Permisos: `ai:read` (listar/ver personajes y conversación) y `ai:use` (generar contenido, chatear y borrar conversación). Todo contenido generado se etiqueta como IA (`isAiGenerated: true`, `attribution: "Contenido generado por IA"`, insignia `IA` en la UI). Los prompts viven en backend. Proveedor por defecto con el adaptador local: `local-template` / `agora-local-template-v1`.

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
  "provider": "local-template",
  "model": "agora-local-template-v1"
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
  "provider": "local-template",
  "model": "agora-local-template-v1"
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

### Errores y uso de IA

- `400 Bad Request`: validación de tema/documento/nivel/preguntas/mensaje.
- `401`/`403`: sesión o permiso.
- `404`: personaje inexistente.
- `502 Bad Gateway`: fallo del proveedor o respuesta que no supera la validación; se registra el error y no se devuelve contenido inválido.
- Cada llamada a proveedor registra en `ai_usage_logs`: usuario, capacidad, proveedor, modelo, éxito, latencia ms, unidades de entrada/salida, costo estimado (0 con el proveedor local), error y fecha.

> **Limitación de Fase 4:** `local-template` es un proveedor de desarrollo por plantillas, no un modelo de lenguaje real. Las explicaciones, quizzes y respuestas de personajes son deterministas y básicas; debe sustituirse por un proveedor real tras `ITextGenerationProvider`.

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
  - `KnowledgeEndpointsTests`: autenticación, subida/procesado/búsqueda semántica, aislamiento entre propietarios y borrado completo, validaciones de subida/búsqueda y documento sin texto extraíble que pasa a `failed` (5 pruebas, con EF Core InMemory; el procesamiento se invoca con `DocumentProcessor`).
  - `AiEndpointsTests`: autenticación, 8 personajes canónicos, explicación etiquetada + log de uso, explicación basada en documento privado, quiz con validaciones y chat con memoria acotada/relación/aislamiento/borrado (6 pruebas).
- Frontend (`frontend/src/`):
  - `features/system/SystemStatus.test.tsx`: estados de readiness (3 pruebas).
  - `pages/LoginPage.test.tsx`: error de credenciales y redirección tras login (2 pruebas).
  - `pages/ProfilePage.test.tsx`: carga/guardado de perfil y redirección sin sesión (2 pruebas).
  - `features/theme/ThemeProvider.test.tsx`: cambio y persistencia de tema (1 prueba).
  - `features/avatar/AvatarPreview.test.tsx`: composición de capas y animación (2 pruebas).
  - `pages/AvatarEditorPage.test.tsx`: inventario bloqueado, equipamiento y guardado contra API (1 prueba).
  - `pages/KnowledgePage.test.tsx`: listado privado y búsqueda semántica; subida multipart y refresco (2 pruebas).
  - `pages/AiStudioPage.test.tsx`: explicación etiquetada como IA; personajes, chat y actualización de conversación (2 pruebas).

Las migraciones de Identity, Profiles, Avatar, Knowledge y Ai se validaron contra PostgreSQL 17.12 local (con pgvector 1.0.0) en Fases 2–4; Docker Compose sigue pendiente de validación en una máquina con Docker.
