# 0006 — Persistencia y migraciones independientes por módulo

- **Estado:** Aceptado
- **Fecha:** 2026-12-16
- **Fase:** 1

## Contexto

La Fase 1 incorpora los módulos `Identity` (usuarios, roles, permisos) y `Profiles` (perfil social, todavía privado). El ADR 0001 establece un proyecto por módulo con carpetas `Domain`, `Application`, `Infrastructure` y `Api`, y prohíbe que un módulo acceda directamente a las tablas de otro. Un `DbContext` compartido que referenciase entidades de ambos módulos obligaría a acoplar proyectos o a romper la dirección de dependencias.

## Decisión

1. **Cada módulo es dueño de su `DbContext` y de sus migraciones EF Core**, dentro de `Infrastructure/Persistence`:
   - `IdentityDbContext`: tablas `users`, `roles`, `user_roles`, `role_permissions`.
   - `ProfilesDbContext`: tabla `profiles`.
   - Ambos contextos apuntan a la misma base PostgreSQL (`ConnectionStrings:Default`).
2. **`AgoraDbContext` del host permanece vacío** en Fase 1 y se usa solo para el health check de readiness de PostgreSQL; no contiene entidades de negocio.
3. **Comunicación entre módulos mediante contratos de aplicación.** `Identity.Application` define `IProfileGateway` (`EnsureProfileAsync`, `GetDisplayNameAsync`) y `Profiles.Infrastructure` lo implementa. Identity no referencia el proyecto Profiles ni su `DbContext`.
4. **Nombres de tablas y columnas en `snake_case`** y migraciones versionadas por módulo (`InitialIdentity`, `InitialProfiles`). No hay claves foráneas entre tablas de módulos distintos; la integridad `profiles.user_id` ↔ `users.id` se mantiene en aplicación.
5. **Inicialización controlada al arrancar.** La configuración `Database:InitializeOnStartup` (activa en `Development`, desactivada por defecto) aplica las migraciones y siembra roles/permisos. Si la base no está disponible, se registra el error pero la API no se cae: `/api/health` sigue respondiendo y readiness devuelve `503`.
6. **Pruebas de integración con EF Core InMemory** sustituyendo ambos contextos; PostgreSQL real queda pendiente de validación con Docker.

## Alternativas consideradas

- **Un único `DbContext` compartido:** más simple para transacciones y claves foráneas, pero acopla los módulos o obliga a un proyecto compartido que referencia a todos, dificultando mantener fronteras.
- **Una base de datos por módulo:** aislamiento fuerte, pero prematuro para un monolito modular y complica operación/backups.
- **Migraciones manuales sin `dotnet-ef`:** innecesariamente propensas a errores; se generaron con EF Core Design y factories de diseño.

## Consecuencias

- Positivas: fronteras claras, migraciones pequeñas y localizadas, posibilidad de extraer un módulo más adelante, y pruebas sin base real.
- Negativas y riesgos conocidos:
  - El alta de usuario y la creación inicial del perfil ocurren en dos `SaveChanges` consecutivos sobre contextos distintos. Si el segundo fallara, quedaría un usuario sin perfil; se acepta en Fase 1 y se revisará con transacciones compartidas, evento de integración o patrón outbox cuando exista un caso real.
  - PostgreSQL no estaba disponible en este entorno: las migraciones se generaron y compilaron, pero no se han aplicado contra una instancia real.
  - `Database:InitializeOnStartup` está pensado para desarrollo local; producción necesitará una estrategia explícita de migraciones/CI.

## Referencias

- [`backend/src/Modules/Identity/Agora.Modules.Identity/Infrastructure/Persistence/IdentityDbContext.cs`](../../backend/src/Modules/Identity/Agora.Modules.Identity/Infrastructure/Persistence/IdentityDbContext.cs)
- [`backend/src/Modules/Profiles/Agora.Modules.Profiles/Infrastructure/Persistence/ProfilesDbContext.cs`](../../backend/src/Modules/Profiles/Agora.Modules.Profiles/Infrastructure/Persistence/ProfilesDbContext.cs)
- [`docs/architecture/overview.md`](../architecture/overview.md)
