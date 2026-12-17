# Guía para agentes y colaboradores

Este archivo es una instrucción permanente del repositorio. **Antes de construir o modificar cualquier cosa, lee `MASTER_PROMPT.md` completo** y respeta sus decisiones definitivas.

## Orden de lectura obligatorio

1. [`MASTER_PROMPT.md`](MASTER_PROMPT.md) — visión, decisiones definitivas, roadmap y forma de trabajo.
2. [`docs/architecture/overview.md`](docs/architecture/overview.md) — arquitectura vigente.
3. [`docs/architecture/conventions.md`](docs/architecture/conventions.md) — convenciones de código, pruebas y documentación.
4. [`docs/decisions/README.md`](docs/decisions/README.md) — decisiones arquitectónicas aceptadas (ADRs).
5. [`docs/implementation/`](docs/implementation/) — último informe de fase y pendientes.
6. [`docs/product/roadmap.md`](docs/product/roadmap.md) — fase actual y siguiente.

## Reglas permanentes

- **Trabajar por fases.** No avanzar a la fase siguiente sin autorización explícita del usuario.
- **No implementar funcionalidades de fases futuras** dentro de la fase actual.
- **Inspeccionar antes de modificar.** No sobrescribir archivos existentes sin revisar su contenido.
- **Documentar decisiones** relevantes como ADR en `docs/decisions/` y cerrar cada fase con su informe en `docs/implementation/`.
- **No ocultar limitaciones.** No afirmar que algo funciona si no se ha ejecutado o comprobado.
- **Privacidad por diseño.** Los documentos privados nunca se usan para contenido público ni se filtran entre usuarios.
- **Contenido IA:** siempre identificado como IA, con procedencia verificable, prompts y configuración en backend, y registro de uso/errores/latencia/costos cuando se implemente.
- **Seguridad:** autorización y validación en backend; nunca confiar solo en el frontend; no versionar secretos ni `.env`.
- **Simplicidad primero.** No añadir dependencias, servicios o abstracciones sin una necesidad concreta.
- **Decisiones definitivas.** Si algo contradice `MASTER_PROMPT.md`, detenerse y explicar el conflicto antes de continuar.

## Verificación mínima antes de cerrar un cambio

```powershell
dotnet test backend/Agora.sln --configuration Release

cd frontend
npm run lint
npm run typecheck
npm test
npm run build
```

Si un comando no se puede ejecutar en el entorno, indícalo expresamente en el informe de la fase.

## Estado de fases

| Fase | Estado |
| --- | --- |
| 0 — Arquitectura y preparación | Completada y validada por el usuario |
| 1 — Fundamentos | Completada y validada por el usuario |
| 2 — Avatares | Completada y validada por el usuario |
| 3 — Knowledge Engine | Completada y validada por el usuario |
| 4 — AI Engine | Completada y validada por el usuario |
| 5 — Social Feed | Siguiente fase; pendiente de inicio/autorización |
| 6–9 | No iniciadas |
