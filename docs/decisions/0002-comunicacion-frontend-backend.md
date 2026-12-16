# 0002 — Comunicación frontend-backend por HTTP/JSON en mismo origen

- **Estado:** Aceptado
- **Fecha:** 2026-12-15
- **Fase:** 0

## Contexto

La SPA React y la API ASP.NET Core se ejecutan como procesos separados en desarrollo y como contenedores separados en Docker. Permitir peticiones cruzadas con CORS amplio desde el inicio aumenta superficie y configuración sin aportar valor al producto. Más adelante se necesitará tiempo real (SignalR), pero todavía no existe un caso de uso que lo justifique.

## Decisión

1. La API expone HTTP/JSON bajo el prefijo `/api`.
2. El navegador siempre llama a rutas relativas del mismo origen (`/api/...`).
   - En desarrollo local, Vite (`server.proxy`) reenvía `/api` a `http://localhost:5080`.
   - En Docker, Nginx reenvía `/api/` a `http://api:8080` manteniendo la ruta completa.
3. No se habilita CORS en la configuración base. Si en el futuro se despliega el frontend y la API en orígenes distintos, se añadirá una política explícita por entorno.
4. Los errores no controlados usan ProblemDetails (`AddProblemDetails` + `UseExceptionHandler`).
5. OpenAPI se expone solo en `Development` en `/openapi/v1.json`.
6. Los endpoints de salud son:
   - `GET /api/health`: liveness, etiqueta `live`.
   - `GET /api/health/ready`: readiness, etiqueta `ready`; incluye PostgreSQL.
   - Ambos devuelven JSON con `status`, `checks` y `timestamp`; nunca detalles de excepciones.
7. El frontend valida el contrato de salud en tiempo de ejecución y centraliza las llamadas en `src/lib/api-client.ts`.
8. SignalR, cuando se introduzca, irá bajo `/hubs` en el mismo origen y requerirá añadir los encabezados de upgrade WebSocket al proxy de Nginx.

## Alternativas consideradas

- **CORS abierto en desarrollo:** innecesario con proxy y más difícil de asegurar.
- **GraphQL o gRPC-Web:** descartado por complejidad y porque el stack aprobado es ASP.NET Core Web API.
- **Cliente generado desde OpenAPI ya en Fase 0:** prematuro para dos endpoints; se reevaluará cuando crezca el contrato.

## Consecuencias

- Positivas: sin CORS, URLs relativas en el frontend, un único punto de entrada en Docker, proxy inverso listo para TLS y cabeceras de seguridad.
- Negativas: el proxy es una pieza más que mantener (Vite y Nginx deben reflejar las mismas rutas); el contrato tipado del frontend se mantiene manualmente por ahora.
- Riesgo: al añadir SignalR o endpoints con streaming habrá que revisar timeouts, buffering y WebSocket en Nginx.

## Referencias

- [`frontend/vite.config.ts`](../../frontend/vite.config.ts)
- [`frontend/nginx.conf`](../../frontend/nginx.conf)
- [`docs/api/README.md`](../api/README.md)
