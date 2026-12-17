# Informe — Fase 2: Avatares

- **Fecha:** 2026-12-16
- **Estado:** Completada en lo verificable dentro de este entorno. **Pendiente de validación del usuario para iniciar la Fase 3.**
- **Alcance:** exclusivamente Fase 2. No se implementaron documentos, IA, feed social, aprendizaje, economía, marketplace ni personajes IA dentro del editor.

## 1. Objetivo

Entregar un editor de personajes funcional con modelo de avatar modular, catálogo inicial, inventario, equipamiento, persistencia de apariencia y primeras animaciones, manteniendo los personajes IA independientes de este sistema (ADR 0007).

## 2. Diagnóstico previo: cuentas bloqueadas por falta de PostgreSQL

Al validar la Fase 1 en ejecución real se detectó que `POST /api/auth/register` devolvía `500` porque no había PostgreSQL escuchando en `127.0.0.1:5432` (`NpgsqlException: Failed to connect to 127.0.0.1:5432`). En el entorno inicial solo existía `choco` sin permisos de administrador y no había Docker ni PostgreSQL.

### Solución aplicada en el entorno local

- Se instaló **PostgreSQL 17.12 portable** (binarios oficiales de EnterpriseDB, sin instalador ni permisos de administrador) en:
  - Binarios: `%USERPROFILE%\.local\agora\postgresql-17.12\pgsql\bin`
  - Datos: `%USERPROFILE%\.local\agora\pgdata`
  - Logs: `%USERPROFILE%\.local\agora\logs`
- Se inicializó el clúster con usuario `agora` / contraseña `agora_local_dev`, base `agora` y puerto `5432`, coincidiendo con `appsettings.Development.json` y `.env.example`.
- Se arrancó el proceso `postgres.exe` en segundo plano y se reinició la API para que aplicara las migraciones y sembrara roles/permisos/catálogo.
- **pgvector no se instaló**: no se usa todavía (la extensión está prevista para Fase 3, cuando llegue la búsqueda semántica).
- La API debe arrancarse desde `backend/src/Agora.Api` o con su configuración de entorno para que cargue `appsettings.Development.json`; ejecutar el DLL desde la raíz del repo sin `ASPNETCORE_CONTENT_ROOT` dejaba `Database:InitializeOnStartup=false` y no aplicaba migraciones.

Validación real contra PostgreSQL (a través del proxy de Vite en `http://localhost:5173/api`):

- Registro real → `201`, cookie de sesión, rol `Member` con permisos `avatar:read`, `avatar:update`, `profile:read`, `profile:update`.
- `/api/health/ready` → `200`.
- Tablas creadas: `users`, `roles`, `user_roles`, `role_permissions`, `profiles`, `avatar_items`, `avatars`, `avatar_inventory`.
- Catálogo con 18 piezas (17 starter + `hat-crown` bloqueada).
- `GET /api/avatar/me` → avatar por defecto e inventario de 17 piezas.
- `PUT /api/avatar/me` → actualización de cuerpo, rostro, traje, sombrero, efecto, colores, material y animación; persistida y releída correctamente.
- Las cuentas de prueba creadas durante la validación se eliminaron después.

## 3. Alcance implementado

### 3.1 Backend — módulo `Avatar`

- Nuevo proyecto `backend/src/Modules/Avatar/Agora.Modules.Avatar/` con carpetas `Domain`, `Application`, `Infrastructure` y `Api`.
- **Domain**: `AvatarItem`, `UserAvatar`, `InventoryItem`, `AvatarSlot`, `AvatarMaterial`, `AvatarAnimation`, `AvatarOptions` (paleta de 8 colores, materiales `matte/glossy/metallic`, animaciones `idle/wave/bounce`).
- **Application**: `AvatarService` con:
  - catálogo ordenado y opciones;
  - inicialización perezosa del avatar por defecto y del inventario starter;
  - validación de apariencia: piezas existentes, slot correcto, pertenencia al inventario, colores de paleta, material y animación válidos;
  - resultado de validación con errores por campo.
- **Infrastructure**:
  - `AvatarDbContext` con tablas `avatar_items`, `avatars`, `avatar_inventory`, nombres `snake_case`, índices únicos y FKs a `avatar_items`.
  - Migración `InitialAvatar`.
  - `AvatarDatabaseInitializer` idempotente: aplica migración y siembra 17 piezas starter + `hat-crown` (`isStarter: false`).
- **Api**: `AddAvatarModule` / `MapAvatarEndpoints`; endpoints `GET /api/avatar/catalog`, `GET /api/avatar/me`, `PUT /api/avatar/me` con permisos `avatar:read` / `avatar:update`.
- **Identity**: nuevos permisos `avatar:read` y `avatar:update` añadidos a `Member` y `Admin`; el inicializador sincroniza los permisos de roles existentes al arrancar.
- **Host**: registra y mapea Avatar; inicializador incluido en el arranque controlado; `Agora.Api.csproj`, solución y `Dockerfile` actualizados.

### 3.2 Frontend — editor de avatar

- `features/avatar/avatar-api.ts`: contratos y validación runtime de catálogo, estado y actualización.
- `features/avatar/AvatarPreview.tsx`: personaje SVG modular por capas (mochila, efecto, cuerpo, traje, rostro, sombrero, accesorio) que interpreta `code`, colores, material y animación; tres formas de cuerpo, tres rostros, tres trajes, dos sombreros equipables, dos accesorios, dos mochilas y dos efectos; overlay de brillo/metal.
- `pages/AvatarEditorPage.tsx`:
  - carga catálogo y estado con TanStack Query (skeleton y reintento);
  - vista previa en vivo con animación seleccionada;
  - pestañas por slot (Cuerpo, Rostro, Traje, Sombrero, Accesorio, Mochila, Efecto);
  - inventario con contador de desbloqueados y pieza bloqueada deshabilitada (`Corona de ideas`);
  - opción «Ninguno» para slots opcionales;
  - paleta de color de cuerpo y traje, materiales y animaciones;
  - guardado con `PUT /api/avatar/me`, errores por campo/generales, estado «Cambios sin guardar», descartar y confirmación accesible.
- Ruta protegida `/avatar` y acceso desde `ProfilePage` («Personalizar mi avatar»); copia de portada/footer actualizada a Fase 2.
- Animaciones CSS `avatar-animation-idle/wave/bounce` y `avatar-effect-pulse` en `index.css`; la regla global `prefers-reduced-motion` las desactiva.
- Pruebas nuevas: `AvatarPreview.test.tsx` (2) y `AvatarEditorPage.test.tsx` (1).

### 3.3 Documentación

- ADR 0007 — Avatar modular por componentes e inventario.
- `docs/implementation/phase-2.md` (este informe).
- Actualizados `README.md` (incluye PostgreSQL local sin Docker y editor de avatar), `AGENTS.md`, roadmap, arquitectura, API, índice de ADRs y `docs/api/README.md`.

## 4. Archivos nuevos y modificados

**Backend nuevos**

```text
backend/src/Modules/Avatar/Agora.Modules.Avatar/
  Agora.Modules.Avatar.csproj
  Domain/AvatarEnums.cs, AvatarOptions.cs, AvatarItem.cs, UserAvatar.cs, InventoryItem.cs
  Application/AvatarService.cs
  Application/Abstractions/IAvatarRepository.cs
  Application/Contracts/AvatarContracts.cs
  Infrastructure/Persistence/AvatarDbContext.cs, AvatarDbContextFactory.cs,
    AvatarRepository.cs, AvatarDatabaseInitializer.cs, Migrations/*
  Api/AvatarEndpoints.cs
backend/tests/Agora.Api.Tests/AvatarEndpointsTests.cs
docs/decisions/0007-avatar-modular-por-componentes.md
docs/implementation/phase-2.md
frontend/src/features/avatar/avatar-api.ts, AvatarPreview.tsx, AvatarPreview.test.tsx
frontend/src/pages/AvatarEditorPage.tsx, AvatarEditorPage.test.tsx
```

**Backend modificados**

```text
backend/Agora.sln
backend/Dockerfile
backend/src/Agora.Api/Agora.Api.csproj
backend/src/Agora.Api/Program.cs
backend/src/Modules/Identity/Agora.Modules.Identity/Domain/Permissions.cs
backend/src/Modules/Identity/Agora.Modules.Identity/Api/IdentityEndpoints.cs
backend/tests/Agora.Api.Tests/AuthApiFactory.cs
```

**Frontend modificados**

```text
frontend/index.html
frontend/src/app/router.tsx
frontend/src/components/AppLayout.tsx
frontend/src/index.css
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

## 5. Dependencias y entorno

- Sin paquetes NuGet nuevos: el módulo Avatar usa EF Core/Npgsql/Design ya centralizados y el framework ASP.NET Core compartido.
- Sin dependencias npm nuevas.
- **Instalado fuera del repositorio:** PostgreSQL 17.12 portable en `%USERPROFILE%\.local\agora` y datos en `%USERPROFILE%\.local\agora\pgdata`. No se versiona nada de esto.
- No se instaló pgvector ni Docker.

## 6. Pruebas realizadas y resultados reales

| Comprobación | Comando | Resultado |
| --- | --- | --- |
| Formato backend | `dotnet format backend/Agora.sln --verify-no-changes --no-restore` | Exit code 0 |
| Build + pruebas backend | `dotnet test backend/Agora.sln --configuration Release` | **14/14 pruebas pasan**, 0 fallos, sin warnings; ~4 s |
| Lint frontend | `npm run lint` | Exit code 0 |
| Tipos frontend | `npm run typecheck` | Exit code 0 |
| Pruebas frontend | `npm test` | **6 archivos, 11/11 pruebas pasan** |
| Build frontend | `npm run build` | Éxito; 93 módulos; JS 415.72 kB (124.48 kB gzip), CSS 51.95 kB (12.69 kB gzip) |
| Migraciones y flujos reales | API + PostgreSQL local + proxy Vite | Registro 201, readiness 200, catálogo 200 (18 piezas), avatar GET 200 (17 starter), avatar PUT 200 y persistido |

### 6.1 Pruebas backend añadidas (`AvatarEndpointsTests`, 4)

1. Endpoints de avatar requieren autenticación (401 en catálogo, estado y actualización).
2. Usuario nuevo: catálogo con opciones y pieza bloqueada, avatar por defecto e inventario starter sin la pieza bloqueada.
3. Actualización válida con piezas modulares, colores, material y animación; persiste y se relee.
4. Actualización inválida devuelve errores de slot/color/material/animación y la pieza bloqueada devuelve error de inventario.

### 6.2 Pruebas frontend añadidas (3)

- `AvatarPreview`: composición de capas, animación y material; omisión de capas opcionales.
- `AvatarEditorPage`: inventario bloqueado deshabilitado, selección de pieza, cambio de animación y envío PUT con el cuerpo esperado.

## 7. Problemas pendientes y riesgos conocidos

1. **Docker sigue sin validar.** `compose.yaml`, `Dockerfile` y `nginx.conf` no se ejecutaron en contenedores porque Docker no está instalado. La validación real se hizo con PostgreSQL portable local.
2. **pgvector no instalado.** No se necesita en Fase 2; para la Fase 3 (búsqueda semántica) habrá que instalarlo/compilarlo o usar PostgreSQL con pgvector (por ejemplo la imagen Docker).
3. **Pieza bloqueada sin desbloqueo.** `hat-crown` (`isStarter: false`) se muestra bloqueada pero no existe todavía economía/inventario de recompensas para obtenerla.
4. **Catálogo y renderizado acoplados por `code`.** Añadir una pieza exige backend (siembra/catálogo) y su capa en `AvatarPreview`.
5. **Avatar solo visible en el editor.** No se muestra todavía en perfil público, cabecera ni feed (no hay perfil público hasta fases posteriores).
6. **Sin presets múltiples, historial de cambios ni bloqueo optimista** en la inicialización perezosa del inventario/avatar.
7. **Seguridad de cuentas pendiente de producción:** verificación de correo, recuperación de contraseña, MFA, revocación de sesiones, token antiforgery explícito y rate limiting distribuido.
8. **.NET 9 STS fuera de soporte.** Sigue pendiente decidir migración a .NET 10 LTS.
9. **Sin CI ni remoto Git.** Verificaciones locales.
10. **Revisión visual limitada.** Se validaron build, pruebas, DOM y endpoints reales; no se hizo una revisión visual completa con capturas de todos los viewports del editor de avatar.

## 8. Decisiones que requieren autorización

1. **Validación de la Fase 2 e inicio de la Fase 3 — Knowledge Engine** (subida de documentos, extracción, procesamiento asíncrono, fragmentación, embeddings, búsqueda semántica, permisos y aislamiento). **No se avanzó a Fase 3.**
2. **pgvector para Fase 3:** decidir si se instala/compila pgvector en el PostgreSQL local o si se migra a un entorno con Docker/PostgreSQL+pgvector.
3. **Estrategia .NET:** migrar a .NET 10 LTS antes de Fase 3 o continuar en .NET 9.
4. **Almacenamiento de archivos de Fase 3:** confirmar proveedor compatible con S3/local para desarrollo y su configuración.
5. **Alcance de seguridad de cuentas** y **gestión de roles/administrador**: siguen pendientes de decisión.

## 9. Conclusión

La Fase 2 queda implementada y verificada: módulo `Avatar` con migración aplicada en PostgreSQL real, catálogo de 18 piezas (17 starter + 1 bloqueada), inventario, validación backend de compatibilidad, persistencia de apariencia, editor responsive con vista previa SVG modular y animaciones, 14 pruebas backend y 11 frontend en verde, formato/lint/typecheck/build correctos y flujo real registro → catálogo → avatar → actualización persistida. Además se resolvió la causa por la que no se podían crear cuentas instalando PostgreSQL 17.12 portable local. Las limitaciones (Docker/pgvector, .NET 9, pieza bloqueada sin desbloqueo, seguridad de cuentas y revisión visual limitada) están explícitas. **No se avanzó a la Fase 3.**
