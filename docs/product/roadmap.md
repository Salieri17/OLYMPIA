# Roadmap de producto

La fuente de verdad de visión, decisiones definitivas y alcance de cada fase es [`MASTER_PROMPT.md`](../../MASTER_PROMPT.md). Este documento solo resume el avance.

| Fase | Objetivo | Estado | Informe |
| --- | --- | --- | --- |
| 0 | Arquitectura, documentación, esqueleto frontend/backend, Docker, PostgreSQL, convenciones y pruebas | Completada y validada por el usuario | [Fase 0](../implementation/phase-0.md) |
| 1 | Fundamentos: autenticación, usuarios, perfiles, roles/permisos, navegación, responsive, tema oscuro/claro, manejo de errores | Completada y validada por el usuario | [Fase 1](../implementation/phase-1.md) |
| 2 | Avatares: modelo de personaje, componentes modulares, inventario, equipamiento, catálogo inicial, persistencia, animaciones | Completada y validada por el usuario | [Fase 2](../implementation/phase-2.md) |
| 3 | Knowledge Engine: subida, extracción, procesamiento asíncrono, fragmentación, embeddings, búsqueda semántica, permisos y aislamiento | Completada y validada por el usuario | [Fase 3](../implementation/phase-3.md) |
| 4 | AI Engine: abstracción de proveedores, generación, quizzes, explicaciones, validación, personajes IA, memoria, relaciones, identidad visual | Completada y validada por el usuario | [Fase 4](../implementation/phase-4.md) |
| 5 | Social Feed: «Para ti», «Siguiendo», publicaciones, comentarios, reacciones, seguidores, interacciones IA, personalización | Completada; pendiente de validación del usuario | [Fase 5](../implementation/phase-5.md) |
| 6 | Learning Engine: evaluaciones, respuestas, dominio conceptual, mapa de conocimiento, recomendaciones, repaso, estadísticas | No iniciada | — |
| 7 | Comunidad y reputación: quizzes de usuarios, colecciones, moderación, reputación, XP, logros, rangos | No iniciada | — |
| 8 | Economía: coins, ledger, recompensas, tienda oficial, inventario, desbloqueos | No iniciada | — |
| 9 | Marketplace y creadores: herramientas, analíticas, artículos de usuarios, comisiones, moderación, eventos | No iniciada | — |

## Criterio de avance

No se inicia una fase sin autorización explícita del usuario. Antes de pasar a la siguiente:

1. El informe de la fase actual refleja lo implementado y lo verificado.
2. Todas las pruebas disponibles pasan o sus limitaciones están documentadas.
3. Los pendientes y riesgos conocidos están explícitos.
4. Las decisiones que requieren autorización están planteadas.

## Fase 0 — resumen de alcance

**Incluido:** repositorio Git con prompt maestro, documentación arquitectónica inicial, solución backend .NET con health checks y EF Core/PostgreSQL configurado, frontend React/Vite/Tailwind con pantalla inicial y estado del sistema, Dockerfiles y `compose.yaml`, `.env.example`, convenciones, pruebas de integración y unitarias, informe de fase.

**Excluido expresamente:** autenticación completa, usuarios, perfiles, avatares, subida de documentos, cualquier funcionalidad de IA, feed, tablas de negocio y migraciones.
