# Agora

> Plataforma social de aprendizaje con IA. **Agora es un nombre provisional** mientras se confirma la identidad del producto.

Agora combinará una experiencia de red social moderna con aprendizaje, contenido verificable y personajes controlados por IA. Este repositorio contiene la base técnica de la **Fase 0** y se gobierna por el [prompt maestro](MASTER_PROMPT.md), que es la fuente de verdad del producto y del proceso de trabajo.

- **Estado actual:** Fase 0 implementada. Ver [informe de Fase 0](docs/implementation/phase-0.md).
- **Siguiente fase:** Fase 1 — Fundamentos (pendiente de autorización).
- **Qué no existe todavía:** autenticación, perfiles, avatares, documentos, funcionalidades de IA, feed, tablas de negocio ni migraciones.

## Requisitos

| Herramienta | Versión usada en Fase 0 | Notas |
| --- | --- | --- |
| .NET SDK | 9.0.100 | `dotnet --version` |
| Node.js | 24.11.1 | `node --version`; Vite 8 requiere `^20.19.0` o `>=22.12.0` |
| npm | 11.15.0 | `npm --version` |
| Docker + Compose v2 | No disponible en el entorno de desarrollo de Fase 0 | Necesario para el stack completo o para PostgreSQL local |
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

Sin PostgreSQL, la API arranca igualmente: `/api/health` responde `200` y `/api/health/ready` responde `503` con `postgres: unhealthy`. La UI muestra ese estado real.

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
│   ├── src/Agora.Api/               # host ASP.NET Core (composición y endpoints)
│   └── tests/Agora.Api.Tests/       # pruebas de integración xUnit
├── frontend/
│   ├── src/app/                     # providers y router
│   ├── src/components/              # componentes reutilizables
│   ├── src/features/system/         # estado del sistema (API + UI + tests)
│   ├── src/lib/                     # cliente HTTP
│   ├── src/pages/                   # páginas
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
- [API — Fase 0](docs/api/README.md)
- [Informe de Fase 0](docs/implementation/phase-0.md)
