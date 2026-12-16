# 0004 — Capa de IA desacoplada de proveedores y modelos

- **Estado:** Aceptado como dirección; implementación en Fase 4
- **Fecha:** 2026-12-15
- **Fase:** 4 (no se implementa en Fases 0–3)

## Contexto

El producto usará IA para comprender documentos, generar publicaciones y quizzes, explicar conceptos, recomendar contenido, analizar progreso y dar vida a personajes. Los proveedores y modelos cambian con frecuencia, tienen capacidades distintas (texto, embeddings, visión, herramientas, moderación) y costos variables. Acoplar casos de uso a un SDK concreto haría costoso cambiar de proveedor y difícil probar.

## Decisión

1. **Puertos por capacidad en Application**, no por proveedor. Ejemplos: generación de texto estructurado, embeddings, moderación y (si se necesita) visión. Cada puerto declara solo las capacidades que el caso de uso requiere.
2. **Adaptadores de proveedor en Infrastructure.** Cada adaptador traduce el puerto a un SDK/API concreto y declara sus capacidades soportadas. No se asume que todos los modelos ofrecen las mismas funciones.
3. **Configuración y prompts en backend.** Los prompts, plantillas y parámetros de generación viven en el backend y se separan por propósito: personajes, generación de contenido, evaluación, recuperación, recomendaciones y moderación. El frontend nunca contiene prompts ni claves.
4. **Registro de uso.** Cada llamada relevante registra proveedor, modelo, propósito, latencia, tokens/unidades, costo estimado, resultado y error, sin almacenar secretos ni contenido sensible innecesario.
5. **Validación de salidas.** Las respuestas del modelo se validan contra esquemas y reglas de negocio antes de persistirse o publicarse. Una respuesta generada no se considera correcta por el hecho de provenir del modelo.
6. **Procedencia y permisos.** La recuperación de conocimiento aplica filtros de propietario, privacidad y licencia antes de construir el contexto. Los documentos privados no se usan para contenido público.
7. **Personajes IA.** Tendrán identidad canónica propia (no derivada del editor de avatares de usuario), memoria acotada y etiqueta visible de IA. Su comportamiento se limitará por contexto, frecuencia, relevancia y calidad.
8. **Sin implementación prematura.** En Fase 0 no se añaden SDKs de IA, tablas de prompts, claves ni endpoints. La estructura concreta se diseñará en detalle al entrar en Fase 4 (o antes si Fase 3 necesita embeddings).

## Alternativas consideradas

- **Usar un SDK de proveedor directamente en servicios de aplicación:** rápido al inicio, pero acopla el dominio y complica pruebas y cambio de proveedor.
- **Capa universal que exponga todas las capacidades de todos los proveedores:** sobredimensionada; es preferible declarar capacidades y adaptar por caso de uso.
- **Prompts en frontend o en variables de UI:** descartado por seguridad, mantenibilidad y coherencia.

## Consecuencias

- Positivas: cambio de proveedor más sencillo, pruebas con adaptadores falsos, control de costos y trazabilidad, coherencia con privacidad y procedencia.
- Negativas: algo más de código de adaptación y configuración; hay que mantener pruebas de contrato por adaptador.
- Trabajo futuro: diseñar interfaces concretas y adaptador(es) iniciales en Fase 3/4, definir presupuesto de tokens y política de reintentos, y elegir proveedor(es) con autorización del usuario.

## Referencias

- [`MASTER_PROMPT.md`](../../MASTER_PROMPT.md), secciones 4, 6 y 10.6.
- [`docs/architecture/overview.md`](../architecture/overview.md), sección 7.
