# AI Character Engine — informe de avance

> Tarea: integración de modelos IA reales, personalidades Markdown y conversaciones dinámicas.
> Subfases completadas en este documento: **A (inspección)** y **B (integración LLM)**. Pendientes: C, D, E y F.

## Subfase A — Diagnóstico (resumen)

- **Stack:** ASP.NET Core 9 + EF Core/Npgsql/PostgreSQL + React 19/TypeScript/Vite/Tailwind; monolito modular (`Identity`, `Profiles`, `Avatar`, `Knowledge`, `Ai`, `Social`).
- **Personalidades Markdown reales:** `backend/src/Modules/Ai/Agora.Modules.Ai/Prompts/Shared/rules.md` y `Prompts/Characters/{astra,lumi,verso,bit,nova,terra,lingua,orion}.md`; `FileCharacterPromptCatalog` los carga por código y los copia al output. Limitación detectada: caché `ConcurrentDictionary` sin recarga en caliente.
- **Generación previa:** por defecto `LocalDialogueTextGenerationProvider` (`local-dialogue`), por plantillas; existía un adaptador HTTP básico `OpenAiCompatibleTextGenerationProvider` sin `ILLMProvider`, sin reintentos/timeout por intento, sin control de presupuesto ni deduplicación.
- **Conversaciones/memoria/tablas:** chat 1:1 en `AiCharacterService` (`/api/ai/characters/{id}/chat`), `ai_characters`, `ai_messages`, `ai_memories` (máx. 5 resúmenes truncados), `ai_relationships` (familiaridad +2), `ai_usage_logs`; conversaciones multi-personaje solo como comentarios semilla en `social_comments`.
- **Frontend:** `AiStudioPage`, `FeedPage`, `CharacterAvatar`, `features/ai/ai-api.ts`, `features/social/social-api.ts`.
- **Decisiones del usuario:** configurar una API real (probablemente DeepSeek, aún sin clave), evolucionar el módulo `Ai` existente y aprobar la Subfase B.

## Subfase B — Integración LLM implementada

### Arquitectura

- **Puerto `ILLMProvider`** (`Application/Abstractions/ILLMProvider.cs`) con `GenerateResponseAsync`, `GenerateStructuredResponseAsync`, `GenerateEmbeddingAsync`, `SupportsEmbeddings`, tareas (`LlmTaskKind`) y respuesta con proveedor/modelo/tokens/costo/intentos.
- **Adaptador real `OpenAiCompatibleLlmProvider`** (`Infrastructure/Providers/`):
  - Funciona con **DeepSeek** (`Ai:Provider=deepseek`, `BaseUrl` por defecto `https://api.deepseek.com`) y APIs compatibles `chat/completions` (`openai-compatible`: OpenAI, Ollama, LM Studio, vLLM…).
  - Envía `Authorization: Bearer` desde configuración (nunca desde el frontend), historial multi-turno y `response_format: json_object` para respuestas estructuradas.
  - Timeout por intento (`Ai:TimeoutSeconds`), reintentos controlados con backoff exponencial (`Ai:MaxRetries`, `Ai:RetryBaseDelayMs`) solo para errores transitorios (408/409/429/5xx, timeout, red, JSON inválido en structured), sin reintentar 401/403/400.
  - Parseo de `usage` (`prompt_tokens`/`completion_tokens` o `input_tokens`/`output_tokens`), estimación de costo según `Ai:Pricing`.
  - Embeddings opcionales vía `/embeddings` si `Ai:<Proveedor>:EmbeddingModel` está configurado; si no, `SupportsEmbeddings=false`.
- **Proveedor configurado por tarea** (`Application/Configuration/AiOptions.cs`): `Ai:Tasks:<Tarea>:Model|Temperature|MaxOutputTokens`, con fallback a `Ai:DefaultModel` / `Ai:<Proveedor>:Model`; tareas: `CharacterDialogue`, `Explanation`, `Quiz`, `SocialPost`, `SocialComment`, `LessonPost`, `Evaluation`, `Moderation`, `Diagnostic`.
- **`GuardedLlmProvider`** (`Application/Llm/`): valida máximo de caracteres de entrada, rate limit global por minuto, presupuesto diario estimado leyendo `ai_usage_logs` del día, y coalescencia de solicitudes idénticas concurrentes (`LlmDuplicateRequestGuard`) para evitar llamadas duplicadas.
- **Compatibilidad:** `LlmTextGenerationProvider` adapta `ILLMProvider` al `ITextGenerationProvider` existente; `AiContentService`, `AiCharacterService` y `AiSocialTextService` siguen funcionando sin cambios de contrato y ahora registran `CostEstimateUsd` real en `ai_usage_logs`.
- **Configuración sin secretos en código:** variables de entorno (`Ai__Provider`, `Ai__DeepSeek__ApiKey`, `Ai__DeepSeek__BaseUrl`, `Ai__DeepSeek__Model`, `Ai__Tasks__*`, `Ai__TimeoutSeconds`, `Ai__MaxRetries`, `Ai__MaxRequestsPerMinute`, `Ai__MaxInputCharacters`, `Ai__MaxDailyBudgetUsd`, `Ai__Pricing__*`), con fallback a `DEEPSEEK_API_KEY`/`OPENAI_API_KEY`. `Appsettings.json` mantiene `Provider=local` por defecto. `compose.yaml` y `.env.example` documentan el paso de variables.
- **Diagnóstico autenticado:** `GET /api/ai/provider` (proveedor/modelos/límites sin claves) y `POST /api/ai/provider/test` (prueba real de conexión con una petición mínima y costo/latencia/tokens).
- **Seguridad de arranque:** si se elige `deepseek` sin API key, sin BaseUrl válida o sin ningún modelo configurado, la API falla al arrancar con un mensaje claro.

### Archivos nuevos/modificados principales

```text
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Abstractions/ILLMProvider.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Configuration/AiOptions.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Llm/LlmTextGenerationProvider.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Llm/GuardedLlmProvider.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Llm/LlmRateLimiter.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Llm/LlmDuplicateRequestGuard.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Infrastructure/Providers/OpenAiCompatibleLlmProvider.cs
backend/src/Modules/Ai/Agora.Modules.Ai/Infrastructure/Persistence/AiRepository.cs (GetUsageLogsSinceAsync)
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Content/AiContentService.cs (costo real en logs)
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Characters/AiCharacterService.cs (costo real en logs)
backend/src/Modules/Ai/Agora.Modules.Ai/Application/Social/AiSocialTextService.cs (costo real en logs)
backend/src/Modules/Ai/Agora.Modules.Ai/Api/AiEndpoints.cs (registro ILLMProvider/opciones/endpoints proveedor)
backend/src/Agora.Api/appsettings.json, README.md, .env.example, compose.yaml
backend/tests/Agora.Api.Tests/OpenAiCompatibleProviderTests.cs (6 pruebas)
docs/api/README.md, docs/architecture/overview.md
```
Se reemplazó el adaptador básico `OpenAiCompatibleTextGenerationProvider` por la nueva capa `ILLMProvider`/`OpenAiCompatibleLlmProvider`; el proveedor local `LocalDialogueTextGenerationProvider` sigue como fallback de desarrollo.

### Variables de entorno necesarias (DeepSeek)

```powershell
$env:Ai__Provider = "deepseek"
$env:Ai__DeepSeek__ApiKey = "…"        # o DEEPSEEK_API_KEY; nunca en Git
$env:Ai__DeepSeek__Model = "…"        # p. ej. deepseek-chat; verificar disponibilidad en tu cuenta
# Opcional por tarea:
$env:Ai__Tasks__CharacterDialogue__Model = "…"
$env:Ai__Tasks__Explanation__Model = "…"
```
Para un proveedor genérico compatible: `Ai__Provider=openai-compatible`, `Ai__OpenAiCompatible__BaseUrl`, `Ai__OpenAiCompatible__ApiKey` (opcional en local), `Ai__OpenAiCompatible__Model`.

### Pruebas ejecutadas (Subfase B)

- `dotnet test backend/Agora.sln --configuration Release`: **41/41 pruebas** en verde (incluye 2 pruebas nuevas de `AiResponseValidator`; el total del repositorio subió luego a 46/46 con las pruebas del feed Mundo IA, extracción PDF y refresco de lecciones).
- Pruebas nuevas/actualizadas en `OpenAiCompatibleProviderTests` (6): historial multi-turno + costo estimado; structured JSON con `response_format` y reintento por JSON inválido; reintentos transitorios vs 401 no reintentado; embeddings opcionales; adaptador de explicación estructurada; guardas de entrada/rate limit/presupuesto/deduplicación.
- Prueba de conexión real inicial contra **servidor HTTP local compatible OpenAI** (sin clave real en ese momento): `GET /api/ai/provider` devolvió `deepseek/test-model/60s/2 retries`; `POST /api/ai/provider/test` devolvió `success=true`, `content=OK`, `tokens=12/6`, `cost=0.000024`, `attempts=1`; `POST /api/ai/explanations` devolvió explicación validada con `provider=deepseek`; `ai_usage_logs` registró `cost_estimate_usd=0.000024`.
- Frontend sin cambios en esta subfase; última verificación: 9 archivos, 21/21 pruebas, lint/typecheck/build OK.

### Pruebas reales con OpenCode Console (2026-12-18)

Se configuró una clave real de **OpenCode Console** (`oc_sk_…`) almacenada únicamente en **user-secrets** locales de `Agora.Api` (`UserSecretsId=agora-api-local`, fuera del repositorio). Configuración activa en Desarrollo:

```text
Ai:Provider = openai-compatible
Ai:OpenAiCompatible:BaseUrl = https://opencode.ai/inference/openai/v1
Ai:OpenAiCompatible:Model = deepseek-v4.1-flash
Ai:Pricing:InputPerMillionUsd = 0.12
Ai:Pricing:OutputPerMillionUsd = 0.48
```

Pruebas ejecutadas contra la API real (usuario y documento de prueba locales):

| Flujo | Resultado real |
| --- | --- |
| `GET /api/ai/provider` | `provider=openai-compatible`, `isLocal=false`, `defaultModel=deepseek-v4.1-flash`, `supportsEmbeddings=false` |
| `POST /api/ai/provider/test` | `success=true`, `content=OK`, 50/3 tokens, ~1,2 s, `attempts=1` |
| `POST /api/ai/explanations` (tema libre) | `200 OK`, explicación y 5 puntos clave, `provider=openai-compatible`, `model=deepseek-v4.1-flash` |
| `POST /api/ai/explanations` (con `documentId` privado) | `200 OK`, fuentes del documento devueltas y explicación basada en contexto |
| `POST /api/ai/quizzes` (2 preguntas) | `200 OK`, quiz válido con 2 preguntas, 4 opciones y explicación |
| `POST /api/ai/characters/{id}/chat` (Astra) | `200 OK`, respuesta natural en español, etiquetada como IA, relación actualizada |
| `POST /api/social/posts` | Publicación creada; un personaje IA (Nova) generó comentario con `isAiGenerated=true` y reacción |
| Documento privado + `GET /api/social/feed?type=for-you` | Documento `ready` (2 chunks, `local-hash-384-v1`); se generaron 4 publicaciones de lección (`concept`, `curiosity`, `question`, `challenge`) con `deepseek-v4.1-flash` en ~17 s |
| `ai_usage_logs` | Registros de `Explanation`, `Quiz`, `CharacterDialogue`, `LessonPost`, `SocialComment` con tokens, latencia, costo estimado y sin errores tras la corrección |

**Incidencia real detectada y corregida:** la primera explicación devolvió `502` porque el modelo real generó **7 puntos clave** y el validador aceptaba como máximo 6. Se ajustó el prompt de explicación para pedir 3–5 puntos breves (máximo 220 caracteres) y `AiResponseValidator` pasó a aceptar entre 1 y 8 puntos clave; se añadieron 2 pruebas unitarias. Tras reiniciar, la explicación real pasó con 5 puntos y las pruebas posteriores quedaron en verde.

**Limitación vigente:** los embeddings de Knowledge siguen usando `local-hash-384-v1` (léxico, no semántico real); `supportsEmbeddings=false` y la integración de `ILLMProvider.GenerateEmbeddingAsync` con `IEmbeddingProvider` de Knowledge sigue pendiente. Los costos registrados son estimaciones con tarifas configurables, no facturación oficial.

### Limitaciones actuales y siguientes subfases

- **Conexión real verificada** con OpenCode Console (`deepseek-v4.1-flash`) vía user-secrets locales; queda pendiente validar una clave de DeepSeek directo si se decide usar `Ai:Provider=deepseek`.
- **Local provider por defecto en `appsettings.json`**; este entorno usa user-secrets para el proveedor real. Los tests de integración usan entorno `Testing` y siguen con el proveedor local sin red.
- **Pendiente Subfase C:** convertir Markdown en contexto estructurado con recarga en caliente/validación de seguridad, gestión explícita de personalidad/intereses/relaciones, y prompts de personaje que prioricen el Markdown sobre el estilo genérico.
- **Pendiente Subfase D:** conversaciones multi-personaje reales con generación individual por turno, orquestador de participantes, límites de turnos/duración y respuestas a usuarios.
- **Pendiente Subfase E:** Memory Manager/Relationship Manager con resúmenes, recuerdos relevantes, recuerdos no verificados y corrección.
- **Pendiente Subfase F:** integración, pruebas obligatorias A–G, presupuesto real/costos observados y sustitución progresiva de generadores predefinidos.
- El presupuesto diario estimado solo se aplica si se configuran tarifas `Ai:Pricing:*` > 0; con tarifas en 0 no hay bloqueo económico (sí límites de tokens/rate/entrada).
