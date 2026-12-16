# Informe — Fase 0: Arquitectura y preparación

- **Fecha:** 2026-12-15
- **Estado:** Completada en lo verificable dentro de este entorno. **Pendiente de validación del usuario para iniciar la Fase 1.**
- **Alcance:** exclusivamente Fase 0. No se implementó autenticación, perfiles, avatares, documentos, funcionalidades de IA, feed ni tablas de negocio.

## 1. Objetivo

Dejar una base limpia, documentada y ejecutable para una plataforma social de aprendizaje con IA: repositorio gobernado por el prompt maestro, solución backend/frontend, PostgreSQL/Docker preparados, convenciones, pruebas y informe de cierre.

## 2. Diagnóstico del entorno

- El directorio de trabajo inicial (`C:\Users\scorral`) no era un repositorio Git y no contenía código de este producto.
- Existían otros repositorios no relacionados bajo `C:\Users\scorral\source\repos` y `C:\Users\scorral\source\RepoWeb`; ninguno fue modificado.
- Se creó el repositorio nuevo en `C:\Users\scorral\source\repos\Agora` (nombre provisional), rama `main`.
- El primer commit (`19a379d`) contiene únicamente `MASTER_PROMPT.md`, antes de comenzar la Fase 0.
- Herramientas disponibles: Git 2.53.0, Node.js v24.11.1, npm 11.15.0, .NET SDK 9.0.100 (runtimes 8 y 9), Chrome/Edge para verificación visual headless.
- Herramientas **no disponibles**: Docker, Docker Compose, PostgreSQL/`psql`, `winget`.

## 3. Alcance implementado

### 3.1 Repositorio y gobernanza

- `MASTER_PROMPT.md` guardado íntegro en la raíz y versionado.
- `AGENTS.md` con orden de lectura obligatorio y reglas permanentes.
- Documentación inicial en `README.md`, `docs/architecture/`, `docs/product/`, `docs/decisions/`, `docs/api/` y `docs/implementation/`.
- `.gitignore`, `.gitattributes`, `.editorconfig` y `.env.example`.

### 3.2 Backend (`backend/`)

- Solución `Agora.sln` con `Agora.Api` (ASP.NET Core 9, minimal APIs) y `Agora.Api.Tests` (xUnit).
- `Program.cs` como composición raíz: ProblemDetails, OpenAPI (solo `Development`), EF Core con Npgsql, health checks.
- `AgoraDbContext` registrado y vacío (sin entidades ni migraciones, de forma deliberada).
- `GET /api/health` (liveness, check `self`) y `GET /api/health/ready` (readiness, check `postgres` con `CanConnectAsync`).
- Respuesta JSON estable (`status`, `checks`, `timestamp`), `Cache-Control: no-store`, sin exponer excepciones ni cadenas de conexión.
- Falla rápido si falta `ConnectionStrings:Default`. En `Development` hay una cadena local no productiva que coincide con `.env.example`.
- `Directory.Build.props` (nullable, warnings as errors, build determinista) y `Directory.Packages.props` (versiones NuGet centralizadas).
- Dockerfile multi-stage con publish Release y usuario no root (`$APP_UID`).

### 3.3 Frontend (`frontend/`)

- React 19 + TypeScript 6 + Vite 8 + Tailwind CSS 4 + React Router 7 + TanStack Query 5.
- Pantalla inicial con identidad visual propia (universo híbrido, personaje IA ilustrativo marcado como concepto y con etiqueta `IA`) y copy honesto sobre el estado de Fase 0.
- Tarjeta «Estado del sistema» que consulta `/api/health/ready`, distingue API caída / PostgreSQL no disponible / sistema sano, muestra skeleton de estado, permite reintentar y anuncia cambios con `aria-live`.
- Ruta 404 y manejo de errores de red/contrato.
- Tokens de diseño en `src/index.css`; fuentes Manrope y Fraunces empaquetadas localmente con Fontsource.
- Animaciones discretas con respeto a `prefers-reduced-motion`.
- Proxy `/api` en Vite (desarrollo) y en Nginx (Docker); build de producción con fallback SPA.
- Pruebas de `SystemStatus` con Vitest, Testing Library y happy-dom.

### 3.4 Datos e infraestructura

- `compose.yaml` con servicios `db`, `api` y `web`, red interna `agora`, volumen `postgres_data` y healthcheck de PostgreSQL.
- PostgreSQL usa la imagen `pgvector/pgvector:pg17`; pgvector queda disponible para Fase 3, sin activar la extensión ni crear columnas vectoriales.
- API dependiente de `db` saludable; web dependiente de API; Nginx expone 8080 internamente y publica `${WEB_PORT:-5173}`.
- `.env.example` documenta variables de Compose; `.env` está ignorado por Git.
- Dockerfiles con `.dockerignore`; Nginx con cabeceras `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` y `server_tokens off`.

## 4. Archivos creados

Total: 60 archivos nuevos versionables (sin contar `MASTER_PROMPT.md`, ya commiteado, ni artefactos ignorados como `bin/`, `obj/`, `node_modules/` o `dist/`).

```text
.editorconfig
.env.example
.gitattributes
.gitignore
AGENTS.md
README.md
compose.yaml
backend/
  .dockerignore
  Agora.sln
  Directory.Build.props
  Directory.Packages.props
  Dockerfile
  src/Agora.Api/
    Agora.Api.csproj
    Agora.Api.http
    appsettings.Development.json
    appsettings.json
    Program.cs
    Contracts/HealthResponse.cs
    Endpoints/HealthEndpoints.cs
    Infrastructure/Health/HealthResponseWriter.cs
    Infrastructure/Health/PostgresHealthCheck.cs
    Infrastructure/Persistence/AgoraDbContext.cs
    Properties/launchSettings.json
  tests/Agora.Api.Tests/
    Agora.Api.Tests.csproj
    HealthEndpointsTests.cs
frontend/
  .dockerignore
  .env.example
  Dockerfile
  eslint.config.js
  index.html
  nginx.conf
  package.json
  package-lock.json
  public/favicon.svg
  tsconfig.json
  vite.config.ts
  src/
    index.css
    main.tsx
    app/App.tsx
    app/router.tsx
    components/BrandMark.tsx
    components/HeroShowcase.tsx
    features/system/SystemStatus.tsx
    features/system/SystemStatus.test.tsx
    features/system/health-api.ts
    features/system/use-system-health.ts
    lib/api-client.ts
    pages/HomePage.tsx
    pages/NotFoundPage.tsx
    test/setup.ts
docs/
  api/README.md
  architecture/conventions.md
  architecture/overview.md
  decisions/0001-monolito-modular.md
  decisions/0002-comunicacion-frontend-backend.md
  decisions/0003-postgresql-pgvector-y-almacenamiento.md
  decisions/0004-proveedores-ia-desacoplados.md
  decisions/README.md
  implementation/phase-0.md
  product/roadmap.md
```

## 5. Dependencias instaladas

### Backend (NuGet, versiones centralizadas)

| Paquete | Versión | Uso |
| --- | --- | --- |
| `Microsoft.AspNetCore.OpenApi` | 9.0.23 | OpenAPI en `Development` |
| `Microsoft.EntityFrameworkCore` | 9.0.23 | Acceso a datos (referencia directa para alinear la versión con el proveedor) |
| `Microsoft.EntityFrameworkCore.Design` | 9.0.23 | Diseño/migraciones (solo desarrollo) |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 9.0.4 | Proveedor PostgreSQL |
| `Microsoft.AspNetCore.Mvc.Testing` | 9.0.23 | Pruebas de integración |
| `Microsoft.NET.Test.Sdk` | 17.11.1 | Ejecución de pruebas |
| `xunit` | 2.9.2 | Framework de pruebas |
| `xunit.runner.visualstudio` | 2.8.2 | Adaptador de pruebas |

La primera ejecución de pruebas reveló un conflicto de versiones de EF Core (`MSB3277`: 9.0.1 frente a 9.0.23). Se resolvió añadiendo `Microsoft.EntityFrameworkCore` 9.0.23 como referencia directa; la ejecución final compila sin warnings.

### Frontend (npm)

Runtime:

| Paquete | Versión |
| --- | --- |
| `react` / `react-dom` | 19.3.1 |
| `react-router` | 7.18.7 |
| `@tanstack/react-query` | 5.108.7 |
| `@fontsource-variable/manrope` | 5.3.2 |
| `@fontsource-variable/fraunces` | 5.3.2 |

Desarrollo:

| Paquete | Versión | Nota |
| --- | --- | --- |
| `vite` | 8.4.4 | Build y dev server |
| `typescript` | 6.0.3 | Se elige 6.0.3 porque `typescript-eslint` 8.76 declara compatibilidad `<6.1.0`; TypeScript 7 aún no es soportado por el linter |
| `@vitejs/plugin-react` | 6.3.1 | Plugin React para Vite 8 |
| `tailwindcss` / `@tailwindcss/vite` | 4.3.5 | Estilos |
| `vitest` | 5.1.2 | Pruebas |
| `happy-dom` | 21.0.4 | Entorno DOM; `jsdom` 30/31 exige Node `^24.15.0` y el entorno tiene 24.11.1 |
| `@testing-library/react` / `@testing-library/dom` | 16.3.3 / 10.4.2 | Pruebas de UI |
| `@testing-library/jest-dom` | 8.0.0 | Matchers DOM |
| `eslint` / `@eslint/js` | 10.17.0 / 10.0.1 | Lint |
| `typescript-eslint` | 8.76.0 | Reglas TypeScript |
| `eslint-plugin-react-hooks` | 7.1.1 | Reglas de hooks |
| `eslint-plugin-react-refresh` | 0.5.8 | Regla de Fast Refresh |
| `globals` | 17.15.0 | Globales de navegador |
| `@types/node` | 24.19.5 | Tipos para `vite.config.ts` |
| `@types/react` / `@types/react-dom` | 19.3.4 / 19.3.0 | Tipos de React |

`package-lock.json` está versionado. `npm install` añadió 220 paquetes.

## 6. Comandos para ejecutar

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
cd frontend
npm run lint
npm run typecheck
npm test
npm run build
```

## 7. Pruebas realizadas y resultados reales

| Comprobación | Comando | Resultado |
| --- | --- | --- |
| Build + pruebas backend | `dotnet test backend/Agora.sln --configuration Release` | **3/3 pruebas pasan**, 0 fallos, sin warnings; duración ~0.43 s |
| Formato backend | `dotnet format backend/Agora.sln --verify-no-changes --no-restore` | Exit code 0 |
| Lint frontend | `npm run lint` | Exit code 0, sin hallazgos |
| Tipos frontend | `npm run typecheck` | Exit code 0 |
| Pruebas frontend | `npm test` | **1 archivo, 3/3 pruebas pasan** (~2.95 s) |
| Build frontend | `npm run build` | Éxito; 77 módulos; JS 366.66 kB (114.31 kB gzip), CSS 40.88 kB (10.84 kB gzip) |
| Sintaxis YAML de Compose | Parseo con librería `yaml` | Válido; servicios `db`, `api`, `web`, volumen `postgres_data`, red `agora` |

### 7.1 Pruebas backend

`backend/tests/Agora.Api.Tests/HealthEndpointsTests.cs`:

1. `GET /api/health` → `200`, `status: healthy`, `checks.self: healthy`, timestamp UTC.
2. `GET /api/health/ready` con check de PostgreSQL sano (doble controlado) → `200`, `healthy`.
3. `GET /api/health/ready` con check de PostgreSQL no sano (doble controlado) → `503`, `unhealthy`.

### 7.2 Pruebas frontend

`frontend/src/features/system/SystemStatus.test.tsx`:

1. Readiness `healthy` → muestra API «Conectada», PostgreSQL «Lista» y mensaje de sistema listo.
2. Readiness `503` con PostgreSQL no sano → mantiene API «Conectada», muestra PostgreSQL «No disponible» y el mensaje correspondiente.
3. Fallo de red → muestra API «Sin conexión», PostgreSQL «Sin datos»; al pulsar «Volver a comprobar» y recibir `200`, se actualiza a conectada/lista.

### 7.3 Prueba de ejecución real (smoke test)

Se arrancaron la API (DLL Release en `http://127.0.0.1:5080`, entorno `Development`) y Vite (`http://127.0.0.1:5173`) simultáneamente:

| Petición | Resultado observado |
| --- | --- |
| `GET http://127.0.0.1:5080/api/health` | `200` · `{"status":"healthy","checks":{"self":"healthy"},...}` |
| `GET http://127.0.0.1:5080/api/health/ready` (sin PostgreSQL) | `503` · `{"status":"unhealthy","checks":{"postgres":"unhealthy"},...}` en ~4.4 s |
| `GET http://127.0.0.1:5080/openapi/v1.json` | `200` · 202 bytes |
| `GET http://127.0.0.1:5173/api/health` (proxy Vite) | `200` · mismo JSON que la API |
| `GET http://127.0.0.1:5173/api/health/ready` (proxy Vite) | `503` · mismo JSON que la API |
| `GET http://127.0.0.1:5173/` | `200` · HTML de la SPA (819 bytes) |

### 7.4 Verificación visual y responsive

Se usó Chrome headless controlado con `playwright-core` (instalado solo en el directorio temporal, fuera del repositorio) en viewports 1440×1000, 768×1024 y 390×844 (móvil con `isMobile` y `hasTouch`):

- En los tres viewports: `document.documentElement.scrollWidth === window.innerWidth` (sin desbordamiento horizontal).
- La tarjeta de estado mostró correctamente «API .NET: Conectada» y «PostgreSQL: No disponible» con el mensaje esperado.
- La ruta inexistente mostró el título «Esta página aún no existe.».
- Único error de consola: el `503` esperado de `/api/health/ready` por no haber PostgreSQL; no hubo errores JavaScript.
- Se corrigieron tras la primera revisión visual: cabecera en móvil (sin saltos de línea), composición del personaje IA en móvil (sin solapamiento de etiquetas) y rejilla de pilares en tablet (2 + 1 tarjetas en lugar de 3 columnas estrechas).
- Las capturas y la herramienta de verificación visual quedaron en el directorio temporal; no se añadieron dependencias de navegador al proyecto.

## 8. Problemas pendientes y riesgos conocidos

1. **Docker y PostgreSQL no verificados en ejecución.** Docker no está instalado en este entorno. No se pudo ejecutar `docker compose up --build`, ni construir las imágenes, ni arrancar PostgreSQL/pgvector, ni probar Nginx. Los archivos están escritos y revisados; `compose.yaml` solo se validó sintácticamente. **Debe probarse en una máquina con Docker antes de dar por validado el entorno contenerizado.**
2. **Readiness contra PostgreSQL real no probada.** El check real (`CanConnectAsync`) se ejecutó sin base disponible y devolvió `503` como se esperaba; el camino saludable solo se probó con un doble controlado. La integración Npgsql/PostgreSQL real queda pendiente de la prueba con Docker.
3. **Versión de .NET.** El entorno solo tiene SDK 9.0.100 (y runtimes 8/9). .NET 9 es STS y ya está fuera de soporte en la fecha del proyecto (fecha de fin de soporte: 10 de noviembre de 2026). Antes de producción debe migrarse a .NET 10 LTS (SDK local, imágenes `sdk`/`aspnet`, paquetes EF/Npgsql/OpenAPI). No se hizo porque requiere instalar una SDK no presente y no estaba autorizado.
4. **Sin CI ni remoto Git.** No hay pipeline que ejecute las verificaciones automáticamente. Se definirá al conectar un remoto.
5. **Nombre e identidad provisionales.** «Agora» y la dirección visual son propuestas de trabajo; no constituyen una decisión definitiva de marca. El personaje de la ilustración es conceptual y no establece identidad canónica de ningún personaje IA.
6. **Sin migraciones ni herramienta `dotnet-ef`.** Intencional en Fase 0. La primera migración se diseñará en Fase 1 tras revisar el modelo.
7. **Contrato frontend tipado manualmente.** Mitigado con validación en tiempo de ejecución; se reevaluará generarlo desde OpenAPI cuando el contrato crezca.
8. **Endurecimiento de producción pendiente.** TLS, CSP, rate limiting, autenticación/autorización, gestión de secretos de producción y auditoría corresponden a fases posteriores.
9. **Tiempo de fallo de readiness.** Sin PostgreSQL, la comprobación tarda ~4.4 s por la resolución de conexión de Npgsql. Es aceptable para un health check, pero conviene revisar timeouts al desplegar en orquestadores.

## 9. Decisiones que requieren autorización

1. **Nombre y ubicación del proyecto.** Confirmar «Agora» y `C:\Users\scorral\source\repos\Agora` como base definitiva, o indicar otro nombre/ubicación antes de empezar Fase 1.
2. **Estrategia de versión .NET.** Elegir entre:
   - instalar .NET 10 LTS y actualizar la solución antes de Fase 1 (recomendado para evitar construir sobre una versión fuera de soporte), o
   - continuar con .NET 9 durante el desarrollo inicial y planificar la actualización antes de producción.
3. **Validación del stack Docker/PostgreSQL.** Confirmar si el usuario validará `docker compose up --build` en un entorno con Docker o si se debe preparar/instalar Docker en este equipo (no disponible actualmente).
4. **Inicio de Fase 1.** Autorizar expresamente el comienzo de la Fase 1 — Fundamentos una vez resueltos o aceptados los puntos anteriores.

## 10. Conclusión

La Fase 0 queda completada en todo lo que puede construirse y comprobarse en este entorno: repositorio y prompt maestro versionados, arquitectura documentada, backend y frontend compilando sin warnings, seis pruebas automatizadas en verde, integración frontend-API verificada en ejecución real y revisión visual responsive realizada. Las limitaciones (Docker/PostgreSQL no disponibles, versión .NET y nombre provisional) están explícitas y no se ocultaron. **No se avanzó a la Fase 1.**
