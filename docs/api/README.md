# API — Fase 0

La API es un servicio ASP.NET Core 9. En Fase 0 solo expone salud y, en `Development`, el documento OpenAPI. No hay autenticación ni recursos de negocio.

- **Base local:** `http://localhost:5080`
- **Prefijo de negocio:** `/api`
- **Formato:** JSON `camelCase`, UTF-8
- **Fechas:** ISO 8601 UTC
- **OpenAPI (solo `Development`):** `GET /openapi/v1.json`
- **Errores no controlados:** `application/problem+json` (ProblemDetails)

## Health checks

### `GET /api/health` — liveness

Comprueba que el proceso de la API está vivo. No consulta PostgreSQL. Siempre responde `200 OK` si el proceso puede atender la petición.

```http
GET /api/health HTTP/1.1
Accept: application/json
```

```json
{
  "status": "healthy",
  "checks": {
    "self": "healthy"
  },
  "timestamp": "2026-12-15T17:30:00.0000000+00:00"
}
```

### `GET /api/health/ready` — readiness

Comprueba que la API puede alcanzar sus dependencias críticas. En Fase 0 la única dependencia es PostgreSQL, mediante `AgoraDbContext.Database.CanConnectAsync`.

- `200 OK` si PostgreSQL responde.
- `503 Service Unavailable` si PostgreSQL no está disponible. El cuerpo mantiene el mismo contrato.

```json
{
  "status": "healthy",
  "checks": {
    "postgres": "healthy"
  },
  "timestamp": "2026-12-15T17:30:00.0000000+00:00"
}
```

Cuando PostgreSQL no responde:

```json
{
  "status": "unhealthy",
  "checks": {
    "postgres": "unhealthy"
  },
  "timestamp": "2026-12-15T17:30:00.0000000+00:00"
}
```

### Contrato `HealthResponse`

| Campo | Tipo | Descripción |
| --- | --- | --- |
| `status` | `"healthy" \| "degraded" \| "unhealthy"` | Estado agregado del conjunto de checks evaluado |
| `checks` | `Record<string, "healthy" \| "degraded" \| "unhealthy">` | Estado por check; las claves son estables (`self`, `postgres`) |
| `timestamp` | `string` ISO 8601 UTC | Momento en que se generó la respuesta |

Notas de seguridad:

- Los endpoints no requieren autenticación porque no exponen datos de negocio ni detalles internos.
- Las respuestas no incluyen cadenas de conexión, mensajes de excepción ni trazas.
- Se envían con `Cache-Control: no-store`.
- La UI usa `ready` para distinguir entre API caída, base de datos no disponible y sistema saludable.

## Códigos de estado usados en Fase 0

| Código | Uso |
| --- | --- |
| `200` | Respuesta correcta; liveness siempre que el proceso esté vivo |
| `404` | Ruta inexistente (manejada por el pipeline) |
| `500` | Error no controlado (ProblemDetails, sin detalles internos en producción) |
| `503` | Readiness fallida por dependencia no disponible |

## Pruebas del contrato

Las pruebas de integración están en `backend/tests/Agora.Api.Tests/HealthEndpointsTests.cs`:

- `GET /api/health` devuelve `200` y `status: healthy` con `checks.self: healthy`.
- `GET /api/health/ready` devuelve `200` cuando el check de PostgreSQL simulado está sano.
- `GET /api/health/ready` devuelve `503` cuando el check de PostgreSQL simulado está no sano.

La prueba de readiness usa un doble controlado; la conexión real con PostgreSQL requiere Docker/PostgreSQL y está pendiente de validación en un entorno que los tenga disponibles.
