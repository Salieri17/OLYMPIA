# 0007 — Avatar modular por componentes e inventario

- **Estado:** Aceptado
- **Fecha:** 2026-12-16
- **Fase:** 2

## Contexto

La Fase 2 debe ofrecer un editor de personajes funcional sin generar una imagen completa cada vez que cambia un objeto. El avatar debe combinar piezas compatibles (cuerpo, rostro, traje, sombrero, accesorio, mochila, efecto), colores, materiales y animaciones; guardar la apariencia; disponer de inventario y permitir añadir objetos nuevos sin rediseñar el sistema. Los personajes IA no deben depender de este editor.

No existe todavía economía ni marketplace (Fases 8 y 9), por lo que no se implementan compras, monedas ni desbloqueos.

## Decisión

1. **Módulo `Avatar` propio** con `Domain`, `Application`, `Infrastructure` y `Api`, `AvatarDbContext` y migración `InitialAvatar`. Tablas:
   - `avatar_items`: catálogo (`code` único, nombre, descripción, `slot`, `is_starter`).
   - `avatars`: apariencia por usuario con una pieza por slot (`body`, `face`, `outfit` obligatorios; `hat`, `accessory`, `backpack`, `effect` opcionales), dos colores, material y animación.
   - `avatar_inventory`: piezas desbloqueadas por usuario (`user_id`, `item_id`, `acquired_at`, `source`).
2. **Componentes compatibles por slot.** El backend valida que cada `itemId` exista, pertenezca al slot esperado, esté en el inventario del usuario, y que colores/material/animación pertenezcan a las opciones del catálogo (`AvatarOptions`). No se confía en la validación del frontend.
3. **Catálogo inicial sembrado de forma idempotente** al inicializar la base (`AvatarDatabaseInitializer`): 17 piezas starter (3 cuerpos, 3 rostros, 3 trajes, 2 sombreros equipables, 2 accesorios, 2 mochilas, 2 efectos) más 1 pieza bloqueada `hat-crown` reservada para futuras fases de economía/desbloqueo.
4. **Inventario inicial perezoso.** La primera llamada a `GET /api/avatar/me` crea el inventario con todas las piezas starter y el avatar por defecto del usuario. No se acopla el registro de Identity al módulo Avatar.
5. **Renderizado modular en frontend.** `AvatarPreview` compone capas SVG según el `code` de cada pieza y los colores/material; no se usan imágenes completas regeneradas. Las animaciones (`idle`, `wave`, `bounce`) son CSS con `prefers-reduced-motion` respetado por la regla global.
6. **Persistencia y endpoints** bajo `/api/avatar`: `GET /catalog`, `GET /me`, `PUT /me`, protegidos por permisos `avatar:read` / `avatar:update` añadidos a los roles `Member` y `Admin`.
7. **Independencia de personajes IA.** El catálogo y editor son exclusivos de avatares de usuario; los personajes IA mantendrán identidad canónica propia y no usarán este sistema (ADR 0004).

## Alternativas consideradas

- **Imagen completa regenerada o almacenada por combinación:** descartado por coste, rigidez e imposibilidad de combinar piezas.
- **Guardar el avatar solo en `localStorage`:** descartado; la apariencia debe persistir en la cuenta y validarse en backend.
- **Renderizado 3D o motor de assets externo:** prematuro para Fase 2; SVG modular es suficiente para un editor funcional y extensible.
- **Desbloqueos/economía ya en Fase 2:** fuera de alcance; la pieza bloqueada demuestra el modelo de inventario sin inventar una economía.

## Consecuencias

- Positivas: avatar persistente, validación backend, catálogo extensible, combinaciones ricas sin assets binarios, independiente de los personajes IA.
- Negativas y riesgos conocidos:
  - Añadir una pieza nueva requiere sembrarla en backend y añadir su renderizado por `code` en `AvatarPreview` (no hay carga dinámica de assets).
  - `hat-crown` está bloqueada y no existe todavía forma de desbloquearla; llegará con la economía (Fase 8) o un mecanismo futuro.
  - El avatar no se muestra aún en un perfil público ni en el feed; solo en el editor.
  - No hay presets/múltiples looks ni historial de cambios.
  - La inicialización perezosa del inventario asume una única ejecución concurrente razonable; no hay bloqueo optimista para peticiones simultáneas del primer acceso.

## Referencias

- [`MASTER_PROMPT.md`](../../MASTER_PROMPT.md), secciones 3.2 y 9 (Fase 2).
- [`backend/src/Modules/Avatar/Agora.Modules.Avatar/`](../../backend/src/Modules/Avatar/Agora.Modules.Avatar/)
- [`frontend/src/features/avatar/`](../../frontend/src/features/avatar/)
- [`docs/architecture/overview.md`](../architecture/overview.md)
