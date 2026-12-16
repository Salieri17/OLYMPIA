# 0003 — PostgreSQL + pgvector, EF Core y S3 para archivos

- **Estado:** Aceptado
- **Fecha:** 2026-12-15
- **Fase:** 0 (base); uso efectivo desde Fases 1 y 3

## Contexto

La plataforma necesitará datos relacionales (usuarios, perfiles, social, aprendizaje, economía) y búsqueda semántica sobre fragmentos de conocimiento. También recibirá documentos de usuario que no deben almacenarse como blobs en la base de datos ni filtrarse entre usuarios. En Fase 0 solo se necesita una base local reproducible y una conexión comprobable.

## Decisión

1. **PostgreSQL 17 con pgvector** como imagen Docker (`pgvector/pgvector:pg17`). La extensión `vector` queda disponible para Fase 3, pero no se activa ni se crean columnas vectoriales ahora.
2. **EF Core 9 + Npgsql 9** como acceso a datos. `AgoraDbContext` se registra en la API y se comprueba en readiness con `CanConnectAsync`.
3. **Sin tablas ni migraciones en Fase 0.** Las entidades, relaciones, índices, restricciones y migraciones se diseñan y versionan desde Fase 1. No se crea una migración vacía solo por aparentar infraestructura.
4. **Archivos:** los documentos grandes se almacenarán en almacenamiento compatible con S3 con controles de acceso; PostgreSQL solo guardará metadatos, referencias y, en su caso, embeddings. S3 no se añade en Fase 0.
5. **Aislamiento privado:** cada documento tendrá propietario y ámbito; las consultas y la recuperación semántica deberán filtrar por permisos antes de exponer resultados. Los documentos privados nunca alimentarán contenido público.
6. **Redis y colas** no se introducen hasta que el procesamiento asíncrono de documentos o tareas IA lo requieran de forma demostrable.
7. El contenedor de base de datos publica su puerto solo para comodidad de desarrollo local; en producción no debe exponerse públicamente.

## Alternativas consideradas

- **PostgreSQL sin pgvector + base vectorial separada:** añade un componente y consistencia eventual sin necesidad demostrada.
- **Almacenar archivos en PostgreSQL (bytea):** descartado por tamaño, backups y rendimiento.
- **MongoDB u otra base documental:** el dominio es predominantemente relacional y ya se aprobó PostgreSQL.
- **Migración inicial vacía:** descartada por no aportar valor y arrastrar historial sin modelo.

## Consecuencias

- Positivas: un único motor para datos relacionales y búsqueda semántica futura; migraciones familiares; la readiness detecta caída de base de datos.
- Negativas: la imagen de PostgreSQL con pgvector es algo mayor que la oficial; la búsqueda vectorial exigirá diseñar índices y políticas de filtrado por permisos en Fase 3.
- Trabajo futuro: instalar `dotnet-ef` (herramienta local) en Fase 1, crear la primera migración tras revisar el modelo de Identity/Profiles y definir la estrategia de migraciones en CI/despliegue.

## Referencias

- [`backend/src/Agora.Api/Infrastructure/Persistence/AgoraDbContext.cs`](../../backend/src/Agora.Api/Infrastructure/Persistence/AgoraDbContext.cs)
- [`compose.yaml`](../../compose.yaml)
- [`MASTER_PROMPT.md`](../../MASTER_PROMPT.md), secciones 4 y 6.
