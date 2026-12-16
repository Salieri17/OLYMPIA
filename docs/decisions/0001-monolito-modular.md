# 0001 — Monolito modular con módulos por capas

- **Estado:** Aceptado
- **Fecha:** 2026-12-15
- **Fase:** 0 (aplicación progresiva desde Fase 1)

## Contexto

El producto cubre identidad, perfiles, avatares, conocimiento, IA, social, aprendizaje, reputación, economía, marketplace y moderación. Construir microservicios desde el inicio introduciría complejidad operativa (red, despliegue, consistencia distribuida, observabilidad) antes de tener producto validado. Un monolito sin fronteras internas, en cambio, acabaría con acoplamiento difícil de deshacer.

## Decisión

1. Un único proyecto desplegable de API: `backend/src/Agora.Api` (ASP.NET Core).
2. Cada módulo de negocio se incorpora **solo cuando una fase lo necesita**, como proyecto en `backend/src/Modules/<Modulo>/Agora.Modules.<Modulo>/` con cuatro carpetas: `Domain`, `Application`, `Infrastructure`, `Api`.
3. Reglas de dependencia: `Domain` no depende de otras capas; `Application` depende de `Domain`; `Infrastructure` implementa puertos de `Application`; `Api` depende de `Application`. El host referencia los módulos y los registra con extensiones `Add<Modulo>()` y `Map<Modulo>Endpoints()`.
4. Los módulos no acceden directamente a las tablas de otro módulo; se comunican mediante contratos de aplicación o eventos de integración.
5. En Fase 0 no se crean módulos vacíos. El host contiene solo infraestructura transversal (health checks, persistencia raíz, ProblemDetails, OpenAPI).
6. No se crean microservicios, Redis ni brokers de mensajes mientras el monolito modular cubra la necesidad.

## Alternativas consideradas

- **Microservicios desde el inicio:** descartado por costo operativo y de coordinación prematuro.
- **Monolito en un único proyecto con carpetas globales:** descartado porque diluye fronteras entre módulos y favorece dependencias cruzadas.
- **Un proyecto por capa (Domain, Application, Infrastructure, API) para todo el producto:** descartado porque mezcla dominios distintos y dificulta aislar módulos.
- **Cuatro proyectos por módulo:** descartado inicialmente por explosión de proyectos; las carpetas dentro de un proyecto por módulo mantienen claridad suficiente y pueden separarse si aparece una necesidad real de aislamiento.

## Consecuencias

- Positivas: despliegue simple, transacciones locales, depuración sencilla, fronteras explícitas y posibilidad de extraer módulos si el crecimiento lo justifica.
- Negativas: la disciplina de dependencias entre módulos depende de revisión y pruebas; un módulo grande podría requerir separar carpetas en proyectos.
- Trabajo futuro: crear `Identity` en Fase 1 y añadir pruebas de arquitectura (por ejemplo, reglas de dependencias) cuando existan varios módulos.

## Referencias

- [`MASTER_PROMPT.md`](../../MASTER_PROMPT.md), secciones 5 y 9.
- [`docs/architecture/overview.md`](../architecture/overview.md).
