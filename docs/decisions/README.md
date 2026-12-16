# Decisiones de arquitectura (ADRs)

Registro de decisiones arquitectónicas importantes. Una decisión aceptada no se cambia en silencio: se propone un nuevo ADR que la sustituya y se actualiza el estado del anterior.

## Índice

| ADR | Título | Estado |
| --- | --- | --- |
| [0001](0001-monolito-modular.md) | Monolito modular con módulos por capas | Aceptado |
| [0002](0002-comunicacion-frontend-backend.md) | Comunicación frontend-backend por HTTP/JSON en mismo origen | Aceptado |
| [0003](0003-postgresql-pgvector-y-almacenamiento.md) | PostgreSQL + pgvector, EF Core y S3 para archivos | Aceptado |
| [0004](0004-proveedores-ia-desacoplados.md) | Capa de IA desacoplada de proveedores y modelos | Aceptado (implementación en Fase 4) |

## Plantilla

```markdown
# NNNN — Título

- **Estado:** Propuesto | Aceptado | Sustituido por ADR-NNNN
- **Fecha:** YYYY-MM-DD
- **Fase:** Fase en la que se aplica

## Contexto

¿Qué problema o fuerza motiva la decisión?

## Decisión

¿Qué se decide, de forma concreta y verificable?

## Alternativas consideradas

¿Qué otras opciones existían y por qué se descartaron?

## Consecuencias

Positivas, negativas, costos y trabajo futuro que implica.

## Referencias

Enlaces a documentos, código o estándares relacionados.
```
