# Convenciones del proyecto

Estas convenciones aplican a todo el repositorio. Si una convención deja de ser útil, se propone el cambio y se documenta antes de aplicarlo.

## 1. Idioma

- **Documentación, UI y mensajes de error de producto:** español.
- **Identificadores de código** (clases, métodos, variables, tipos, rutas de archivo): inglés.
- **Comentarios de código:** solo cuando explican el *por qué*; pueden estar en español.
- **Commits:** Conventional Commits (`feat:`, `fix:`, `docs:`, `chore:`, `test:`, `refactor:`), asunto en inglés, imperativo y corto. Ejemplo: `feat(identity): add local login`.
- **ADRs:** título numerado en español, por ejemplo `0005-estrategia-de-migraciones.md`.

## 2. Flujo de trabajo por fases

1. Inspeccionar el estado del repositorio y el informe de la fase anterior.
2. Presentar el plan técnico de la fase.
3. Implementar solo el alcance de la fase, en commits pequeños y coherentes.
4. Ejecutar todas las verificaciones disponibles.
5. Documentar el resultado real en `docs/implementation/phase-N.md` y actualizar README/roadmap/ADRs afectados.
6. Informar archivos, decisiones, pruebas, pendientes y riesgos.
7. **Esperar autorización** antes de empezar la fase siguiente.

La rama principal es `main`. No se hace `force-push` ni se reescribe historia compartida.

## 3. Backend (C# / ASP.NET Core)

- .NET 9, C# 13, nullable habilitado, `ImplicitUsings` y `TreatWarningsAsErrors` activos.
- Namespaces con ámbito de archivo (`namespace X;`).
- Versiones NuGet centralizadas en `backend/Directory.Packages.props`; no se escriben versiones en los `.csproj`.
- Un módulo de negocio = un proyecto en `backend/src/Modules/` con carpetas `Domain`, `Application`, `Infrastructure` y `Api` (ver arquitectura).
- `Program.cs` solo compone; la lógica vive en módulos/adaptadores.
- Endpoints delgados: validan entrada, delegan en Application y devuelven contratos explícitos. No contienen reglas de negocio ni acceso directo a `DbContext` de otro módulo.
- Métodos asíncronos con sufijo `Async` y `CancellationToken` cuando aplique.
- DTOs/contratos públicos como `record` inmutables; no devolver entidades de EF Core directamente.
- Errores con `ProblemDetails`; no capturar excepciones para ocultarlas sin registrar ni devolver detalles internos al cliente.
- Fechas en UTC (`DateTimeOffset.UtcNow`).
- Inyección de dependencias por constructor; sin localizador de servicios.
- Evitar servicios estáticos y estado global mutable.
- Las migraciones EF Core se generan y revisan antes de commitear; nunca se editan migraciones ya aplicadas en entornos compartidos.

## 4. Base de datos

- PostgreSQL + pgvector. Nombres de tablas y columnas en `snake_case` cuando se definan entidades.
- Claves primarias explícitas; restricciones de integridad e índices definidos junto con la entidad, no después.
- Toda tabla de negocio debe poder explicar su propósito, relaciones, restricciones e índices antes de crearse.
- No guardar documentos grandes ni blobs en PostgreSQL; usar almacenamiento S3 con control de acceso.
- Los datos privados deben llevar propietario/ámbito y comprobarse en cada consulta (no filtrar solo en la UI).
- Las operaciones económicas usarán ledger append-only; los saldos no se modifican "a mano".
- Fechas en `timestamptz`; evitar fechas sin zona horaria.

## 5. Frontend (React / TypeScript)

- TypeScript estricto (`strict`, `noUncheckedIndexedAccess`, `noUnusedLocals`, `noUnusedParameters`). No usar `any` ni `@ts-ignore` sin justificación documentada.
- Componentes funcionales y pequeños; un componente por archivo salvo helpers internos.
- Estructura por feature (`src/features/<feature>/`) para API, hooks, UI y pruebas; `src/components/` solo para piezas reutilizables sin lógica de negocio.
- El acceso a red se centraliza en `src/lib/api-client.ts` y en el módulo `*-api.ts` de cada feature. Los componentes no llaman a `fetch` directamente.
- Estado del servidor con TanStack Query; estado local con `useState`/`useReducer`. No añadir Zustand/Redux sin necesidad demostrada.
- Toda respuesta externa se valida antes de usarla (ver `isHealthResponse`).
- Formularios y validaciones de UX no sustituyen la validación del backend.
- Tailwind CSS con tokens del tema en `src/index.css`; evitar colores mágicos repetidos.
- Accesibilidad obligatoria: HTML semántico, etiquetas, foco visible, contraste suficiente, textos alternativos y `prefers-reduced-motion`.
- Copy de interfaz en español, tono claro y humano. No prometer funcionalidades que aún no existen; marcarlas como conceptuales o de fase futura.
- No usar imágenes ni recursos con derechos de terceros sin licencia compatible.

## 6. API HTTP

- Prefijo `/api`; recursos en plural y `kebab-case` cuando existan.
- JSON en `camelCase`; fechas ISO 8601 UTC.
- Códigos de estado correctos: `200`, `201`, `204`, `400`, `401`, `403`, `404`, `409`, `422`, `429`, `503`.
- Errores con `application/problem+json` (ProblemDetails).
- Endpoints de salud:
  - `GET /api/health` → liveness, siempre `200` si el proceso responde.
  - `GET /api/health/ready` → readiness, `200` si las dependencias críticas están sanas; `503` si no.
- OpenAPI solo en `Development`: `/openapi/v1.json`.
- Todo endpoint nuevo se documenta en `docs/api/README.md` (o en un archivo por recurso cuando el contrato crezca).

## 7. Pruebas

- **Backend:** xUnit. Pruebas de integración HTTP con `WebApplicationFactory<Program>` para endpoints y contratos; pruebas unitarias para reglas de dominio y casos de uso. Sustituir dependencias externas por dobles controlados (como el `StubHealthCheck` actual). Los tests no deben depender de una base de datos real salvo que exista una estrategia explícita (p. ej. Testcontainers en CI con Docker).
- **Frontend:** Vitest + Testing Library + happy-dom. Probar comportamiento visible para el usuario, no detalles de implementación. Mockear `fetch` en el límite de red.
- **Nombres:** `Metodo_Condicion_ResultadoEsperado` en C#; en TypeScript, descripciones en español con `it('muestra ... cuando ...')`.
- **Aislamiento:** cada test crea sus propios datos/dobles y limpia efectos (`cleanup`, `vi.unstubAllGlobals`).
- **Regresión:** todo bug corregido en fases posteriores debe añadir una prueba que lo cubra.
- **Privacidad:** las pruebas de documentos privados deben demostrar que un usuario no autorizado no puede acceder (Fase 3+).

## 8. Configuración y secretos

- Configuración por entorno con `appsettings.json` + `appsettings.{Environment}.json` + variables de entorno (`ConnectionStrings__Default`, `ASPNETCORE_ENVIRONMENT`).
- `.env` (Docker Compose) no se versiona; `.env.example` documenta las variables con valores solo de desarrollo.
- Secretos reales: variables de entorno del entorno de despliegue o un gestor de secretos; nunca en Git, logs, capturas ni prompts.
- La API falla rápido si falta la cadena de conexión; no se inventan valores por defecto en producción.
- `appsettings.Development.json` solo puede contener credenciales locales explícitamente no productivas.

## 9. Documentación

- Cada decisión arquitectónica relevante se registra como ADR en `docs/decisions/` usando la plantilla de [`docs/decisions/README.md`](../decisions/README.md).
- Cada fase tiene un informe en `docs/implementation/phase-N.md` con: objetivo, alcance, implementación, pruebas y resultados reales, pendientes, riesgos y decisiones que requieren autorización.
- El `README.md` describe cómo arrancar y verificar el proyecto; no debe quedar desactualizado.
- Los contratos HTTP vigentes se mantienen en `docs/api/README.md`.

## 10. Revisión antes de cerrar una tarea

- [ ] Compila backend y frontend sin warnings.
- [ ] Pasan todas las pruebas backend y frontend.
- [ ] Pasan lint y typecheck del frontend.
- [ ] No se han añadido secretos, artefactos de build ni dependencias injustificadas.
- [ ] La documentación refleja lo implementado y lo no verificado.
- [ ] No se ha avanzado de fase sin autorización.
