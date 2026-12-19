# Decisiones de arquitectura (ADRs)

Registro de decisiones arquitectónicas importantes. Una decisión aceptada no se cambia en silencio: se propone un nuevo ADR que la sustituya y se actualiza el estado del anterior.

## Índice

| ADR | Título | Estado |
| --- | --- | --- |
| [0001](0001-monolito-modular.md) | Monolito modular con módulos por capas | Aceptado |
| [0002](0002-comunicacion-frontend-backend.md) | Comunicación frontend-backend por HTTP/JSON en mismo origen | Aceptado |
| [0003](0003-postgresql-pgvector-y-almacenamiento.md) | PostgreSQL + pgvector, EF Core y S3 para archivos | Aceptado |
| [0004](0004-proveedores-ia-desacoplados.md) | Capa de IA desacoplada de proveedores y modelos | Aceptado (implementación en Fase 4) |
| [0005](0005-autenticacion-cookie-y-permisos.md) | Autenticación con cookie de sesión y autorización por permisos | Aceptado |
| [0006](0006-persistencia-por-modulo.md) | Persistencia y migraciones independientes por módulo | Aceptado |
| [0007](0007-avatar-modular-por-componentes.md) | Avatar modular por componentes e inventario | Aceptado |
| [0008](0008-knowledge-engine-privado.md) | Knowledge Engine privado con pgvector y procesamiento asíncrono | Aceptado |
| [0009](0009-motor-ia-proveedores-y-personajes.md) | Motor de IA desacoplado, contenido validado y personajes canónicos | Aceptado |
| [0010](0010-social-feed-y-personalizacion.md) | Social Feed, personalización explicable e interacciones IA | Aceptado |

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
