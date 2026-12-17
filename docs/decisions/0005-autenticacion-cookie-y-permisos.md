# 0005 — Autenticación con cookie de sesión y autorización por permisos

- **Estado:** Aceptado
- **Fecha:** 2026-12-16
- **Fase:** 1

## Contexto

La Fase 1 necesita cuentas de usuario, sesiones y roles/permisos comprobados en backend. El frontend es una SPA servida en el mismo origen que la API (`/api`), sin CORS. No estaba autorizado integrar un proveedor de identidad externo ni se necesita todavía recuperación de contraseña o verificación por correo. Guardar tokens en `localStorage` expondría la sesión a XSS y añadiría gestión de refresh tokens sin una necesidad actual.

## Decisión

1. **Autenticación por cookie de sesión emitida por ASP.NET Core (`CookieAuthenticationDefaults`).**
   - Nombre `agora.auth`, `HttpOnly`, `SameSite=Lax`, `SecurePolicy=SameAsRequest` (en HTTPS se envía `Secure`).
   - Expiración deslizante de 7 días; no hay refresh tokens en Fase 1.
   - Respuestas 401/403 en JSON `application/problem+json`, nunca redirecciones HTML.
2. **Contraseñas con `PasswordHasher<User>` de ASP.NET Core Identity** (PBKDF2 con sal), a través del puerto `IPasswordHasher` de la capa Application. No se almacenan contraseñas en claro ni hashes reversibles.
   - Reglas mínimas: 8–128 caracteres, al menos una letra y un número.
3. **Roles y permisos en backend.**
   - Roles iniciales: `Member` (permisos `profile:read`, `profile:update`) y `Admin` (`profile:read`, `profile:update`, `admin:users:read`).
   - Los permisos se emiten como claims y se exigen con políticas de ASP.NET Core (`RequireAuthorization(<permiso>)`). El frontend no decide autorización.
   - El registro asigna `Member` por defecto. Los roles y permisos se siembran al inicializar la base de datos.
4. **Rate limiting en endpoints de autenticación:** ventana fija por IP (20 intentos/minuto por defecto, configurable con `RateLimiting:AuthPermitLimit`) y respuesta 429 en ProblemDetails.
5. **Errores genéricos de login:** correo inexistente, contraseña incorrecta o cuenta deshabilitada devuelven el mismo mensaje (`Correo o contraseña incorrectos.`). El registro sí distingue conflicto de correo (409) y errores de validación (400).
6. **Sin CORS:** la SPA usa rutas relativas `/api/*` en el mismo origen.

## Alternativas consideradas

- **JWT en `localStorage`:** descartado por exposición a XSS y necesidad de gestionar expiración/refresh; la cookie `HttpOnly` es más adecuada en una SPA del mismo origen.
- **ASP.NET Core Identity completo con UI/razor:** sobredimensionado para una API minimalista y una SPA; se reutilizó el hasher estándar sin arrastrar el resto del stack.
- **Proveedor OAuth/OIDC externo:** no solicitado y añade configuración y dependencia externa; queda como posible evolución.
- **Autorización solo por rol:** insuficiente para permisos granulares; los claims de permiso permiten crecer sin cambiar endpoints.

## Consecuencias

- Positivas: sesión protegida frente a lectura JavaScript, sin CORS, autorización declarativa y testeable, contraseñas con hasher estándar.
- Negativas y riesgos conocidos:
  - No hay verificación de correo, recuperación de contraseña, MFA ni gestión de sesiones activas en Fase 1.
  - La protección CSRF se apoya en `SameSite=Lax` y peticiones JSON mismo origen; no se emite token antiforgery.
  - El rate limiter es en memoria y por instancia; en varios nodos requerirá almacén distribuido.
  - `SecurePolicy=SameAsRequest` depende de servir la app por HTTPS en producción; el TLS se termina en proxy inverso y habrá que revisar forwarded headers.
  - Los claims de permisos viven en la cookie hasta el siguiente login; un cambio de permisos no invalida sesiones existentes.
  - No existe flujo para asignar el rol `Admin` desde la aplicación: la promoción inicial es manual en base de datos/operación.

## Referencias

- [`backend/src/Modules/Identity/Agora.Modules.Identity/Api/IdentityEndpoints.cs`](../../backend/src/Modules/Identity/Agora.Modules.Identity/Api/IdentityEndpoints.cs)
- [`backend/src/Modules/Identity/Agora.Modules.Identity/Application/AuthService.cs`](../../backend/src/Modules/Identity/Agora.Modules.Identity/Application/AuthService.cs)
- [`docs/api/README.md`](../api/README.md)
