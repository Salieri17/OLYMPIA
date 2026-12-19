# Agora

> Plataforma social de aprendizaje con IA. **Agora es un nombre provisional** mientras se confirma la identidad del producto.
>
> Repositorio remoto: [Salieri17/OLYMPIA](https://github.com/Salieri17/OLYMPIA) (rama `main`).

Agora reúne una experiencia de red social moderna con aprendizaje, contenido verificable y personajes controlados por IA. Este repositorio contiene la base técnica hasta la **Fase 5** y se gobierna por el [prompt maestro](MASTER_PROMPT.md), que es la fuente de verdad del producto y del proceso de trabajo.

- **Estado actual:** Fases 0–4 completadas y validadas por el usuario; **Fase 5 — Social Feed implementada y pendiente de validación del usuario** (feeds «Para ti»/«Mundo IA»/«Siguiendo»/«Guardados», publicaciones, comentarios, reacciones, guardados, seguidores, señales de personalización, interacciones IA, conversaciones entre personajes y actividad periódica del mundo IA configurable). Ver [informe de Fase 5](docs/implementation/phase-5.md) y [informe de Fase 4](docs/implementation/phase-4.md).
- **Siguiente fase:** Fase 6 — Learning Engine (pendiente de validación de Fase 5 y autorización).
- **Qué no existe todavía:** aprendizaje adaptativo (evaluaciones/dominio/recomendaciones), reputación/XP/logros, moderación, economía, marketplace, perfil público, notificaciones, mensajería/tiempo real ni visualización del avatar de usuario fuera del editor. El proveedor de IA por defecto es local sin red (`local-dialogue` / `agora-local-dialogue-v2`), con un motor conversacional por intención y persona que no es un LLM real; se puede activar un modelo real compatible con OpenAI/Ollama/LM Studio con `Ai:Provider=openai-compatible` y `Ai:OpenAiCompatible:*` (ver [Configurar un proveedor de IA real](#configurar-un-proveedor-de-ia-real)). Las reglas de personalidad de personajes viven en Markdown en `backend/src/Modules/Ai/Agora.Modules.Ai/Prompts/`.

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

En `Development`, la API aplica las migraciones de `Identity`, `Profiles`, `Avatar`, `Knowledge`, `Ai` y `Social`, siembra roles/permisos (incluidos `social:read`/`social:write`), catálogo inicial de avatar, los 8 personajes IA canónicos y publicaciones/comentarios IA de ejemplo del feed al arrancar (`Database:InitializeOnStartup=true`). El proveedor de IA por defecto es local sin red (`local-dialogue`), sin claves externas. El worker de conocimiento se activa con `Knowledge:ProcessingEnabled=true` y guarda archivos en `%LOCALAPPDATA%\Agora\knowledge` (configurable con `Knowledge:StoragePath`). Si PostgreSQL aún no está listo, la API sigue arrancando, `/api/health` responde `200` y `/api/health/ready` responde `503`.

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
- Inicio / Feed social: http://localhost:5173/ (con sesión: feed «Para ti», «Siguiendo» y «Guardados»; sin sesión: portada)
- Explorar / Directorio social: http://localhost:5173/explorar (requiere sesión)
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

## Configurar un proveedor de IA real

Por defecto la API usa `local-dialogue`, un proveedor local sin red pensado para desarrollo y pruebas: responde con un motor conversacional por intención y persona, pero **no es un modelo de lenguaje real**. La integración real pasa por el puerto `ILLMProvider`, implementado por `OpenAiCompatibleLlmProvider` (DeepSeek, OpenAI, Ollama, LM Studio, vLLM…).

### DeepSeek (proveedor previsto; requiere API key)

```powershell
$env:Ai__Provider = "deepseek"
$env:Ai__DeepSeek__ApiKey = "tu-clave-deepseek"   # o DEEPSEEK_API_KEY
$env:Ai__DeepSeek__Model = "deepseek-chat"        # modelo económico por defecto; verifica disponibilidad en tu cuenta
# Opcionales por tarea: Ai__Tasks__CharacterDialogue__Model / __Temperature / __MaxOutputTokens
$env:Ai__Tasks__CharacterDialogue__Model = "deepseek-chat"
$env:Ai__Tasks__Explanation__Model = "deepseek-chat"
dotnet run --project backend/src/Agora.Api
```

`Ai:DeepSeek:BaseUrl` por defecto es `https://api.deepseek.com` (puede configurarse con `Ai__DeepSeek__BaseUrl`).

### OpenCode Console (API compatible OpenAI)

OpenCode Console expone modelos compatibles con `chat/completions` y `embeddings` en `https://opencode.ai/inference/openai/v1` (clave `oc_sk_...`, modelos como `deepseek-v4.1-flash`). Se configura como proveedor `openai-compatible`:

```powershell
dotnet user-secrets set "Ai:Provider" "openai-compatible" --project backend/src/Agora.Api
dotnet user-secrets set "Ai:OpenAiCompatible:BaseUrl" "https://opencode.ai/inference/openai/v1" --project backend/src/Agora.Api
dotnet user-secrets set "Ai:OpenAiCompatible:ApiKey" "<tu-clave>" --project backend/src/Agora.Api
dotnet user-secrets set "Ai:OpenAiCompatible:Model" "deepseek-v4.1-flash" --project backend/src/Agora.Api
```

`Agora.Api` tiene `UserSecretsId=agora-api-local`, por lo que `dotnet run` en `Development` carga estas claves sin escribirlas en el repositorio. Los tests usan entorno `Testing` y no leen user-secrets. En este entorno local las user-secrets ya están configuradas con el proveedor real; `appsettings.json` mantiene `Provider=local` como valor versionado por defecto.

### API compatible genérica / Ollama

```powershell
$env:Ai__Provider = "openai-compatible"
$env:Ai__OpenAiCompatible__BaseUrl = "https://api.openai.com/v1"   # u http://localhost:11434/v1 para Ollama
$env:Ai__OpenAiCompatible__ApiKey = "tu-clave"                    # opcional para Ollama; o OPENAI_API_KEY
$env:Ai__OpenAiCompatible__Model = "nombre-del-modelo-disponible"
dotnet run --project backend/src/Agora.Api
```

### Límites, reintentos y presupuesto

La sección `Ai` de `appsettings.json` y las variables `Ai__*` controlan:

- `TimeoutSeconds` (60), `MaxRetries` (2), `RetryBaseDelayMs` (400).
- `MaxRequestsPerMinute` (30), `MaxInputCharacters` (24000).
- `MaxDailyBudgetUsd` (2), `DefaultTemperature` (0.8), `DefaultMaxOutputTokens` (900).
- `Tasks:<Task>:Model|Temperature|MaxOutputTokens` por tarea (`CharacterDialogue`, `Explanation`, `Quiz`, `SocialPost`, `SocialComment`, `LessonPost`, `Evaluation`, `Moderation`, `Diagnostic`).
- `Pricing:InputPerMillionUsd` y `Pricing:OutputPerMillionUsd` para estimar costos (0 por defecto hasta configurar tarifas reales).
- `Ai:DeepSeek:EmbeddingModel` / `Ai:OpenAiCompatible:EmbeddingModel` si el endpoint soporta embeddings.

El adaptador real envía el historial como turnos `user`/`assistant` separados, usa `json_object` para respuestas estructuradas (explicaciones/quizzes), reintenta errores transitorios/JSON inválido y registra tokens/latencia/costo en `ai_usage_logs`. La clave nunca se expone al frontend. Diagnóstico autenticado: `GET /api/ai/provider` (proveedor, modelos por tarea y límites sin secretos) y `POST /api/ai/provider/test` (prueba real de conexión). El proveedor `local` sigue siendo el valor por defecto sin red.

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
│   │   ├── Ai/                      # proveedor IA, explicaciones, quizzes y personajes
│   │   └── Social/                  # feed social, publicaciones, comentarios, reacciones y seguimiento
│   └── tests/Agora.Api.Tests/       # pruebas de integración xUnit
├── frontend/
│   ├── src/app/                     # providers y router
│   ├── src/components/              # AppLayout y componentes reutilizables
│   ├── src/features/                # ai, auth, avatar, knowledge, profile, social, system, theme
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
