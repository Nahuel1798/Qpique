# Qpique API (backend)

API REST ASP.NET Core 8 para Qpique. Auth con JWT Bearer, datos en PostgreSQL y contratos
JSON documentados con OpenAPI/Swagger.

## Ejecutar

```bash
dotnet restore
dotnet run
```

Por defecto escucha en `http://localhost:5210` (`Properties/launchSettings.json`).

- **Swagger UI:** <http://localhost:5210/swagger>
- **Documento OpenAPI JSON:** <http://localhost:5210/swagger/v1/swagger.json>
- **Health check:** <http://localhost:5210/health>

La raíz `/` redirige a Swagger. **Swagger queda deshabilitado por defecto fuera de
Development**; para volver a habilitarlo en producción:

```json
"Swagger": { "Enabled": true }
```

o bien `Swagger__Enabled=true` como variable de entorno.

### Seguridad

- `Jwt:Key` debe tener al menos 32 bytes. En producción la API no arranca con las
  claves de ejemplo incluidas en el repositorio.
- Las contraseñas requieren un mínimo de 8 caracteres, mayúscula, minúscula,
  número y carácter especial.
- Login, registro y refresh tienen límite de intentos por IP y bloqueo temporal
  de la cuenta tras 5 intentos fallidos.
- Las imágenes subidas se validan por tamaño (máximo 5 MB), extensión permitida y
  firma binaria; se guardan con nombre aleatorio y nunca se aceptan SVG/HTML.

## Configuración

| Clave | Descripción |
| --- | --- |
| `ConnectionStrings:PostgreSQL` | Cadena de conexión a la base de datos. |
| `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` | Firma y validación del token. **Cambiar `Jwt:Key` en producción** (mínimo 32 bytes). Se puede sobreescribir con `Jwt__Key`. |
| `Frontend:Origins` | Orígenes web autorizados por CORS (array). Incluye `http://10.0.2.2:5210` para WebView en el emulador. |
| `Swagger:Enabled` | Habilita `/swagger` y el documento OpenAPI (deshabilitado por defecto fuera de Development). |
| `ReverseProxy:Enabled` | Acepta `X-Forwarded-For/Proto` cuando corre detrás de nginx. |

## Contrato de la API

- Todas las respuestas son JSON en **camelCase**; los DTOs de respuesta están en [`DTOs/`](DTOs/).
- Las rutas vuelven a ser las mismas que usaba el frontend Vue (`/api/auth`, `/api/ProductosApi`, etc.).
- Las imágenes se devuelven como **rutas relativas** (`/img/productos/...`). En el cliente hay que prefijarlas con la URL base.
- Los errores controlados devuelven `{ "message": "..." }` con el código HTTP acorde (400, 401, 404...).
- Los errores de validación automáticos de ASP.NET devuelven `ValidationProblemDetails`
  (`{ "title", "errors": { "campo": ["mensaje"] } }`).
- `POST /api/auth/login` devuelve `{ token, expiration, refreshToken, refreshTokenExpiration, user }`.
  El access token dura 15 minutos; renovarlo con `POST /api/auth/refresh`. Enviar el token en
  las demás llamadas como `Authorization: Bearer <token>`. No se usan cookies.

## Cliente Android (Kotlin)

Ver [`docs/ANDROID.md`](docs/ANDROID.md) para la configuración de Retrofit, las URLs según
emulador/dispositivo y el cliente de ejemplo en [`docs/android/QpiqueApiClient.kt`](docs/android/QpiqueApiClient.kt).
El documento OpenAPI también sirve para generar modelos y servicios automáticamente con
OpenAPI Generator (`kotlin`, `kotlinx-serialization` o `retrofit2` como target).
