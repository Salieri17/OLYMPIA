# Agora

> Plataforma social de aprendizaje con IA. **Agora es un nombre provisional** mientras se confirma la identidad del producto.

Agora combinará una experiencia de red social moderna con aprendizaje, contenido verificable y personajes controlados por IA. Este repositorio contiene la base técnica de la **Fase 4** y se gobierna por el [prompt maestro](MASTER_PROMPT.md), que es la fuente de verdad del producto y del proceso de trabajo.

- **Estado actual:** Fases 0–4 completadas y validadas por el usuario (cuentas/sesión/perfil, roles/permisos, avatares modulares, conocimiento personal privado con pgvector y buscador semántico, y AI Engine con explicaciones/quizzes validados, 8 personajes IA canónicos, memoria acotada, relaciones, etiquetado IA y registro de uso). Ver [informe de Fase 4](docs/implementation/phase-4.md).
- **Siguiente fase:** Fase 5 — Social Feed (pendiente de inicio/autorización).
- **Qué no existe todavía:** feed social, publicaciones/comunidad, aprendizaje adaptativo, economía, marketplace, perfil público ni visualización del avatar fuera del editor. El proveedor de IA por defecto es local por plantillas (`local-template`); se puede activar uno real compatible con OpenAI/Ollama con `Ai:Provider=openai-compatible` y `Ai:OpenAiCompatible:*` (ver `docs/implementation/phase-4.md`). Las reglas de personalidad de personajes viven en Markdown en `backend/src/Modules/Ai/Agora.Modules.Ai/Prompts/`.

## Requisitos

| Herramienta | Versión usada | Notas |
| --- | --- | --- |
| .NET SDK | 9.0.100 | `dotnet --version`; .NET 10 LTS pendiente de decisión |
| Node.js | 24.11.1 | `node --version`; Vite 8 requiere `^20.19.0` o `>=22.12.0` |
| npm | 11.15.0 | `npm --version` |
| Docker + Compose v2 | No disponible en el entorno de desarrollo | Necesario para el stack completo o para PostgreSQL local |
| Git | 2.53.0 | `git --version` |

## Arranque rápido

### Opción A — Stack completo con Docker Compose

```powershell
Copy-Item .env.example .env
docker compose up --build
```

En macOS/Linux: `cp .env.example .env && docker compose up --build`.

| Servicio | URL local |
| --- | --- |
| Aplicación web | http://localhost:5173 |
| API (liveness) | http://localhost:5080/api/health |
| API (readiness) | http://localhost:5080/api/health/ready |
| OpenAPI (solo `Development`) | http://localhost:5080/openapi/v1.json |
| PostgreSQL | `localhost:5432` (credenciales locales de `.env`) |

En `Development`, la API aplica las migraciones de `Identity`, `Profiles`, `Avatar`, `Knowledge` y `Ai`, siembra roles/permisos, catálogo inicial de avatar y los 8 personajes IA canónicos al arrancar (`Database:InitializeOnStartup=true`). El proveedor de IA por defecto es local por plantillas (`local-template`), sin claves externas. El worker de conocimiento se activa con `Knowledge:ProcessingEnabled=true` y guarda archivos en `%LOCALAPPDATA%\Agora\knowledge` (configurable con `Knowledge:StoragePath`). Si PostgreSQL aún no está listo, la API sigue arrancando, `/api/health` responde `200` y `/api/health/ready` responde `503`.

Para detener el stack: `docker compose down`. Para eliminar también los datos locales: `docker compose down -v`.

> `.env` no se versiona. Los valores de `.env.example` son solo para desarrollo local.

### Opción B — Desarrollo local con hot reload

1. Levanta PostgreSQL (y pgvector) con Docker:

   ```powershell
   Copy-Item .env.example .env
   docker compose up -d db
   ```

2. Arranca la API:

   ```powershell
   dotnet run --project backend/src/Agora.Api
   ```

   La API escucha en `http://localhost:5080`. En `Development` usa la cadena de conexión local de `appsettings.Development.json` (`agora` / `agora_local_dev`), que coincide con `.env.example`. Si cambias las credenciales en `.env`, define `ConnectionStrings__Default` en el entorno antes de arrancar la API.

3. Arranca el frontend en otra terminal:

   ```powershell
   cd frontend
   npm install
   npm run dev
   ```

   Vite sirve la web en `http://localhost:5173` y proxya `/api/*` hacia `http://localhost:5080`. Para cambiar el destino del proxy: `VITE_API_PROXY_TARGET=http://localhost:5081 npm run dev`.

### PostgreSQL local sin Docker (entorno actual)

En este equipo no hay Docker ni permisos de administrador para instalar servicios. Se instaló **PostgreSQL 17.12 portable** en el perfil de usuario:

```text
Binarios: %USERPROFILE%\.local\agora\postgresql-17.12\pgsql\bin
Datos:    %USERPROFILE%\.local\agora\pgdata
Logs:     %USERPROFILE%\.local\agora\logs
```

Base local: `agora`, usuario `agora`, contraseña `agora_local_dev`, puerto `5432` (coincide con `appsettings.Development.json` y `.env.example`). También se instaló **pgvector 1.0.0** para PostgreSQL 17 Windows (build precompilada comunitaria: `vector.dll` en `pgsql\lib` y `vector.control`/`vector--*.sql` en `pgsql\share\extension`) y se creó la extensión `vector` en la base `agora`. Para arrancarlo/detenerlo:

```powershell
$pg = "$env:USERPROFILE\.local\agora\postgresql-17.12\pgsql\bin"

# Arrancar en segundo plano
Start-Process "$pg\postgres.exe" -ArgumentList '-D', "`"$env:USERPROFILE\.local\agora\pgdata`"" -WindowStyle Hidden

# Comprobar
& "$pg\pg_ctl.exe" -D "$env:USERPROFILE\.local\agora\pgdata" status

# Detener
& "$pg\pg_ctl.exe" -D "$env:USERPROFILE\.local\agora\pgdata" stop
```

Si PostgreSQL se reinicia, la API debe arrancarse después para aplicar/verificar migraciones (o reiniciarse si ya estaba levantada y falló la inicialización).

### Probar cuentas, avatar, conocimiento y administración en local

- Registro: http://localhost:5173/register
- Login: http://localhost:5173/login
- Perfil propio: http://localhost:5173/perfil (requiere sesión)
- Editor de avatar: http://localhost:5173/avatar (requiere sesión; también accesible desde «Personalizar mi avatar» en el perfil)
- Conocimiento personal: http://localhost:5173/conocimiento (requiere sesión; subir documentos privados, ver estados y buscar semánticamente; también accesible desde «Mis documentos privados» en el perfil)
- Estudio de IA: http://localhost:5173/ia (requiere sesión; explicaciones, quizzes y personajes IA; también accesible desde «Abrir estudio de IA» en el perfil)

El registro asigna el rol `Member`. El rol `Admin` existe con el permiso `admin:users:read` para `GET /api/admin/users`, pero **no hay todavía un flujo para asignarlo desde la UI**. La promoción inicial de un administrador debe hacerse manualmente en base de datos; la gestión de roles queda como pendiente documentado.

Ejemplo SQL (con el usuario ya registrado, en la base local):

```sql
INSERT INTO user_roles (user_id, role_id)
SELECT u.id, r.id
FROM users u, roles r
WHERE u.email = 'tu@correo.com' AND r.name = 'Admin'
ON CONFLICT DO NOTHING;
```

Después hay que cerrar sesión y volver a entrar para que la cookie incluya el permiso nuevo.

Si no hay PostgreSQL, `/api/health` responde `200` y `/api/health/ready` responde `503`; las pantallas de registro/login mostrarán un error de conexión/API.

## Comandos de verificación

```powershell
# Backend: build + pruebas
dotnet test backend/Agora.sln --configuration Release

# Frontend
cd frontend
npm run lint
npm run typecheck
npm test
npm run build
```

## Estructura del repositorio

```text
Agora/
├── backend/
│   ├── Agora.sln
│   ├── Directory.Build.props        # nullable, warnings as errors, determinismo
│   ├── Directory.Packages.props     # versiones centralizadas de NuGet
│   ├── Dockerfile
│   ├── src/Agora.Api/               # host ASP.NET Core (composición, health, pipeline)
│   ├── src/Modules/
│   │   ├── Identity/                # usuarios, sesión, roles y permisos
│   │   ├── Profiles/                # perfil propio básico
│   │   ├── Avatar/                  # catálogo, inventario, equipamiento y apariencia
│   │   ├── Knowledge/               # documentos privados, worker, pgvector y búsqueda
│   │   └── Ai/                      # proveedor IA, explicaciones, quizzes y personajes
│   └── tests/Agora.Api.Tests/       # pruebas de integración xUnit
├── frontend/
│   ├── src/app/                     # providers y router
│   ├── src/components/              # AppLayout y componentes reutilizables
│   ├── src/features/                # ai, auth, avatar, knowledge, profile, system, theme
│   ├── src/lib/                     # cliente HTTP
│   ├── src/pages/                   # Home, Login, Register, Profile, AvatarEditor, Knowledge, AiStudio, ComingSoon, 404, Error
│   ├── Dockerfile                   # build Vite + Nginx
│   └── nginx.conf                   # SPA + proxy /api
├── docs/
│   ├── architecture/                # visión técnica y convenciones
│   ├── product/                     # roadmap
│   ├── decisions/                   # ADRs
│   ├── api/                         # contratos HTTP
│   └── implementation/              # informes por fase
├── compose.yaml                     # db + api + web
├── .env.example
├── AGENTS.md                        # guía obligatoria para agentes/colaboradores
└── MASTER_PROMPT.md                 # prompt maestro (fuente de verdad)
```

## Documentación

- [Prompt maestro](MASTER_PROMPT.md)
- [Guía para agentes y colaboradores](AGENTS.md)
- [Arquitectura](docs/architecture/overview.md)
- [Convenciones](docs/architecture/conventions.md)
- [Roadmap](docs/product/roadmap.md)
- [Decisiones de arquitectura (ADRs)](docs/decisions/README.md)
- [API — Fase 4](docs/api/README.md)
- [Informe de Fase 0](docs/implementation/phase-0.md)
- [Informe de Fase 1](docs/implementation/phase-1.md)
- [Informe de Fase 2](docs/implementation/phase-2.md)
- [Informe de Fase 3](docs/implementation/phase-3.md)
- [Informe de Fase 4](docs/implementation/phase-4.md)
