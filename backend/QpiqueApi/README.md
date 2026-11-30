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

La raíz `/` redirige a Swagger. Para desactivar Swagger en producción:

```json
"Swagger": { "Enabled": false }
```

o bien `Swagger__Enabled=false` como variable de entorno.

## Configuración

| Clave | Descripción |
| --- | --- |
| `ConnectionStrings:PostgreSQL` | Cadena de conexión a la base de datos. |
| `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` | Firma y validación del token. **Cambiar `Jwt:Key` en producción** (mínimo 32 bytes). Se puede sobreescribir con `Jwt__Key`. |
| `Frontend:Origins` | Orígenes web autorizados por CORS (array). Incluye `http://10.0.2.2:5210` para WebView en el emulador. |
| `Swagger:Enabled` | Habilita `/swagger` y el documento OpenAPI. |

## Contrato de la API

- Todas las respuestas son JSON en **camelCase**; los DTOs de respuesta están en [`DTOs/`](DTOs/).
- Las rutas vuelven a ser las mismas que usaba el frontend Vue (`/api/auth`, `/api/ProductosApi`, etc.).
- Las imágenes se devuelven como **rutas relativas** (`/img/productos/...`). En el cliente hay que prefijarlas con la URL base.
- Los errores controlados devuelven `{ "message": "..." }` con el código HTTP acorde (400, 401, 404...).
- Los errores de validación automáticos de ASP.NET devuelven `ValidationProblemDetails`
  (`{ "title", "errors": { "campo": ["mensaje"] } }`).
- `POST /api/auth/login` devuelve `{ token, expiration, user }`. Enviar el token en las demás
  llamadas como `Authorization: Bearer <token>`. No se usan cookies.

## Cliente Android (Kotlin)

Ver [`docs/ANDROID.md`](docs/ANDROID.md) para la configuración de Retrofit, las URLs según
emulador/dispositivo y el cliente de ejemplo en [`docs/android/QpiqueApiClient.kt`](docs/android/QpiqueApiClient.kt).
El documento OpenAPI también sirve para generar modelos y servicios automáticamente con
OpenAPI Generator (`kotlin`, `kotlinx-serialization` o `retrofit2` como target).
