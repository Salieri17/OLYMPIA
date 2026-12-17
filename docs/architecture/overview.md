# Arquitectura — Agora

> Estado: Fase 4. Este documento describe la arquitectura vigente y la dirección aprobada para las siguientes fases. Las decisiones se registran en [`docs/decisions/`](../decisions/README.md).

## 1. Resumen

Agora se construye como un **monolito modular**: un único despliegue de API ASP.NET Core, con módulos de negocio separados por responsabilidades y una SPA React que consume la API a través de HTTP/JSON. No hay microservicios, colas ni caché distribuida en la base inicial.

```text
Navegador
   │  HTTP (mismo origen)
   ▼
┌──────────────────────────────────────┐
│ Web: Nginx (Docker)                  │  Fallback SPA + proxy /api/*
│ o Vite dev server (local)            │
└──────────────┬───────────────────────┘
               │ /api/*
               ▼
┌──────────────────────────────────────┐
│ Agora.Api (ASP.NET Core 9)           │
│  • Health checks / ProblemDetails    │
│  • OpenAPI (solo Development)        │
│  • Cookie auth + políticas           │
│  • Rate limiting                     │
│  ├─ Identity (usuarios, roles)       │
│  ├─ Profiles (perfil del usuario)    │
│  ├─ Avatar (personaje modular)       │
│  ├─ Knowledge (documentos privados)  │
│  └─ Ai (contenido y personajes IA)   │
└───────┬──────────────────┬───────────┘
        │ Npgsql / EF Core │ archivos (IDocumentStorage local en dev)
        ▼                  ▼
┌──────────────────────┐  ┌──────────────────────────────┐
│ PostgreSQL 17 +      │  │ Almacenamiento local de      │
│ pgvector             │  │ documentos (fuera de Git)    │
│  Identity/Profiles/  │  └──────────────────────────────┘
│  Avatar/Knowledge    │
└──────────────────────┘
        ▲
        │ polling de pendientes (BackgroundService)
┌───────┴──────────────────────────────┐
│ KnowledgeProcessingWorker            │
│ extracción → chunking → embeddings   │
└──────────────────────────────────────┘
```

En Fase 4 existen cuentas de usuario (registro, login, logout, sesión), perfil propio, roles/permisos, avatares modulares, conocimiento personal privado (documentos TXT/MD/PDF, worker, fragmentación, embeddings, búsqueda con pgvector) y un motor de IA con explicaciones/quizzes validados, 8 personajes IA canónicos, memoria acotada, relaciones, etiquetado IA y registro de uso. El proveedor de IA actual es local por plantillas (sin claves externas). No hay feed social, aprendizaje adaptativo, economía ni marketplace; los personajes IA no usan el editor de avatares de usuario.

## 2. Principios arquitectónicos

1. **Monolito modular antes que microservicios.** Cada módulo se incorpora solo cuando la fase lo necesita (`Identity` y `Profiles` en Fase 1; `Avatar` en Fase 2; `Knowledge` en Fase 3; `Ai` en Fase 4, agrupando AI Content y AI Characters).
2. **Dependencias dirigidas hacia dentro.** La lógica de negocio no depende de ASP.NET Core, EF Core ni proveedores externos.
3. **El frontend no implementa reglas de negocio.** Valida UX y presenta estado; la autorización y las reglas viven en backend, incluida la validación de piezas del avatar y el aislamiento/validación de documentos y búsquedas.
4. **Privacidad y procedencia como parte del modelo.** Cada documento almacena fuente, autor, propietario, privacidad, licencia, permisos, procedencia y estado de moderación. Los documentos subidos son siempre privados (`private`, `owner-only`) y todas las consultas de conocimiento filtran por propietario.
5. **Proveedores de IA desacoplados.** La lógica del producto no se acopla a un modelo o proveedor concreto.
6. **Simplicidad sostenible.** Redis, colas, SignalR, almacenamiento S3 y otros componentes se añaden cuando exista una necesidad real demostrada.

## 3. Backend: monolito modular

### 3.1 Estado actual (Fase 4)

```text
backend/
├── Agora.sln
├── Directory.Build.props
├── Directory.Packages.props
├── Dockerfile
├── src/Agora.Api/
│   ├── Program.cs                    # composición raíz
│   ├── Endpoints/HealthEndpoints.cs
│   ├── Contracts/HealthResponse.cs
│   └── Infrastructure/
│       ├── Health/
│       └── Persistence/AgoraDbContext.cs
├── src/Modules/Identity/Agora.Modules.Identity/
│   ├── Domain/                       # User, Role, UserRole, RolePermission, UserStatus, permisos
│   ├── Application/                  # AuthService, puertos, contratos, OperationResult
│   ├── Infrastructure/
│   │   ├── Persistence/              # IdentityDbContext, repositorios, inicializador, migraciones
│   │   └── Security/                 # adaptador PasswordHasher
│   └── Api/IdentityEndpoints.cs      # AddIdentityModule / MapIdentityEndpoints
├── src/Modules/Profiles/Agora.Modules.Profiles/
│   ├── Domain/                       # Profile
│   ├── Application/                  # ProfileService, IProfileRepository, contratos
│   ├── Infrastructure/
│   │   └── Persistence/              # ProfilesDbContext, repo, gateway, inicializador, migraciones
│   └── Api/ProfileEndpoints.cs       # AddProfilesModule / MapProfileEndpoints
├── src/Modules/Avatar/Agora.Modules.Avatar/
│   ├── Domain/                       # UserAvatar, AvatarItem, InventoryItem, slots, material, animación, opciones
│   ├── Application/                  # AvatarService, IAvatarRepository, contratos
│   ├── Infrastructure/
│   │   └── Persistence/              # AvatarDbContext, repo, inicializador con catálogo, migraciones
│   └── Api/AvatarEndpoints.cs        # AddAvatarModule / MapAvatarEndpoints
├── src/Modules/Knowledge/Agora.Modules.Knowledge/
│   ├── Domain/                       # KnowledgeDocument, DocumentChunk, estados, procedencia
│   ├── Application/                  # KnowledgeService, DocumentProcessor, TextChunker, puertos
│   ├── Infrastructure/
│   │   ├── Persistence/              # KnowledgeDbContext, repositorio, inicializador, migraciones
│   │   ├── Processing/               # LocalHashingEmbeddingProvider, DocumentTextExtractor, Worker
│   │   └── Storage/                  # LocalDocumentStorage
│   └── Api/KnowledgeEndpoints.cs     # AddKnowledgeModule / MapKnowledgeEndpoints
├── src/Modules/Ai/Agora.Modules.Ai/
│   ├── Domain/                       # AiCharacter, mensajes, memorias, relaciones, usage log
│   ├── Application/                  # AiContentService, AiCharacterService, prompts, validador, puertos
│   ├── Infrastructure/
│   │   ├── Persistence/              # AiDbContext, repositorio, inicializador con 8 personajes, migraciones
│   │   └── Providers/                # LocalTemplateTextGenerationProvider
│   └── Api/AiEndpoints.cs             # AddAiModule / MapAiEndpoints
└── tests/Agora.Api.Tests/
```

- **Host (`Agora.Api`)**: configura servicios, pipeline HTTP, ProblemDetails, OpenAPI, rate limiting, autenticación/autorización y mapeo de endpoints. Es el único proyecto desplegable.
- **Módulos**: proyectos con carpetas `Domain`, `Application`, `Infrastructure` y `Api`. Se registran con extensiones `Add<Modulo>()` / `Map<Modulo>Endpoints()`.
- **`AgoraDbContext`** del host sigue vacío y se usa para la readiness de PostgreSQL; cada módulo tiene su propio `DbContext` y migraciones (ADR 0006): Identity, Profiles, Avatar, Knowledge y Ai.
- **Worker de conocimiento**: `KnowledgeProcessingWorker` (`BackgroundService`) se registra si `Knowledge:ProcessingEnabled=true` (activo en `Development`) y procesa documentos `pending` cada `Knowledge:ProcessingPollIntervalMs` (1500 ms por defecto). `DocumentProcessor` aplica timeout de 120 s a la extracción y `KnowledgeDatabaseInitializer` recupera documentos que llevan >5 min en `Processing` marcándolos `failed`.
- **Proveedor de IA**: puerto `ITextGenerationProvider`; en desarrollo `LocalTemplateTextGenerationProvider` (`local-template` / `agora-local-template-v1`). Prompts en `AiPromptTemplates` backend; salidas validadas por `AiResponseValidator`; uso/errores/latencia/costo en `ai_usage_logs`.
- **Pruebas de integración**: `WebApplicationFactory<Program>`. Los tests de salud sustituyen el check de PostgreSQL; los tests de autenticación/perfil/avatar/conocimiento/IA sustituyen los cinco contextos por EF Core InMemory con `Database:InitializeOnStartup=true`, `Knowledge:ProcessingEnabled=false` y un directorio temporal de almacenamiento. El procesamiento de documentos se invoca directamente con `DocumentProcessor` en tests. No requieren base real.

### 3.2 Estructura objetivo por módulo

```text
backend/src/Modules/<Modulo>/
└── Agora.Modules.<Modulo>/
    ├── Domain/            # entidades, value objects, reglas e invariantes
    ├── Application/       # casos de uso, puertos, DTOs, validaciones
    ├── Infrastructure/    # EF Core, integraciones externas, adaptadores
    └── Api/               # endpoints y extensión Add/Map<Modulo>
```

Reglas de dependencia:

- `Domain` no referencia `Application`, `Infrastructure`, `Api` ni paquetes de infraestructura.
- `Application` referencia `Domain` y define puertos (interfaces) que `Infrastructure` implementa.
- `Infrastructure` referencia `Application`/`Domain`; nunca es referenciada por `Domain` o `Application`.
- `Api` expone endpoints y depende de `Application`; no contiene reglas de negocio.
- El host referencia los módulos y los registra mediante sus extensiones.
- Un módulo no accede directamente a las tablas de otro: usa contratos de aplicación (por ejemplo `IProfileGateway` de Identity implementado por Profiles) o eventos de integración.
- No se crean proyectos vacíos para módulos futuros.

### 3.3 Módulos y fases previstas

| Módulo | Responsabilidad | Fase de entrada | Estado |
| --- | --- | --- | --- |
| Identity | Usuarios, autenticación, roles y permisos | 1 | Implementado |
| Profiles | Perfiles e identidad social | 1 | Implementado (perfil básico privado) |
| Avatar | Personajes de usuario, componentes, inventario visual | 2 | Implementado (editor modular y persistencia) |
| Knowledge | Fuentes, documentos, conceptos, privacidad | 3 | Implementado (documentos privados, worker, pgvector, búsqueda) |
| AI Content | Generación de publicaciones, quizzes y explicaciones | 4 | Implementado en módulo `Ai` (explicaciones/quizzes; publicaciones de feed pendientes) |
| AI Characters | Personajes IA, memoria y relaciones | 4 | Implementado en módulo `Ai` (8 personajes canónicos, memoria acotada, relaciones) |
| Social | Seguidores, publicaciones, comentarios, reacciones | 5 | No iniciado |
| Feed | Distribución, «Para ti» y «Siguiendo» | 5 | No iniciado |
| Learning | Evaluaciones, progreso y dominio conceptual | 6 | No iniciado |
| Reputation | XP, logros y reputación | 7 | No iniciado |
| Moderation | Reportes, revisión y seguridad | 7 (transversal desde su introducción) | No iniciado |
| Economy | Monedas y ledger transaccional | 8 | No iniciado |
| Marketplace | Objetos, creadores, comisiones y analíticas | 9 | No iniciado |

La tabla es una guía de secuencia, no una obligación de crear todos los proyectos en la fase indicada. Cada fase incorpora solo lo que necesita.

## 4. Frontend

```text
frontend/src/
├── app/                  # App, providers y router
├── components/           # AppLayout, BrandMark, HeroShowcase
├── features/
│   ├── auth/             # API, hooks de sesión, RequireAuth
│   ├── avatar/           # API de avatar y AvatarPreview modular SVG
│   ├── knowledge/        # API de documentos privados y búsqueda semántica
│   ├── ai/               # API de IA y CharacterAvatar canónico
│   ├── profile/          # API de perfil
│   ├── system/           # estado del sistema
│   └── theme/            # ThemeProvider, contexto y toggle
├── lib/                  # cliente HTTP centralizado
├── pages/                # Home, Login, Register, Profile, AvatarEditor, Knowledge, AiStudio, ComingSoon, 404, Error
└── test/                 # configuración de pruebas
```

- **React 19 + TypeScript estricto + Vite 8.**
- **React Router 7** en modo data router (`createBrowserRouter`), con layout `AppLayout` y rutas:
  - `/` Inicio; `/login`; `/register`; `/perfil` (protegida por sesión); `/avatar` (editor protegido por sesión); `/conocimiento` (biblioteca privada y búsqueda, protegida por sesión); `/ia` (estudio de IA protegido por sesión).
  - `/explorar`, `/aprender`, `/comunidad`, `/mensajes`, `/marketplace`: páginas «próximamente» con la fase en la que llegarán.
  - `*`: 404; `ErrorPage` como `errorElement`.
- **Navegación responsive**: cabecera con navegación de escritorio (`lg+`) y barra inferior fija en móvil/tablet para las seis secciones principales; acciones de sesión y tema en cabecera.
- **Sesión**: TanStack Query consulta `GET /api/auth/me`; login/registro actualizan la caché; logout la limpia. Las cookies van con `credentials: 'same-origin'`. `RequireAuth` protege `/perfil` y redirige a `/login`.
- **Tema claro/oscuro**: tokens propios en `src/index.css` con `[data-theme="dark"]`; preferencia guardada en `localStorage` (`agora-theme`) con respaldo `prefers-color-scheme` y script inicial en `index.html` para evitar parpadeo. Botón accesible con `aria-label`.
- **Editor de avatar**: `AvatarEditorPage` carga catálogo y estado con TanStack Query, muestra vista previa modular, pestañas por slot, inventario con piezas bloqueadas deshabilitadas, paleta de colores, materiales, animaciones, guardado con `PUT /api/avatar/me`, estado de cambios sin guardar y descarte. `AvatarPreview` compone capas SVG (mochila, efecto, cuerpo, traje, rostro, sombrero, accesorio) y animaciones CSS `avatar-animation-*`.
- **Conocimiento personal**: `KnowledgePage` permite subir TXT/MD/PDF (multipart, título opcional), lista documentos privados con estado (`pending/processing/ready/failed`) y polling mientras hay procesos activos, elimina documentos y realiza búsquedas semánticas mostrando fragmentos, fuente y similitud. Errores de API/validación y estados vacíos/carga están cubiertos.
- **Estudio de IA**: `AiStudioPage` con pestañas Explicaciones, Quizzes y Personajes IA; selección opcional de documento privado listo; etiquetas visibles de IA y proveedor/modelo; quiz autocorregible con explicación por pregunta; selector de 8 personajes con `CharacterAvatar` canónico e insignia IA; chat con historial, nivel de relación, recuerdos acotados y borrado de conversación/memoria.
- **Cliente HTTP centralizado** en `src/lib/api-client.ts`: JSON, `credentials: 'same-origin'`, parseo de ProblemDetails, `ApiError` con errores por campo, tratamiento de 204, timeout/abort y error de red legible. Los componentes no llaman a `fetch` directamente.
- **Manejo de errores**: validación de contrato de salud y de usuario/perfil en tiempo de ejecución, errores de formulario por campo y generales, estados de carga con skeleton, reintentos en perfil/sesión y `ErrorPage`.
- **Accesibilidad**: HTML semántico, foco visible, `aria-live` para estados, `aria-invalid`/`aria-describedby` en formularios, enlace «Saltar al contenido», animaciones desactivadas con `prefers-reduced-motion`.

## 5. Comunicación frontend ↔ backend

- **Protocolo:** HTTP/JSON sobre `/api`.
- **Mismo origen:** en desarrollo local, Vite proxya `/api` a `http://localhost:5080`; en Docker, Nginx proxya `/api/` a `http://api:8080`. El navegador nunca necesita CORS en la configuración base.
- **Contratos:** la API devuelve JSON en `camelCase`; los contratos vigentes están en [`docs/api/README.md`](../api/README.md).
- **Errores:** `AddProblemDetails()` + `UseExceptionHandler()`; validaciones y conflictos usan ProblemDetails/ValidationProblemDetails. Los endpoints de salud no exponen excepciones ni detalles internos.
- **OpenAPI:** disponible solo en `Development` en `/openapi/v1.json`.
- **Tiempo real:** cuando se necesite (Fase 5+), SignalR se montará bajo `/hubs` y se añadirán los encabezados de upgrade WebSocket al proxy de Nginx. No se instala ahora.
- **Contrato tipado:** por ahora los tipos se mantienen a mano en el frontend y se validan en tiempo de ejecución. Si el contrato crece, se evaluará generación de clientes desde OpenAPI.

## 6. Datos y almacenamiento

- **PostgreSQL 17 + pgvector** como imagen base (`pgvector/pgvector:pg17`) para tener la extensión disponible cuando llegue la búsqueda semántica (Fase 3). La extensión no se activa todavía.
- **EF Core 9 + Npgsql 9**. Cada módulo tiene su `DbContext` y sus migraciones versionadas (ADR 0006). Nombres de tablas y columnas en `snake_case`.
- **Fases 1–2 — tablas**:
  - `users` (`id`, `email`, `normalized_email` único, `password_hash`, `status`, `created_at`, `last_login_at`).
  - `roles` (`id`, `name` único, `description`).
  - `user_roles` (`user_id`, `role_id`).
  - `role_permissions` (`role_id`, `permission`).
  - `profiles` (`user_id` PK, `display_name`, `bio`, `created_at`, `updated_at`).
  - `avatar_items` (`id`, `code` único, `name`, `description`, `slot`, `is_starter`).
  - `avatars` (`user_id` PK, `body_item_id`, `face_item_id`, `outfit_item_id`, opcionales `hat_item_id`, `accessory_item_id`, `backpack_item_id`, `effect_item_id`, `body_color`, `outfit_color`, `material`, `animation`, `created_at`, `updated_at`) con FK a `avatar_items`.
  - `avatar_inventory` (`user_id`, `item_id`, `acquired_at`, `source`, PK compuesta) con FK a `avatar_items`.
  - `knowledge_documents` (`id`, `owner_id`, `title`, `original_file_name`, `content_type`, `size_bytes`, `storage_key`, `status`, `failure_reason`, `extracted_character_count`, `chunk_count`, `embedding_model`, `source_type`, `privacy`, `license`, `permissions`, `provenance`, `moderation_status`, `author`, `created_at`, `updated_at`, `processed_at`).
  - `knowledge_chunks` (`id`, `document_id` FK cascade, `owner_id`, `chunk_index`, `content`, `character_count`, `embedding vector(384)`, `created_at`) con índice HNSW `vector_cosine_ops`. La extensión `vector` se crea al inicializar.
- **Fase 4 — tablas IA** (en `AiDbContext`, PostgreSQL):
  - `ai_characters` (identidad canónica sembrada: código, nombre, rol, personalidad, estilo, relaciones, forma visual, colores, motivo, orden, publicada).
  - `ai_messages` (`user_id`, `character_id`, rol, contenido, fecha; índice por usuario/personaje/fecha).
  - `ai_memories` (`user_id`, `character_id`, resumen, fecha; máximo 5 por usuario/personaje).
  - `ai_relationships` (`user_id` + `character_id` PK, familiaridad, interacciones, última interacción).
  - `ai_usage_logs` (usuario, capacidad, proveedor, modelo, éxito, latencia, unidades, costo estimado, error, fecha).
- **Almacenamiento de documentos:** `IDocumentStorage`; en desarrollo `LocalDocumentStorage` escribe en `%LOCALAPPDATA%\Agora\knowledge` (configurable con `Knowledge:StoragePath`), separado por propietario y fuera de PostgreSQL/Git. El adaptador S3-compatible queda pendiente (ADR 0008).
- **Inicialización**: migraciones y siembra de roles/permisos al arrancar solo si `Database:InitializeOnStartup=true` (activo en `Development`); si la base falla, la API sigue viva y readiness devuelve `503`.
- **Archivos:** los documentos grandes irán a almacenamiento compatible con S3 con controles de acceso; nunca directamente en PostgreSQL. No se añade S3 en Fase 1.
- **Aislamiento:** los documentos privados de un usuario nunca se usan para contenido público ni se exponen a otros usuarios. Esta regla se implementará y probará en Fase 3.
- **Redis / colas:** innecesarios hasta que el procesamiento asíncrono lo justifique (Fase 3+).

## 7. Capa de IA (dirección futura)

No hay integración de IA en Fase 1. La dirección aprobada (ADR-0004) es:

- Interfaces de aplicación por capacidad (generación de texto, embeddings, moderación, etc.), no por proveedor.
- Adaptadores de proveedor en Infrastructure.
- Prompts, plantillas y configuración en backend, nunca dispersos en el frontend.
- Registro de uso, errores, latencia y costos por llamada.
- Validación y trazabilidad de contenido generado; una respuesta del modelo no se considera correcta por defecto.
- Personajes IA con identidad canónica, memoria controlada y etiqueta visible de IA.

## 8. Seguridad (Fase 1)

- La API falla al arrancar si falta `ConnectionStrings:Default`.
- `appsettings.Development.json` contiene solo credenciales locales de desarrollo; no se versionan secretos reales ni `.env`.
- **Autenticación**: cookie `agora.auth` `HttpOnly`, `SameSite=Lax`, `SecurePolicy=SameAsRequest`, 7 días deslizantes. Contraseñas con `PasswordHasher<User>` de ASP.NET Core Identity.
- **Autorización en backend**: políticas por permiso (`profile:read`, `profile:update`, `avatar:read`, `avatar:update`, `knowledge:read`, `knowledge:update`, `ai:read`, `ai:use`, `admin:users:read`) basadas en claims de la cookie. Endpoints de perfil, avatar, conocimiento, IA y administración exigen permiso; el frontend solo oculta/redirige UX. La apariencia del avatar valida catálogo, slot, inventario, paleta, material y animación en backend; la IA valida entradas/salidas y el contexto de conocimiento se filtra por propietario.
- **Aislamiento de conocimiento:** todas las consultas de documentos, detalle, eliminación y búsqueda filtran por `owner_id` del usuario autenticado; acceder a un documento ajeno devuelve `404`. Los archivos se guardan en carpeta por propietario y `LocalDocumentStorage` rechaza claves/rutas que no pertenezcan al propietario. Los documentos son siempre privados; no hay endpoint público.
- **Rate limiting**: ventana fija por IP en `/api/auth/register` y `/api/auth/login` (20/min por defecto, configurable), respuesta 429 ProblemDetails.
- **Errores de login genéricos** para no filtrar existencia de cuentas; el cuerpo de ProblemDetails no incluye trazas en producción.
- **CSRF**: sin CORS, peticiones JSON mismo origen y cookie `SameSite=Lax`. No hay token antiforgery explícito en Fase 1.
- **Observabilidad/seguridad pendientes**: TLS en proxy inverso, CSP, auditoría de operaciones sensibles, recuperación de contraseña, verificación de correo, MFA, bloqueo por intentos fallidos persistente y rate limiting distribuido.
- La API escucha por HTTP en local; en un despliegue real el TLS se termina en un proxy inverso.
- El contenedor de la API se ejecuta con el usuario no root `$APP_UID` de la imagen oficial de .NET.
- Nginx añade `X-Content-Type-Options`, `X-Frame-Options` y `Referrer-Policy`, y oculta la versión (`server_tokens off`).
- Los health checks son anónimos y devuelven solo estados agregados, sin cadenas de conexión ni excepciones.
- La base de datos solo es accesible desde la red interna de Compose para la API; el puerto publicado es una comodidad de desarrollo local.

## 9. Observabilidad

- Logging estructurado integrado de ASP.NET Core; nivel `Information` por defecto y `Microsoft.AspNetCore` en `Warning` fuera de Development.
- El comando SQL de EF Core se registra en `Warning` para evitar ruido y posibles datos sensibles en logs de desarrollo.
- `/api/health` (liveness) y `/api/health/ready` (readiness con PostgreSQL) como base para orquestadores.
- El inicializador de base registra el error si no puede migrar/sembrar al arrancar, sin tumbar la API.
- En fases de IA se añadirá trazabilidad de uso, latencia, errores y costos.

## 10. Riesgos y evolución

- **Versión de .NET:** el entorno dispone de SDK 9.0.100 y runtimes 8/9. .NET 9 es una versión STS ya fuera de soporte en la fecha del proyecto; antes de producción debe autorizarse la actualización a .NET 10 LTS (SDK, imágenes Docker y paquetes). La Fase 1 se implementó sobre .NET 9 para no introducir una SDK no disponible.
- **Docker no verificado en el entorno:** los archivos están preparados y revisados, pero no se ejecutó `docker compose up` porque Docker no está instalado. Debe validarse en una máquina con Docker antes de considerar cerrado el entorno contenerizado.
- **PostgreSQL real:** en Fase 2 se validaron las migraciones `InitialIdentity`, `InitialProfiles` e `InitialAvatar` y los flujos de registro/perfil/avatar contra una instalación local de PostgreSQL 17.12 (no Docker) en este entorno. Las pruebas automatizadas siguen usando EF Core InMemory; Docker Compose sigue sin validar.
- **Alta usuario/perfil no atómica:** son dos contextos/migraciones; si falla la creación del perfil tras guardar el usuario, queda una cuenta sin perfil. Ver ADR 0006.
- **Avatar — limitaciones de Fase 2:** `hat-crown` está bloqueada sin mecanismo de desbloqueo aún; añadir una pieza requiere backend y renderizado frontend por `code`; el avatar solo se ve en el editor (no en perfil público/feed); no hay presets múltiples ni historial.
- **Conocimiento — limitaciones de Fase 3:**
  - No hay `pgvector` oficial para Windows; se instaló la build comunitaria precompilada v1.0.0 para PostgreSQL 17 en el PostgreSQL portable local. Docker usará la imagen oficial `pgvector/pgvector:pg17` cuando se valide.
  - `LocalHashingEmbeddingProvider` produce embeddings deterministas léxicos, no semántica real; se sustituirá por un proveedor real a través de `IEmbeddingProvider` en Fase 4.
  - Almacenamiento local en disco, no S3; el worker hace polling simple no apto aún para múltiples instancias; PDFs escaneados sin OCR o PDFs muy complejos pueden fallar o agotar el timeout de 120 s; sin antivirus/cuotas/dedupe/versionado/reintentos; búsqueda sin umbral de similitud.
- **IA — limitaciones de Fase 4:**
  - `LocalTemplateTextGenerationProvider` no es un modelo de lenguaje real: explicaciones/quizzes son plantillas y el diálogo de personajes es guion determinista. Falta proveedor/modelo real con claves, presupuesto y política de datos.
  - Embeddings de conocimiento siguen siendo léxicos (`local-hash-384-v1`).
  - No hay generación de publicaciones para feed ni persistencia de explicaciones/quizzes; solo respuesta y registro de uso.
  - Sin moderación de contenido IA ni rate limiting específico en `/api/ai`; logs de uso sin panel de administración y costo 0 con proveedor local.
  - Memoria/relaciones heurísticas (resumen truncado, familiaridad +2); identidad visual 2D SVG por especificaciones sembradas.
- **Sin administrador sembrado ni UI de roles:** el rol `Admin` existe y protege `/api/admin/users`, pero la promoción inicial es manual en base de datos.
- **Sin CI ni remoto Git:** no hay pipeline remoto todavía; las verificaciones son locales. Se definirá al conectar el repositorio a un remoto.
- **Nombre e identidad provisionales.** «Agora» y la dirección visual son propuestas de trabajo; no constituyen una decisión definitiva de marca.
