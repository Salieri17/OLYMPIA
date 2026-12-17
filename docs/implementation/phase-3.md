# Informe — Fase 3: Knowledge Engine

- **Fecha:** 2026-12-16
- **Estado:** Completada en lo verificable dentro de este entorno. **Pendiente de validación del usuario para iniciar la Fase 4.**
- **Alcance:** exclusivamente Fase 3. No se implementaron IA generativa, personajes IA, feed, aprendizaje, economía ni marketplace.

## 1. Objetivo

Construir un sistema de conocimiento personal: subida de documentos privados, extracción de texto, procesamiento asíncrono, fragmentación, embeddings, búsqueda semántica con pgvector, clasificación de fuentes/procedencia, permisos y aislamiento estricto de información privada.

## 2. Entorno: instalación de pgvector

El PostgreSQL 17.12 portable local no incluía la extensión `vector`. Se instaló **pgvector 1.0.0 para PostgreSQL 17 Windows** usando la build precompilada comunitaria `andreiramani/pgvector_pgsql_windows` (no oficial; indicado como limitación):

- `vector.dll` → `%USERPROFILE%\.local\agora\postgresql-17.12\pgsql\lib`
- `vector.control` y `vector--*.sql` → `%USERPROFILE%\.local\agora\postgresql-17.12\pgsql\share\extension`
- Cabeceras opcionales en `pgsql\include\server\extension\vector`
- Extensión creada en la base `agora`: `CREATE EXTENSION IF NOT EXISTS vector`
- Verificado con `SELECT extname, extversion FROM pg_extension WHERE extname='vector'` → `1.0.0` y consulta de distancia coseno real (`'[1,2,3]'::vector <=> '[1,2,4]'::vector` → `0.008539...`).

Docker sigue sin estar disponible; pgvector no se probó en contenedor.

## 3. Alcance implementado

### 3.1 Backend — módulo `Knowledge`

- Nuevo proyecto `backend/src/Modules/Knowledge/Agora.Modules.Knowledge/` con `Domain`, `Application`, `Infrastructure` y `Api`.
- Paquetes nuevos: `Pgvector` 0.3.2, `Pgvector.EntityFrameworkCore` 0.3.0, `PdfPig` 0.1.16 (extracción PDF).
- **Domain**
  - `KnowledgeDocument` con propietario, metadatos de fuente/procedencia y trazabilidad: `SourceType` (`user-upload`), `Privacy` (`private`), `License` (por defecto `private-use`), `Permissions` (`owner-only`), `Provenance` (`upload`), `ModerationStatus` (`not-required`), autor y fechas.
  - Estados `pending`, `processing`, `ready`, `failed`; contadores de extracción/chunks; modelo de embeddings; `FailureReason`.
  - `DocumentChunk` con `OwnerId` desnormalizado, índice, contenido y `Vector` de 384 dimensiones.
- **Application**
  - `KnowledgeService`: validación de subida (extensión TXT/MD/PDF, tamaño máximo configurable con `Knowledge:MaxFileSizeBytes`, por defecto 100 MB, archivo no vacío, título ≤160, licencia ≤100), almacenamiento del archivo, creación del registro, listado/detalle/borrado filtrados por propietario y búsqueda semántica validada. Kestrel y `FormOptions` se ajustan en el host al mismo límite (+1 MB de margen).
  - `DocumentProcessor`: extrae texto, normaliza, fragmenta con `TextChunker` (900 caracteres, solapamiento 120), genera embeddings, reemplaza chunks y marca `ready` o `failed` con mensaje seguro.
  - Puertos `IDocumentStorage`, `ITextExtractor`, `IEmbeddingProvider`, `IKnowledgeRepository`; límites en `KnowledgeLimits`.
- **Infrastructure**
  - `KnowledgeDbContext` con `UseVector()`, extensión `vector`, tablas `knowledge_documents` y `knowledge_chunks` en `snake_case`, `embedding vector(384)` e índice HNSW `vector_cosine_ops`; migración `InitialKnowledge`.
  - `KnowledgeRepository`: consultas siempre filtradas por `OwnerId`; búsqueda con `CosineDistance` real en Npgsql y cálculo coseno en memoria como fallback para pruebas InMemory.
  - `LocalDocumentStorage`: archivos fuera de PostgreSQL en `%LOCALAPPDATA%\Agora\knowledge` (configurable), clave generada `ownerId/documentId.bin`, validación de propietario y ruta para impedir traversal; borrado de archivo y carpeta vacía.
  - `DocumentTextExtractor`: TXT/MD/Markdown en UTF-8 y PDF con PdfPig.
  - `LocalHashingEmbeddingProvider` (`local-hash-384-v1`): embeddings deterministas por hashing de términos normalizados (sin acentos). **No es un modelo semántico real**, es un proveedor local de desarrollo detrás de `IEmbeddingProvider`; se sustituirá por un proveedor real en Fase 4.
  - `KnowledgeProcessingWorker`: `BackgroundService` que sondea documentos `pending` y los procesa; activado con `Knowledge:ProcessingEnabled=true` (en `Development`, intervalo 1500 ms) y desactivado en tests.
  - `KnowledgeDatabaseInitializer`: `CREATE EXTENSION IF NOT EXISTS vector`, migración o `EnsureCreated` en InMemory.
- **Api**
  - `POST /api/knowledge/documents` (multipart; `knowledge:update`)
  - `GET /api/knowledge/documents` y `GET /api/knowledge/documents/{id}` (`knowledge:read`)
  - `DELETE /api/knowledge/documents/{id}` (`knowledge:update`)
  - `POST /api/knowledge/search` (`knowledge:read`)
  - Acceso a documento ajeno o inexistente → `404`; todas las consultas usan el propietario de la sesión.
- **Identity**: permisos `knowledge:read` y `knowledge:update` añadidos a `Member` y `Admin` y sincronizados en el inicializador; políticas registradas.
- **Host**: registra `AddKnowledgeModule`/`MapKnowledgeEndpoints`, inicializador y configuración `Knowledge:ProcessingEnabled`/`ProcessingPollIntervalMs` en `Development`. Proyecto añadido a la solución y `Dockerfile` actualizado con el csproj del módulo.

### 3.2 Frontend — conocimiento personal

- `features/knowledge/knowledge-api.ts`: contratos y validación runtime de documentos, subida multipart, borrado y búsqueda.
- `lib/api-client.ts`: añadido `postForm` para multipart y `deleteJson`, manteniendo parseo de ProblemDetails y errores.
- `pages/KnowledgePage.tsx` (ruta protegida `/conocimiento`):
  - Subida de archivo con título opcional, validación de errores del backend, estado de éxito y límites visibles.
  - Biblioteca privada con contador, estados (`Pendiente`, `Procesando`, `Listo`, `Error`), tamaño, fecha, fragmentos/caracteres/modelo, polling automático mientras hay documentos en proceso, reintento y estado vacío cuidado.
  - Eliminación con confirmación y refresco de la lista.
  - Búsqueda semántica con consulta, estados de carga/error/vacío y resultados con título, archivo, fragmento, similitud y extracto.
- Acceso desde `ProfilePage` («Mis documentos privados») y desde la portada; copia de Fase 3 actualizada; `index.html` actualizado.
- Pruebas nuevas: `KnowledgePage.test.tsx` (listado + búsqueda; subida multipart + refresco).

### 3.3 Documentación

- ADR 0008 — Knowledge Engine privado con pgvector y procesamiento asíncrono.
- `docs/implementation/phase-3.md` (este informe).
- Actualizados `README.md` (pgvector local, rutas, estructura), `AGENTS.md`, roadmap, arquitectura, API (corregida además la codificación de `docs/api/README.md` que se había dañado en una edición previa), índice de ADRs.

## 4. Archivos nuevos y modificados

**Backend nuevos**

```text
backend/src/Modules/Knowledge/Agora.Modules.Knowledge/
  Agora.Modules.Knowledge.csproj
  Domain/KnowledgeEnums.cs, KnowledgeDocument.cs, DocumentChunk.cs
  Application/KnowledgeService.cs, DocumentProcessor.cs, TextChunker.cs, KnowledgeLimits.cs
  Application/Abstractions/IKnowledgeRepository.cs, IEmbeddingProvider.cs,
    IDocumentStorage.cs, ITextExtractor.cs
  Application/Contracts/KnowledgeContracts.cs
  Infrastructure/Persistence/KnowledgeDbContext.cs, KnowledgeDbContextFactory.cs,
    KnowledgeRepository.cs, KnowledgeDatabaseInitializer.cs, Migrations/*
  Infrastructure/Processing/LocalHashingEmbeddingProvider.cs, DocumentTextExtractor.cs,
    KnowledgeProcessingWorker.cs
  Infrastructure/Storage/LocalDocumentStorage.cs
  Api/KnowledgeEndpoints.cs
backend/tests/Agora.Api.Tests/KnowledgeEndpointsTests.cs
frontend/src/features/knowledge/knowledge-api.ts
frontend/src/pages/KnowledgePage.tsx, KnowledgePage.test.tsx
docs/decisions/0008-knowledge-engine-privado.md
docs/implementation/phase-3.md
```

**Backend modificados**

```text
backend/Agora.sln
backend/Directory.Packages.props
backend/Dockerfile
backend/src/Agora.Api/Agora.Api.csproj
backend/src/Agora.Api/Program.cs
backend/src/Agora.Api/appsettings.Development.json
backend/src/Modules/Identity/Agora.Modules.Identity/Domain/Permissions.cs
backend/src/Modules/Identity/Agora.Modules.Identity/Api/IdentityEndpoints.cs
backend/tests/Agora.Api.Tests/AuthApiFactory.cs
```

**Frontend modificados**

```text
frontend/index.html
frontend/src/app/router.tsx
frontend/src/components/AppLayout.tsx
frontend/src/lib/api-client.ts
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

- NuGet nuevos: `Pgvector` 0.3.2, `Pgvector.EntityFrameworkCore` 0.3.0, `PdfPig` 0.1.16.
- npm: sin dependencias nuevas.
- Fuera del repositorio: pgvector 1.0.0 en el PostgreSQL 17.12 portable local; almacenamiento de documentos en `%LOCALAPPDATA%\Agora\knowledge` (no versionado).

## 6. Pruebas realizadas y resultados reales

| Comprobación | Comando | Resultado |
| --- | --- | --- |
| Formato backend | `dotnet format backend/Agora.sln --verify-no-changes --no-restore` | Exit code 0 |
| Build + pruebas backend | `dotnet test backend/Agora.sln --configuration Release` | **19/19 pruebas pasan**, 0 fallos, sin warnings; ~2 s |
| Lint frontend | `npm run lint` | Exit code 0 |
| Tipos frontend | `npm run typecheck` | Exit code 0 |
| Pruebas frontend | `npm test` | **7 archivos, 13/13 pruebas pasan** |
| Build frontend | `npm run build` | Éxito; 95 módulos; JS 430.25 kB (127.58 kB gzip), CSS 53.83 kB (12.94 kB gzip) |
| Migración real | API + PostgreSQL local + pgvector | Tablas `knowledge_documents`, `knowledge_chunks`, índice HNSW e `embedding vector(384)` creados; extensión `vector` 1.0.0 |
| Flujo real completo | proxy Vite + API + worker | Registro → subida TXT `201 pending` → worker → `ready` (`1 chunk`, `130 chars`, `local-hash-384-v1`) → búsqueda con resultado y `score 0.3111` → borrado `204` |

### 6.1 Pruebas backend añadidas (`KnowledgeEndpointsTests`, 5)

1. Endpoints de conocimiento requieren autenticación.
2. Subida, procesamiento, detalle/listado y búsqueda semántica devuelven documento privado y chunk relevante con metadatos completos.
3. Aislamiento entre propietarios: otro usuario no lista, no ve (`404`), no borra (`404`) y no encuentra en búsqueda; el propietario sí; al borrar desaparecen documento, chunks y archivo del disco.
4. Validaciones: extensión no soportada, falta de archivo, título largo, consulta vacía y límite inválido.
5. Documento con solo espacios: el procesamiento lo marca `failed` con motivo y no aparece en búsqueda.

### 6.2 Pruebas frontend añadidas (2)

- `KnowledgePage`: lista documento privado con estado/métricas y ejecuta búsqueda semántica mostrando el resultado y la similitud.
- `KnowledgePage`: sube un archivo por `multipart/form-data` con título, muestra confirmación y refresca la biblioteca.

## 7. Problemas pendientes y riesgos conocidos

1. **Embeddings no semánticos reales.** `LocalHashingEmbeddingProvider` es determinista y léxico (similitud por términos); no comprende sinónimos ni contexto. En Fase 4 debe implementarse un proveedor real tras `IEmbeddingProvider` y decidir modelo/proveedor/credenciales. La búsqueda actual funciona de extremo a extremo y con pgvector, pero la calidad semántica es limitada.
2. **Almacenamiento local, no S3.** `LocalDocumentStorage` escribe en disco local; falta adaptador S3-compatible con control de acceso/URLs firmadas para producción y despliegue multinodo.
3. **pgvector Windows no oficial.** La build instalada es comunitaria (v1.0.0 para PostgreSQL 17); Docker/Compose con la imagen oficial `pgvector/pgvector:pg17` sigue sin validarse. `CREATE EXTENSION` automático requiere que la extensión esté instalada en el servidor.
4. **Worker de instancia única.** Polling simple de PostgreSQL; con varias instancias habría que reclamar trabajos atómicamente o usar cola/outbox. No hay reintentos automáticos para documentos fallidos.
5. **PDF sin OCR.** PDFs escaneados sin capa de texto fallarán con documento sin texto extraíble; la extracción PDF no está cubierta por una prueba automatizada con fixture real en esta fase.
6. **Seguridad de documentos.** Sin antivirus/sandbox, cuotas por usuario, deduplicación, versionado ni cifrado en reposo específico; el límite es 10 MB por archivo y la validación se basa en extensión/tamaño, no en inspección profunda del contenido.
7. **Búsqueda sin umbral.** Devuelve siempre los `limit` fragmentos más cercanos aunque la similitud sea baja; conviene añadir umbral configurable.
8. **Docker, .NET 10 LTS, CI y seguridad de cuentas** siguen pendientes de decisiones/entorno como en fases anteriores.
9. **Revisión visual limitada:** verificados build, pruebas, DOM y flujo HTTP real; no se hizo revisión visual completa con capturas de todos los viewports de `/conocimiento`.

## 8. Decisiones que requieren autorización

1. **Validación de la Fase 3 e inicio de la Fase 4 — AI Engine** (abstracción de proveedores, generación de contenido, quizzes, explicaciones, validación, personajes IA, memoria, relaciones, identidad visual). **No se avanzó a Fase 4.**
2. **Proveedor/modelo de embeddings real** para sustituir el hashing local (proveedor, modelo, presupuesto, claves y política de datos).
3. **Almacenamiento S3-compatible** para producción (proveedor/endpoint/bucket/credenciales) o validación de MinIO/Docker.
4. **Validación de Docker Compose** con `pgvector/pgvector:pg17`.
5. **Estrategia .NET 10 LTS** y gestión de roles/administrador.

## 9. Conclusión

La Fase 3 queda implementada y verificada: módulo `Knowledge` con persistencia PostgreSQL real y pgvector 1.0.0, migración aplicada, subida privada TXT/MD/PDF, almacenamiento local aislado por propietario, worker asíncrono, extracción, fragmentación, embeddings vía puerto desacoplado (proveedor local determinista documentado como limitación), búsqueda semántica con índice HNSW, permisos y aislamiento comprobado, página `/conocimiento` y pruebas 19 backend + 13 frontend en verde. El flujo real registro → subida → worker → búsqueda → borrado funcionó contra PostgreSQL/pgvector local. **No se avanzó a la Fase 4.**
