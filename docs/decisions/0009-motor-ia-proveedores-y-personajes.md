# 0009 — Motor de IA desacoplado, contenido validado y personajes canónicos

- **Estado:** Aceptado
- **Fecha:** 2026-12-16
- **Fase:** 4

## Contexto

La Fase 4 debe incorporar generación educativa (explicaciones y quizzes), validación de salidas, personajes IA con identidad canónica, memoria acotada, relaciones y registro de uso/errores/latencia/costos, sin acoplar el producto a un proveedor concreto ni exponer contenido privado. No hay claves ni proveedor externo autorizado todavía, y los documentos privados solo pueden usarse en el ámbito de su propietario.

## Decisión

1. **Módulo `Ai` en el monolito modular** (agrupa las responsabilidades de AI Content y AI Characters en Fase 4; se podrá separar si crece). Carpetas `Domain`, `Application`, `Infrastructure`, `Api`, `AiDbContext` y migración `InitialAi`.
2. **Puerto `ITextGenerationProvider`** con contrato de petición/respuesta y metadatos de proveedor/modelo/unidades. Implementaciones:
   - `LocalTemplateTextGenerationProvider` (`local-template` / `agora-local-template-v1`): determinista, sin llamadas externas, para desarrollo y pruebas; conversación con detección básica de intención (saludo, crítica, respuestas cortas, edad/identidad) para no repetir plantillas.
   - `OpenAiCompatibleTextGenerationProvider`: adaptador opcional para APIs compatibles con `chat/completions` (OpenAI, Ollama, LM Studio, vLLM…), activado con `Ai:Provider=openai-compatible` y configuración `Ai:OpenAiCompatible:BaseUrl`, `ApiKey`, `Model`, `Temperature`, `MaxTokens`.
3. **Prompts y configuración en backend.** `AiPromptTemplates` construye instrucciones de sistema/usuario por capacidad; para personajes, `FileCharacterPromptCatalog` carga reglas en Markdown desde `Prompts/Shared/rules.md` y `Prompts/Characters/<code>.md` (copiadas al output). El frontend nunca contiene prompts ni claves.
4. **Validación estricta de salidas.**
   - Explicaciones: JSON con título, explicación y 1–6 puntos clave; longitudes controladas.
   - Quizzes: JSON con exactamente el número de preguntas solicitado (1–5), 4 opciones no vacías y distintas, `correctIndex` 0–3 y explicación por pregunta.
   - Diálogo: texto no vacío ≤2000 caracteres.
   - Si el proveedor falla o la salida no valida, se rechaza con `502 ProblemDetails`, se registra el error y no se devuelve contenido inválido.
5. **Registro de uso (`ai_usage_logs`)**: usuario, capacidad, proveedor, modelo, éxito, latencia, unidades de entrada/salida, costo estimado (0 con el proveedor local), error y fecha. Se registra tanto en éxitos como en fallos.
6. **Uso seguro del conocimiento privado.** Explicaciones y quizzes pueden apoyarse en fragmentos de documentos propios: se usa el contrato de aplicación `IKnowledgeContextService` del módulo Knowledge (búsqueda filtrada por propietario y, opcionalmente, por `documentId`). Los documentos ajenos nunca entran en el contexto; las fuentes usadas se devuelven como títulos/IDs del propietario.
7. **Personajes IA canónicos.** 8 personajes sembrados idempotentemente (`astra`, `lumi`, `verso`, `bit`, `nova`, `terra`, `lingua`, `orion`) con identidad fija: nombre, rol, edad, personalidad, estilo, saludo, relaciones canónicas, forma visual (`visualShape`), colores y motivo. **Su cuerpo y complementos usan el mismo motor modular que los avatares de usuario**: cada personaje tiene `bodyCode`, `faceCode`, `outfitCode`, `hatCode`, `accessoryCode`, `backpackCode`, `effectCode`, `bodyColor`, `outfitColor`, `material` y `animation` canónicos, y `CharacterAvatar` delega en `AvatarPreview` con insignia `IA`. No se editan desde el editor de usuario.
8. **Memoria acotada y relaciones por usuario.**
   - `ai_messages`: historial reciente; se usan como contexto los últimos 8 mensajes y la UI muestra los últimos 20.
   - `ai_memories`: se guarda un resumen breve por interacción, máximo 5 recuerdos por usuario/personaje; se usan los 3 más recientes en el prompt.
   - `ai_relationships`: familiaridad 0–100 (+2 por interacción), contador de interacciones, última interacción y nivel derivado (`nuevo`, `conocido`, `cercano`, `de-confianza`).
   - `DELETE /api/ai/characters/{id}/conversation` borra mensajes, memorias y relación del usuario con ese personaje.
   - Todo está aislado por `UserId`; otro usuario no ve conversación, memoria ni relación.
9. **Etiquetado IA obligatorio.** Explicaciones, quizzes, respuestas de personajes y avatares de personajes incluyen atribución visible (`isAiGenerated`, `attribution`, insignia `IA`) y los personajes declaran `isAi: true`.
10. **Permisos backend:** `ai:read` (listar/ver personajes y conversación) y `ai:use` (generar contenido, conversar, borrar) añadidos a `Member` y `Admin`.
11. **Endpoints:** `POST /api/ai/explanations`, `POST /api/ai/quizzes`, `GET /api/ai/characters`, `GET /api/ai/characters/{id}`, `GET/POST/DELETE /api/ai/characters/{id}/conversation|chat`.

## Alternativas consideradas

- **Integrar directamente un SDK de proveedor:** descartado por ADR 0004; el proveedor queda detrás de un puerto.
- **Devolver la salida del modelo sin validar:** descartado; toda salida se valida antes de responder.
- **Guardar memoria ilimitada o global:** descartado por privacidad, costo y control; se acota por usuario/personaje y se puede borrar.
- **Reutilizar el editor de avatares de usuario para personajes IA:** descartado; los personajes tienen identidad canónica permanente e independiente.

## Consecuencias

- Positivas: flujo completo de IA con validación, trazabilidad, etiquetado y privacidad; cambiar de proveedor real solo requiere un adaptador; personajes diferenciados y persistentes.
- Negativas y riesgos conocidos:
  - El proveedor local por plantillas **no es un modelo de lenguaje real**; la calidad educativa y conversacional es básica. En producción debe configurarse un proveedor real con claves, presupuesto y política de datos.
  - No hay todavía generación de publicaciones para el feed ni persistencia de explicaciones/quizzes generados; se devuelven en la respuesta y se registra el uso.
  - El costo estimado es 0 con el proveedor local; el adaptador real deberá calcularlo según tarifas.
  - Sin moderación de contenido de IA ni límites de frecuencia específicos en endpoints `/api/ai` (solo rate limiting en auth); conviene añadirlos antes de exposición pública.
  - La memoria es un resumen truncado del mensaje del usuario, no una síntesis semántica avanzada; el nivel de relación es una heurística.
  - Las identidades visuales son SVG canónicos generados desde especificaciones sembradas; no hay assets 3D ni animaciones específicas por personaje todavía.
  - El registro de uso está en base de datos sin panel de administración.

## Nota de actualización (2026-12-17)

Sin cambiar esta decisión, el adaptador local se sustituyó por `LocalDialogueTextGenerationProvider` (`local-dialogue` / `agora-local-dialogue-v2`) con un motor conversacional por intención y persona con variación (sigue sin ser un LLM real), el adaptador `openai-compatible` envía el historial como turnos `user`/`assistant` separados para mantener conversaciones multi-turno, y la apariencia canónica de los personajes se centraliza en `CharacterVisualDefaults` con reparación por migración (`BackfillCharacterAvatarDefaults`) y respaldo de colores válidos en backend y frontend. Ver [`docs/implementation/phase-4.md`](../implementation/phase-4.md), sección 10.

## Referencias

- [`MASTER_PROMPT.md`](../../MASTER_PROMPT.md), secciones 3.3, 3.5, 4, 7, 9 (Fase 4) y 10.6.
- [`docs/decisions/0004-proveedores-ia-desacoplados.md`](0004-proveedores-ia-desacoplados.md)
- [`backend/src/Modules/Ai/Agora.Modules.Ai/`](../../backend/src/Modules/Ai/Agora.Modules.Ai/)
- [`frontend/src/features/ai/`](../../frontend/src/features/ai/)
