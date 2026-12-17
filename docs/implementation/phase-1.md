# Informe — Fase 1: Fundamentos

- **Fecha:** 2026-12-16
- **Estado:** Completada en lo verificable dentro de este entorno. **Pendiente de validación del usuario para iniciar la Fase 2.**
- **Alcance:** exclusivamente Fase 1. No se implementaron avatares, documentos, funcionalidades de IA, feed social, aprendizaje, economía, marketplace ni perfil público.

## 1. Objetivo

Convertir la base técnica de la Fase 0 en una aplicación funcional con cuentas de usuario: registro, inicio y cierre de sesión, perfil propio editable, roles/permisos comprobados en backend, navegación responsive, tema claro/oscuro y manejo de errores coherente en frontend y API.

## 2. Decisiones y alcance implementado

### 2.1 Backend modular (`Identity` y `Profiles`)

- Nuevos proyectos de módulo con carpetas `Domain`, `Application`, `Infrastructure` y `Api`:
  - `backend/src/Modules/Identity/Agora.Modules.Identity/`
  - `backend/src/Modules/Profiles/Agora.Modules.Profiles/`
- **Identity**
  - Entidades `User`, `Role`, `UserRole`, `RolePermission`, `UserStatus`.
  - `AuthService`: validación de registro/login, hash de contraseña, normalización de email, asignación de rol `Member`, login genérico, lectura de usuario actual y listado admin.
  - Roles y permisos sembrados al inicializar:
    - `Member`: `profile:read`, `profile:update`.
    - `Admin`: `profile:read`, `profile:update`, `admin:users:read`.
  - Autenticación por cookie `agora.auth` (`HttpOnly`, `SameSite=Lax`, `SecurePolicy=SameAsRequest`, 7 días deslizantes). 401/403 en `ProblemDetails` JSON, sin redirecciones HTML.
  - Contraseñas con `PasswordHasher<User>` de ASP.NET Core Identity a través de `IPasswordHasher`.
  - Políticas de autorización por claim de permiso (`profile:read`, `profile:update`, `admin:users:read`).
  - Rate limiting de ventana fija por IP en `/api/auth/register` y `/api/auth/login` (20/min por defecto, configurable con `RateLimiting:AuthPermitLimit`), respuesta `429` ProblemDetails.
  - Endpoints: `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/auth/me`, `GET /api/admin/users`.
  - `IdentityDbContext` con migración versionada `InitialIdentity` (`users`, `roles`, `user_roles`, `role_permissions`, nombres `snake_case`).
- **Profiles**
  - Entidad `Profile` (`DisplayName`, `Bio`, `CreatedAt`, `UpdatedAt`).
  - `ProfileService` con validación (nombre 2–60; biografía ≤ 280; `null` si queda vacía).
  - Endpoints protegidos: `GET /api/profiles/me` (`profile:read`), `PUT /api/profiles/me` (`profile:update`). No hay perfil público todavía.
  - `ProfilesDbContext` con migración versionada `InitialProfiles` (`profiles`).
  - `ProfileGatewayAdapter` implementa `IProfileGateway` de Identity para aprovisionar el perfil en el registro y leer el nombre visible sin cruzar tablas.
- **Host (`Agora.Api`)**
  - Registra ambos módulos, `UseRateLimiter`, `UseAuthentication`, `UseAuthorization` y mapea endpoints.
  - Inicialización al arrancar controlada por `Database:InitializeOnStartup` (activa en `Development`): aplica migraciones y siembra roles/permisos; si PostgreSQL no responde, registra el error y la API sigue arrancando (liveness 200, readiness 503).
  - `AgoraDbContext` permanece vacío y se mantiene para readiness.
- **Decisiones registradas:** ADR 0005 (autenticación cookie + permisos) y ADR 0006 (persistencia/migraciones por módulo).

### 2.2 Frontend

- **Sesión y auth**
  - `features/auth/auth-api.ts`: registro, login, logout y consulta de sesión con validación de contrato en runtime.
  - `features/auth/auth-hooks.ts`: TanStack Query para `/api/auth/me` y mutaciones que actualizan/limpian la caché.
  - `RequireAuth`: protege `/perfil`, muestra carga/error y redirige a `/login` recordando el destino.
- **Páginas**
  - `LoginPage` y `RegisterPage`: formularios accesibles, estados de envío, errores generales y por campo provenientes de ProblemDetails, enlaces cruzados.
  - `ProfilePage`: carga del perfil, edición de nombre visible/biografía con contador, guardado contra API, error/retry y estado de éxito; muestra email y roles.
  - `ComingSoonPage`: páginas honestas para Explorar, Aprender, Comunidad, Mensajes y Marketplace con la fase futura correspondiente.
  - `ErrorPage` para errores de ruta y `NotFoundPage` actualizada; `HomePage` actualizada a Fase 1 conservando identidad visual y estado del sistema.
- **Navegación responsive**
  - `AppLayout` con cabecera, navegación de escritorio (Inicio, Explorar, Aprender, Comunidad, Mensajes, Marketplace), barra inferior fija en móvil/tablet, acciones de sesión y enlace «Saltar al contenido».
- **Tema claro/oscuro**
  - `ThemeProvider` + `useTheme` + `ThemeToggle`: tokens CSS con `[data-theme="dark"]`, persistencia en `localStorage` (`agora-theme`), respaldo `prefers-color-scheme`, script inicial en `index.html` para evitar parpadeo y botón accesible.
  - Superficies pasadas a token `panel`, token `danger` para errores y ajustes en `SystemStatus`/`HeroShowcase` para mantener contraste en ambos temas.
- **Cliente HTTP y errores**
  - `api-client.ts` ampliado: `requestJson`/`postJson`/`putJson`/`getJson`, `credentials: 'same-origin'`, parseo de ProblemDetails/ValidationProblemDetails, `ApiError` con `fieldErrors`, soporte 204 y mensaje legible de fallo de red.
- **Pruebas frontend añadidas:** login (error y redirección), perfil (carga/guardado y redirección sin sesión), tema (cambio/persistencia) y se adaptó el mock de `SystemStatus` al nuevo parser.

### 2.3 Infraestructura y documentación

- `backend/Dockerfile` actualizado para restaurar/publicar con los nuevos proyectos de módulo (no se construyó la imagen: Docker no está disponible).
- `Agora.Api.http` ampliado con ejemplos de registro/login/perfil/logout.
- `README.md`, `docs/architecture/overview.md`, `docs/api/README.md`, `docs/architecture/conventions.md` (corregida la referencia `fase-N.md` → `phase-N.md`), `docs/product/roadmap.md`, `docs/decisions/README.md`, ADRs 0005/0006 y estado en `AGENTS.md` actualizados.

## 3. Archivos nuevos y modificados

**Backend nuevos**

```text
backend/src/Modules/Identity/Agora.Modules.Identity/
  Agora.Modules.Identity.csproj
  Domain/Permissions.cs, UserStatus.cs, User.cs, Role.cs, UserRole.cs, RolePermission.cs
  Application/AuthService.cs
  Application/Abstractions/IUserRepository.cs, IRoleRepository.cs, IPasswordHasher.cs, IProfileGateway.cs
  Application/Common/OperationResult.cs
  Application/Contracts/AuthContracts.cs
  Infrastructure/Persistence/IdentityDbContext.cs, IdentityDbContextFactory.cs,
    UserRepository.cs, RoleRepository.cs, IdentityDatabaseInitializer.cs, Migrations/*
  Infrastructure/Security/PasswordHasherAdapter.cs
  Api/IdentityEndpoints.cs

backend/src/Modules/Profiles/Agora.Modules.Profiles/
  Agora.Modules.Profiles.csproj
  Domain/Profile.cs
  Application/ProfileService.cs
  Application/Abstractions/IProfileRepository.cs
  Application/Contracts/ProfileContracts.cs
  Infrastructure/Persistence/ProfilesDbContext.cs, ProfilesDbContextFactory.cs,
    ProfileRepository.cs, ProfileGatewayAdapter.cs, ProfilesDatabaseInitializer.cs, Migrations/*
  Api/ProfileEndpoints.cs

backend/tests/Agora.Api.Tests/AuthApiFactory.cs
backend/tests/Agora.Api.Tests/AuthEndpointsTests.cs
```

**Backend modificados**

```text
backend/Agora.sln
backend/Directory.Packages.props
backend/Dockerfile
backend/src/Agora.Api/Agora.Api.csproj
backend/src/Agora.Api/Program.cs
backend/src/Agora.Api/appsettings.Development.json
backend/src/Agora.Api/Agora.Api.http
backend/tests/Agora.Api.Tests/Agora.Api.Tests.csproj
backend/tests/Agora.Api.Tests/HealthEndpointsTests.cs
```

**Frontend nuevos**

```text
frontend/src/components/AppLayout.tsx
frontend/src/features/auth/auth-api.ts, auth-hooks.ts, RequireAuth.tsx
frontend/src/features/profile/profile-api.ts
frontend/src/features/theme/ThemeProvider.tsx, theme-context.ts, ThemeToggle.tsx, ThemeProvider.test.tsx
frontend/src/pages/LoginPage.tsx, LoginPage.test.tsx, RegisterPage.tsx,
  ProfilePage.tsx, ProfilePage.test.tsx, ComingSoonPage.tsx, ErrorPage.tsx
```

**Frontend modificados**

```text
frontend/index.html
frontend/src/app/App.tsx
frontend/src/app/router.tsx
frontend/src/components/HeroShowcase.tsx
frontend/src/features/system/SystemStatus.tsx
frontend/src/features/system/SystemStatus.test.tsx
frontend/src/index.css
frontend/src/lib/api-client.ts
frontend/src/pages/HomePage.tsx
frontend/src/pages/NotFoundPage.tsx
```

**Documentación nueva/modificada**

```text
docs/decisions/0005-autenticacion-cookie-y-permisos.md
docs/decisions/0006-persistencia-por-modulo.md
docs/decisions/README.md
docs/architecture/overview.md
docs/architecture/conventions.md
docs/api/README.md
docs/product/roadmap.md
docs/implementation/phase-1.md
README.md
AGENTS.md
```

## 4. Dependencias

- **Backend:** sin paquetes NuGet nuevos de runtime; los módulos usan los paquetes ya presentes (`Microsoft.EntityFrameworkCore`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Design`) y el `FrameworkReference` de ASP.NET Core para `PasswordHasher`. Se añadió `Microsoft.EntityFrameworkCore.Relational` 9.0.23 como referencia directa para alinear versiones y eliminar el conflicto `MSB3277`, y `Microsoft.EntityFrameworkCore.InMemory` 9.0.23 solo para pruebas.
- **Frontend:** sin dependencias npm nuevas.

## 5. Comandos para ejecutar

```powershell
# Stack completo (requiere Docker + Compose v2)
Copy-Item .env.example .env
docker compose up --build

# Desarrollo local
Copy-Item .env.example .env
docker compose up -d db
dotnet run --project backend/src/Agora.Api

cd frontend
npm install
npm run dev

# Verificación
dotnet test backend/Agora.sln --configuration Release
dotnet format backend/Agora.sln --verify-no-changes --no-restore
cd frontend
npm run lint
npm run typecheck
npm test
npm run build
```

## 6. Pruebas realizadas y resultados reales

| Comprobación | Comando | Resultado |
| --- | --- | --- |
| Build + pruebas backend | `dotnet test backend/Agora.sln --configuration Release` | **10/10 pruebas pasan**, 0 fallos, sin warnings; duración ~1 s |
| Formato backend | `dotnet format backend/Agora.sln --verify-no-changes --no-restore` | Exit code 0 (se ejecutó `dotnet format` para normalizar migraciones generadas e imports) |
| Lint frontend | `npm run lint` | Exit code 0, sin hallazgos |
| Tipos frontend | `npm run typecheck` | Exit code 0 |
| Pruebas frontend | `npm test` | **4 archivos, 8/8 pruebas pasan** |
| Build frontend | `npm run build` | Éxito; 90 módulos; JS 394.83 kB (119.98 kB gzip), CSS 46.97 kB (11.97 kB gzip) |

### 6.1 Pruebas backend (`backend/tests/Agora.Api.Tests/`)

- `HealthEndpointsTests` (3): liveness 200, readiness 200 con check sano, readiness 503 con check no sano. Usan `HealthApiFactory` con `Database:InitializeOnStartup=false`.
- `AuthEndpointsTests` (7, con `AuthApiFactory` y EF Core InMemory):
  1. Registro válido crea cuenta, cookie `HttpOnly`/`SameSite=Lax`, perfil inicial, hash de contraseña no plano.
  2. Registro con email duplicado (mayúsculas distintas) devuelve 409 con error en `email`.
  3. Registro inválido devuelve 400 con errores de `email`, `password` y `displayName`.
  4. Login/logout: logout invalida sesión, login incorrecto devuelve 401 genérico, login válido devuelve 200 y recupera nombre visible; logout final devuelve 401 en `/auth/me`.
  5. Perfil: 401 sin sesión, validación 400 de nombre/biografía, actualización 200 y reflejo en `/auth/me`.
  6. Administración: `Member` recibe 403 en `/api/admin/users`; tras asignar rol `Admin` y relogin, devuelve lista con el rol.
  7. Rate limiting: con límite 2, tercera petición a login devuelve 429.

### 6.2 Pruebas frontend (`frontend/src/`)

- `features/system/SystemStatus.test.tsx` (3): estados healthy/503/red y reintento.
- `pages/LoginPage.test.tsx` (2): muestra detalle de error 401 del backend; redirige a `/perfil` tras login correcto.
- `pages/ProfilePage.test.tsx` (2): carga perfil, edita y envía PUT; redirige a `/login` sin sesión.
- `features/theme/ThemeProvider.test.tsx` (1): alterna tema claro/oscuro y persiste en `localStorage` y `data-theme`.

### 6.3 Smoke tests de ejecución real

- **API** (DLL Release, `Development`, `http://127.0.0.1:5080`, sin PostgreSQL):
  - `GET /api/health` → `200` con `status: healthy`, `checks.self: healthy`.
  - `GET /api/health/ready` → `503`.
  - `GET /api/auth/me` → `401`.
  - `GET /api/profiles/me` → `401`.
  - `GET /openapi/v1.json` → `200`.
  - La API arrancó pese a no poder inicializar la base (el inicializador capturó el error), manteniendo liveness.
- **Frontend** (build de producción servido con `vite preview` + Microsoft Edge headless):
  - `/login` renderizó el formulario («Correo electrónico», «Contraseña», «Iniciar sesión»), la navegación principal y móvil y el botón de tema (`Cambiar a tema…`).
  - No se realizó una revisión visual completa de todos los viewports ni de todas las rutas en navegador real durante esta fase; la verificación responsive se apoyó en el layout implementado y el smoke headless de la ruta de login.

## 7. Problemas pendientes y riesgos conocidos

1. **PostgreSQL real no validado.** Docker y PostgreSQL/`psql` siguen sin estar disponibles en este entorno. Las migraciones `InitialIdentity` e `InitialProfiles` se generaron y compilaron, pero no se aplicaron contra PostgreSQL; las pruebas usan EF Core InMemory, que no valida restricciones SQL, índices únicos ni tipos `timestamptz` reales.
2. **Docker no verificado.** `compose.yaml` y `Dockerfile` se actualizaron y revisaron, pero no se ejecutó `docker compose up --build` ni se construyó la imagen. Debe validarse en una máquina con Docker antes de cerrar el entorno contenerizado.
3. **Alta de usuario + perfil no atómica.** Usuario y perfil se guardan con dos `DbContext`/`SaveChanges` separados. Si fallara la creación del perfil tras guardar el usuario, quedaría una cuenta sin perfil; se documenta en ADR 0006 y se revisará con transacción compartida/evento/outbox cuando sea necesario.
4. **Sin administrador sembrado ni UI de roles.** El rol `Admin` existe y protege `/api/admin/users`, pero la promoción inicial es manual en base de datos (SQL documentado en README). No hay endpoint para asignar/revocar roles ni pantalla de administración.
5. **Seguridad de cuentas incompleta para producción.** No hay verificación de correo, recuperación/cambio de contraseña, MFA, bloqueo persistente de intentos, revocación de sesiones por cambio de permisos ni token antiforgery explícito (mitigado con `SameSite=Lax` + JSON mismo origen). Rate limiter en memoria por instancia; en varios nodos requerirá almacén distribuido.
6. **Cookies/TLS en producción.** `SecurePolicy=SameAsRequest` funciona en HTTPS, pero el TLS se termina en proxy inverso; faltan forwarded headers, CSP y endurecimiento de cabeceras para cookies/cookies cross-site si cambia el despliegue.
7. **Versión de .NET.** Se mantiene .NET 9 (SDK 9.0.100) porque .NET 10 LTS no está instalado. .NET 9 es STS y ya fuera de soporte; antes de producción debe decidirse la migración a .NET 10.
8. **Sin CI ni remoto Git.** Las verificaciones son locales; se definirá pipeline al conectar el remoto.
9. **Conflicto de entorno con C# Dev Kit.** En este entorno, `dotnet test` falló inicialmente por variables inyectadas por la extensión de VS Code (`EnableProjectDataOnBuild` / `EnableProjectDataInProjectFolder` incompatibles con SDK 9). Se resolvió en la sesión desactivándolas; no es un problema del repositorio, pero puede repetirse al ejecutar desde esa terminal.
10. **Nombre e identidad provisionales.** «Agora» y la dirección visual siguen siendo propuestas de trabajo.

## 8. Decisiones que requieren autorización

1. **Validación de Fase 1 e inicio de Fase 2 — Avatares.** No se avanzó a Fase 2.
2. **Estrategia de versión .NET:** migrar a .NET 10 LTS antes de Fase 2 (recomendado para no construir sobre versión fuera de soporte) o continuar en .NET 9 y planificar la actualización antes de producción.
3. **Validación de Docker/PostgreSQL:** confirmar si el usuario validará `docker compose up --build` en un entorno con Docker o si se debe preparar/instalar Docker en este equipo.
4. **Administración de roles:** decidir si en una fase próxima se añade gestión de roles/usuarios o un mecanismo de bootstrap de administrador (por ejemplo configuración explícita en desarrollo), manteniendo la asignación manual actual como limitación aceptada.
5. **Alcance de seguridad de cuentas:** confirmar que verificación de correo, recuperación de contraseña, MFA y bloqueo persistente quedan fuera de Fase 1 y se planifican antes de producción.

## 9. Conclusión

La Fase 1 queda implementada en lo verificable en este entorno: módulos `Identity` y `Profiles` con migraciones versionadas, autenticación por cookie con hashing seguro y permisos en backend, perfil propio editable, rate limiting, frontend con sesión, navegación responsive, tema claro/oscuro y manejo de errores, 10 pruebas backend y 8 frontend en verde, formato/lint/typecheck/build correctos y smoke tests de API y frontend. Las limitaciones (PostgreSQL/Docker no disponibles, .NET 9, promoción manual de admin, ausencia de recuperación de cuenta y revisión visual completa limitada) están explícitas. **No se avanzó a la Fase 2.**
