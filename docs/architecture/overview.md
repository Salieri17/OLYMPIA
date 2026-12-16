# Arquitectura — Agora

> Estado: Fase 0. Este documento describe la arquitectura vigente y la dirección aprobada para las siguientes fases. Las decisiones se registran en [`docs/decisions/`](../decisions/README.md).

## 1. Resumen

Agora se construye como un **monolito modular**: un único despliegue de API ASP.NET Core, con módulos de negocio separados por responsabilidades y una SPA React que consume la API a través de HTTP/JSON. No hay microservicios, colas ni caché distribuida en la base inicial.

```text
Navegador
   │  HTTP (mismo origen)
   ▼
┌──────────────────────────────┐
│ Web: Nginx (Docker)          │  Fallback SPA + proxy /api/*
│ o Vite dev server (local)    │
└──────────────┬───────────────┘
               │ /api/*
               ▼
┌──────────────────────────────┐
│ Agora.Api (ASP.NET Core 9)   │
│  • Endpoints / ProblemDetails│
│  • Health checks             │
│  • OpenAPI (solo Development)│
│  • Módulos de negocio (futuro)│
└──────────────┬───────────────┘
               │ Npgsql / EF Core
               ▼
┌──────────────────────────────┐
│ PostgreSQL 17 + pgvector     │
└──────────────────────────────┘
```

En Fase 0 solo existen los endpoints de salud, el `DbContext` vacío y la pantalla inicial que consulta la readiness. No hay tablas de negocio ni autenticación.

## 2. Principios arquitectónicos

1. **Monolito modular antes que microservicios.** Cada módulo se incorpora solo cuando la fase lo necesita.
2. **Dependencias dirigidas hacia dentro.** La lógica de negocio no depende de ASP.NET Core, EF Core ni proveedores externos.
3. **El frontend no implementa reglas de negocio.** Valida UX y presenta estado; la autorización y las reglas viven en backend.
4. **Privacidad y procedencia como parte del modelo.** Cada contenido tendrá fuente, autor, propietario, privacidad, licencia, permisos, procedencia y estado de moderación.
5. **Proveedores de IA desacoplados.** La lógica del producto no se acopla a un modelo o proveedor concreto.
6. **Simplicidad sostenible.** Redis, colas, SignalR, almacenamiento S3 y otros componentes se añaden cuando exista una necesidad real demostrada.

## 3. Backend: monolito modular

### 3.1 Estado actual (Fase 0)

```text
backend/
├── Agora.sln
├── Directory.Build.props
├── Directory.Packages.props
├── Dockerfile
├── src/Agora.Api/
│   ├── Program.cs                    # composición raíz
│   ├── Endpoints/HealthEndpoints.cs  # API HTTP
│   ├── Contracts/HealthResponse.cs   # contrato público
│   └── Infrastructure/
│       ├── Health/                   # health checks + writer JSON
│       └── Persistence/AgoraDbContext.cs
└── tests/Agora.Api.Tests/
```

- **Host (`Agora.Api`)**: configura servicios, pipeline HTTP, ProblemDetails, OpenAPI y mapeo de endpoints. Es el único proyecto desplegable.
- **Infrastructure**: adaptadores técnicos (EF Core/PostgreSQL, health checks). No contiene reglas de negocio.
- **Pruebas de integración**: usan `WebApplicationFactory<Program>` y sustituyen el health check de PostgreSQL por uno controlado. No requieren una base real.

### 3.2 Estructura objetivo por módulo

Cuando una fase introduzca un módulo de negocio, se creará como proyecto propio dentro de `backend/src/Modules/` con cuatro carpetas de responsabilidad:

```text
backend/src/Modules/<Modulo>/
└── Agora.Modules.<Modulo>/
    ├── Domain/            # entidades, value objects, reglas e invariantes
    ├── Application/       # casos de uso, puertos, DTOs, validaciones
    ├── Infrastructure/    # EF Core, integraciones externas, adaptadores
    └── Api/               # endpoints y extensión Add/Map<Modulo>
```

Reglas de dependencia:

- `Domain` no referencia `Application`, `Infrastructure`, `Api` ni paquetes de infraestructura.
- `Application` referencia `Domain` y define puertos (interfaces) que `Infrastructure` implementa.
- `Infrastructure` referencia `Application`/`Domain`; nunca es referenciada por `Domain` o `Application`.
- `Api` expone endpoints y depende de `Application`; no contiene reglas de negocio.
- El host referencia los módulos y los registra mediante sus extensiones `Add<Modulo>()` / `Map<Modulo>Endpoints()`.
- Un módulo no accede directamente a las tablas de otro: usa contratos de aplicación o eventos de integración.
- No se crean proyectos vacíos para módulos futuros. El primer módulo será `Identity` en Fase 1.

### 3.3 Módulos y fases previstas

| Módulo | Responsabilidad | Fase de entrada |
| --- | --- | --- |
| Identity | Usuarios, autenticación, roles y permisos | 1 |
| Profiles | Perfiles e identidad social | 1 |
| Avatar | Personajes de usuario, componentes, inventario visual | 2 |
| Knowledge | Fuentes, documentos, conceptos, privacidad | 3 |
| AI Content | Generación de publicaciones, quizzes y explicaciones | 4 |
| AI Characters | Personajes IA, memoria y relaciones | 4 |
| Social | Seguidores, publicaciones, comentarios, reacciones | 5 |
| Feed | Distribución, «Para ti» y «Siguiendo» | 5 |
| Learning | Evaluaciones, progreso y dominio conceptual | 6 |
| Reputation | XP, logros y reputación | 7 |
| Moderation | Reportes, revisión y seguridad | 7 (transversal desde su introducción) |
| Economy | Monedas y ledger transaccional | 8 |
| Marketplace | Objetos, creadores, comisiones y analíticas | 9 |

La tabla es una guía de secuencia, no una obligación de crear todos los proyectos en la fase indicada. Cada fase incorpora solo lo que necesita.

## 4. Frontend

```text
frontend/src/
├── app/                  # App, providers y router
├── components/           # componentes reutilizables sin lógica de negocio
├── features/             # código por capacidad (api, hooks, UI, tests)
├── lib/                  # utilidades transversales (cliente HTTP)
├── pages/                # composición de pantallas por ruta
└── test/                 # configuración de pruebas
```

- **React 19 + TypeScript estricto + Vite 8.**
- **React Router 7** en modo data router (`createBrowserRouter`). Rutas actuales: `/` y `*` (404). La navegación principal llega en Fase 1.
- **TanStack Query 5** para estado del servidor. No se añade una librería de estado global de cliente hasta que exista una necesidad real.
- **Tailwind CSS 4** con tokens propios en `src/index.css` (`paper`, `ink`, `violet`, `lime`, `coral`, `sky`, `mint`, tipografías `Manrope` y `Fraunces` empaquetadas localmente con Fontsource).
- **Cliente HTTP centralizado** en `src/lib/api-client.ts`; los componentes no llaman a `fetch` directamente.
- **Manejo de errores**: `features/system/health-api.ts` valida el contrato de salud; la UI distingue API caída, base de datos no disponible y estado saludable.
- **Accesibilidad**: HTML semántico, foco visible, `aria-live` para el estado, animaciones desactivadas con `prefers-reduced-motion`.
- **Tema oscuro/claro**: no implementado en Fase 0; corresponde a Fase 1.

## 5. Comunicación frontend ↔ backend

- **Protocolo:** HTTP/JSON sobre `/api`.
- **Mismo origen:** en desarrollo local, Vite proxya `/api` a `http://localhost:5080`; en Docker, Nginx proxya `/api` a `http://api:8080`. El navegador nunca necesita CORS en la configuración base.
- **Contratos:** la API devuelve JSON en `camelCase`; los endpoints de salud tienen un contrato estable (`status`, `checks`, `timestamp`). Ver [`docs/api/README.md`](../api/README.md).
- **Errores:** `AddProblemDetails()` + `UseExceptionHandler()`; los endpoints de salud no exponen excepciones ni detalles internos.
- **OpenAPI:** disponible solo en `Development` en `/openapi/v1.json` (decisión deliberada para no exponer metadatos en producción).
- **Tiempo real:** cuando se necesite (Fase 5+), SignalR se montará bajo `/hubs` y se añadirán los encabezados de upgrade WebSocket al proxy de Nginx. No se instala ahora.
- **Contrato tipado:** por ahora los tipos se mantienen a mano en el frontend y se validan en tiempo de ejecución. Si el contrato crece, se evaluará generación de clientes desde OpenAPI.

## 6. Datos y almacenamiento

- **PostgreSQL 17 + pgvector** como imagen base (`pgvector/pgvector:pg17`) para tener la extensión disponible cuando llegue la búsqueda semántica (Fase 3). La extensión no se activa todavía.
- **EF Core 9 + Npgsql 9**. `AgoraDbContext` está registrado y se usa en la readiness. No hay entidades ni migraciones en Fase 0.
- **Migraciones versionadas** a partir de Fase 1. Antes de crear tablas se documentan entidades, relaciones, índices, restricciones e integridad.
- **Archivos:** los documentos grandes irán a almacenamiento compatible con S3 con controles de acceso; nunca directamente en PostgreSQL. No se añade S3 en Fase 0.
- **Aislamiento:** los documentos privados de un usuario nunca se usan para contenido público ni se exponen a otros usuarios. Esta regla se implementará y probará en Fase 3.
- **Redis / colas:** innecesarios hasta que el procesamiento asíncrono lo justifique (Fase 3+).

## 7. Capa de IA (dirección futura)

No hay integración de IA en Fase 0. La dirección aprobada (ADR-0004) es:

- Interfaces de aplicación por capacidad (generación de texto, embeddings, moderación, etc.), no por proveedor.
- Adaptadores de proveedor en Infrastructure.
- Prompts, plantillas y configuración en backend, nunca dispersos en el frontend.
- Registro de uso, errores, latencia y costos por llamada.
- Validación y trazabilidad de contenido generado; una respuesta del modelo no se considera correcta por defecto.
- Personajes IA con identidad canónica, memoria controlada y etiqueta visible de IA.

## 8. Seguridad base (Fase 0)

- La API falla al arrancar si falta `ConnectionStrings:Default`.
- `appsettings.Development.json` contiene solo credenciales locales de desarrollo; no se versionan secretos reales ni `.env`.
- La API escucha por HTTP en local; en un despliegue real el TLS se termina en un proxy inverso.
- El contenedor de la API se ejecuta con el usuario no root `$APP_UID` de la imagen oficial de .NET.
- Nginx añade `X-Content-Type-Options`, `X-Frame-Options` y `Referrer-Policy`, y oculta la versión (`server_tokens off`).
- Los health checks son anónimos y devuelven solo estados agregados, sin cadenas de conexión ni excepciones.
- La base de datos solo es accesible desde la red interna de Compose para la API; el puerto publicado es una comodidad de desarrollo local.
- Autenticación, autorización, rate limiting y auditoría de operaciones sensibles se implementan desde Fase 1.

## 9. Observabilidad

- Logging estructurado integrado de ASP.NET Core; nivel `Information` por defecto y `Microsoft.AspNetCore` en `Warning` fuera de Development.
- El comando SQL de EF Core se registra en `Warning` para evitar ruido y posibles datos sensibles en logs de desarrollo.
- `/api/health` (liveness) y `/api/health/ready` (readiness con PostgreSQL) como base para orquestadores.
- En fases de IA se añadirá trazabilidad de uso, latencia, errores y costos.

## 10. Riesgos y evolución

- **Versión de .NET:** el entorno dispone de SDK 9.0.100 y runtimes 8/9. .NET 9 es una versión STS ya fuera de soporte en la fecha del proyecto; antes de producción debe autorizarse la actualización a .NET 10 LTS (SDK, imágenes Docker y paquetes). Ver informe de Fase 0.
- **Docker no verificado en el entorno de Fase 0:** los archivos están preparados y revisados, pero no se ejecutó `docker compose up` porque Docker no está instalado. Debe validarse en una máquina con Docker antes de considerar cerrado el entorno contenerizado.
- **Sin CI:** no hay pipeline remoto todavía; las verificaciones son locales. Se definirá al conectar el repositorio a un remoto.
