# 0008 — Knowledge Engine privado con pgvector y procesamiento asíncrono

- **Estado:** Aceptado
- **Fecha:** 2026-12-16
- **Fase:** 3

## Contexto

La Fase 3 debe construir un sistema de conocimiento personal: subir documentos privados, extraer su texto, procesarlos de forma asíncrona, fragmentarlos, generar embeddings y permitir búsqueda semántica. Los documentos privados son propiedad del usuario, no pueden filtrarse entre usuarios ni alimentar contenido público, y cada contenido debe guardar procedencia, autor, propietario, privacidad, licencia, permisos y estado de moderación. No existe todavía proveedor de IA configurado ni almacenamiento S3 operativo.

## Decisión

1. **Módulo `Knowledge` propio** con `Domain`, `Application`, `Infrastructure` y `Api`, `KnowledgeDbContext` y migración `InitialKnowledge`. Tablas:
   - `knowledge_documents`: propietario, título, nombre original, tipo, tamaño, clave de almacenamiento, estado (`pending/processing/ready/failed`), motivo de fallo, métricas de extracción, modelo de embeddings, `source_type`, `privacy`, `license`, `permissions`, `provenance`, `moderation_status`, autor y fechas.
   - `knowledge_chunks`: documento, propietario desnormalizado para filtrar aislamiento, índice, contenido, longitud y `embedding vector(384)` con índice HNSW `vector_cosine_ops`.
2. **PostgreSQL + pgvector real.** La extensión `vector` se crea en la inicialización (`CREATE EXTENSION IF NOT EXISTS vector`) y el `KnowledgeDbContext` usa `UseVector()`. En el entorno local se instaló pgvector 1.0.0 para PostgreSQL 17 Windows. En pruebas unitarias/integración se usa EF Core InMemory con un converter de vectores solo para ese proveedor.
3. **Almacenamiento fuera de PostgreSQL mediante puerto `IDocumentStorage`.** En desarrollo se usa `LocalDocumentStorage` bajo `%LOCALAPPDATA%\Agora\knowledge` (configurable con `Knowledge:StoragePath`): clave generada por servidor (`ownerId/documentId.bin`), carpetas por propietario y comprobación de ruta para impedir traversal o acceso cruzado. El adaptador S3-compatible queda pendiente de un entorno con S3.
4. **Procesamiento asíncrono con `BackgroundService`.** `KnowledgeProcessingWorker` sondea documentos `pending` y `DocumentProcessor` realiza: abrir archivo del propietario → extraer texto (`DocumentTextExtractor`: TXT, MD, PDF con PdfPig) → normalizar → fragmentar con solapamiento (`TextChunker`, 900/120 caracteres) → generar embeddings → guardar chunks y marcar `ready` o `failed`. Se activa con `Knowledge:ProcessingEnabled` (true en `Development`).
5. **Embeddings mediante puerto `IEmbeddingProvider`.** En esta fase se usa `LocalHashingEmbeddingProvider` (`local-hash-384-v1`): vector determinista de 384 dimensiones por hashing de términos normalizados (sin acentos). Permite validar el flujo y similares léxicos, pero **no es un modelo semántico real**; en Fase 4 se sustituirá por un proveedor real a través del mismo puerto.
6. **Aislamiento y permisos en backend.** Todas las consultas de listado, detalle, búsqueda y borrado filtran por `OwnerId` del usuario autenticado; acceder a un documento ajeno devuelve `404`. Permisos `knowledge:read` y `knowledge:update` en `Member` y `Admin`. Los documentos subidos son siempre `private`, `owner-only`, `not-required`, `sourceType=user-upload`; no existe API pública ni forma de hacerlos públicos en esta fase.
7. **API REST** bajo `/api/knowledge`: subida multipart (`POST /documents`), listado, detalle, borrado (elimina metadatos, chunks y archivo) y búsqueda semántica (`POST /search`).
8. **Frontend** página `/conocimiento` (protegida): subida con título opcional, biblioteca privada con estados y polling mientras hay documentos en proceso, eliminación con confirmación y búsqueda semántica con resultados y puntuación.

## Alternativas consideradas

- **Guardar embeddings como arrays sin pgvector:** descartado; se instaló pgvector real para cumplir el stack y habilitar índice HNSW.
- **Cola externa (Redis/RabbitMQ):** innecesaria para un único worker; se usa polling de PostgreSQL y queda como evolución si crece la carga.
- **Procesar en la petición HTTP:** descartado; la extracción/embeddings pueden tardar y bloquearían la subida.
- **Guardar archivos en PostgreSQL:** descartado por tamaño y backups; se abstrae el almacenamiento.
- **Proveedor de embeddings externo ya en Fase 3:** no hay claves/proveedor autorizado; se usa un proveedor local determinista documentado como limitación.

## Consecuencias

- Positivas: flujo completo de conocimiento personal con persistencia real, búsqueda vectorial con pgvector, aislamiento comprobado, procesamiento desacoplado y diseño extensible para proveedor real/S3.
- Negativas y riesgos conocidos:
  - `LocalHashingEmbeddingProvider` no captura sinónimos ni semántica profunda; los resultados son léxicos. Debe sustituirse en Fase 4.
  - Almacenamiento local en disco, no S3; en producción/multinodo requiere adaptador S3 y control de acceso por credenciales/URLs firmadas.
  - El worker hace polling simple; con múltiples instancias habría que reclamar trabajos de forma atómica (`FOR UPDATE SKIP LOCKED`) o usar cola.
  - PDF escaneado sin capa de texto no tiene OCR y fallará como documento sin texto extraíble.
  - Sin análisis antivirus, límites por usuario/cuota, deduplicación, versionado ni reintentos automáticos de documentos fallidos. El tamaño máximo por archivo es configurable (`Knowledge:MaxFileSizeBytes`, 100 MB por defecto).
  - Sin espacios de conocimiento público/comunitario todavía; los documentos privados no se usan para contenido público por diseño.
  - Búsqueda devuelve siempre los `limit` fragmentos más cercanos aunque la similitud sea baja; falta umbral configurable.

## Referencias

- [`MASTER_PROMPT.md`](../../MASTER_PROMPT.md), secciones 4, 6 y 9 (Fase 3).
- [`backend/src/Modules/Knowledge/Agora.Modules.Knowledge/`](../../backend/src/Modules/Knowledge/Agora.Modules.Knowledge/)
- [`frontend/src/features/knowledge/`](../../frontend/src/features/knowledge/)
- [`docs/architecture/overview.md`](../architecture/overview.md)
