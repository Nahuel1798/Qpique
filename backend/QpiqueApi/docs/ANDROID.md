# Conectar la API desde Kotlin (Android)

La API ya está preparada para clientes nativos: autenticación **JWT Bearer** (sin cookies),
respuestas JSON uniformes en `camelCase`, DTOs con nombre (generan modelos limpios desde
Swagger) y CORS configurado para el frontend web / WebView.

## 1. URL base

| Escenario | URL base |
| --- | --- |
| Emulador Android → backend en la PC | `http://10.0.2.2:5210/` |
| Dispositivo físico en la misma Wi-Fi | `http://<IP-DE-LA-PC>:5210/` |
| Genymotion | `http://10.0.3.2:5210/` |
| Producción | `https://<tu-dominio>/` |

El backend escucha en `http://localhost:5210` (ver `launchSettings.json`). Para probar desde
otro dispositivo, ejecutalo con `dotnet run --urls http://0.0.0.0:5210` y permití el puerto
en el firewall.

> Las apps nativas no envían header `Origin`, así que **CORS no las bloquea**. Si usás WebView,
> Capacitor o un cliente HTTP del navegador, agregá ese origen a `Frontend:Origins` en
> `appsettings.json` (ya está `http://10.0.2.2:5210`).

## 2. Swagger / OpenAPI

- UI: `http://10.0.2.2:5210/swagger` (en la PC: `http://localhost:5210/swagger`)
- JSON: `http://10.0.2.2:5210/swagger/v1/swagger.json`

En Swagger, tocá **Authorize** y pegá solo el token (sin `Bearer`). Para generar el cliente:

```bash
openapi-generator-cli generate \
  -i http://localhost:5210/swagger/v1/swagger.json \
  -g kotlin \
  -o android-client
```

## 3. Login y uso del token

```bash
curl -X POST http://localhost:5210/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"usuario@qpique.com","password":"TuPass123!"}'
```

Respuesta:

```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiration": "2026-11-29T12:00:00Z",
  "user": { "id": "...", "nombre": "...", "roles": ["Administrador"] }
}
```

Guardá `token` (por ejemplo en `DataStore`) y agregalo a **todas** las llamadas protegidas:

```
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```

El token dura 24 horas; ante un `401` hay que volver a loguearse.

## 4. Dependencias Gradle

```kotlin
dependencies {
    implementation("com.squareup.retrofit2:retrofit:2.11.0")
    implementation("com.squareup.retrofit2:converter-gson:2.11.0")
    implementation("com.squareup.okhttp3:okhttp:4.12.0")
    implementation("com.squareup.okhttp3:logging-interceptor:4.12.0")
}

android {
    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
}
```

Permiso de internet en `AndroidManifest.xml`:

```xml
<uses-permission android:name="android.permission.INTERNET" />
```

Para HTTP (no HTTPS) en Android 9+ hace falta `android:usesCleartextTraffic="true"` en el
`<application>` del manifest, o un `network_security_config.xml` que permita el dominio.
**Solo para desarrollo**; en producción usá HTTPS.

## 5. Cliente de ejemplo

Copiar [`android/QpiqueApiClient.kt`](android/QpiqueApiClient.kt) al proyecto Android. Incluye:

- `Interceptor` que agrega el `Bearer` token.
- `Retrofit` + `Gson` con `BigDecimal` para precios/totales.
- Servicio con **todos** los endpoints (JSON y `multipart/form-data`).
- Data classes que coinciden con los DTOs del backend.

Uso mínimo:

```kotlin
val api = QpiqueApi.create(
    baseUrl = "http://10.0.2.2:5210/",
    tokenProvider = { tokenStore.get() } // devuelve null hasta hacer login
)

val login = api.login(LoginRequest("usuario@qpique.com", "TuPass123!"))
tokenStore.save(login.token)

val productos = api.productosFiltrados(pagina = 1, tamanoPagina = 20)
val imagenCompleta = QpiqueApi.assetUrl("http://10.0.2.2:5210/", productos.productos.first().imagenUrl)
```

## 6. Reglas del contrato

- **Fechas:** el backend devuelve UTC ISO 8601 (`2026-11-28T15:30:45.123Z`). Los filtros de
  ventas (`dia`, `fechaDesde`, `fechaHasta`) se interpretan como días de Argentina
  (`America/Argentina/Buenos_Aires`); enviar `yyyy-MM-dd` o ISO 8601.
- **Decimales:** usar `BigDecimal` (` precio`, `total`, `precioUnitario`). Evitar `Double` para dinero.
- **Campos nulos:** `descripcion`, `telefono`, `email`, `avatar`, `imagenUrl` pueden ser `null`.
- **Paginado:** las respuestas de listas trayendo `total` y la colección (`productos`,
  `clientes`, `ventas`, `usuarios`).
- **Subida de archivos:** usar `multipart/form-data`. Nombres de partes:
  - `POST/PUT /api/ProductosApi`: `Nombre`, `Descripcion`, `Precio`, `Stock`, `CategoriaId`, `imagen` / `nuevaImagen`.
  - `POST/PUT /api/CategoriasApi`: `Nombre`, `Imagen`.
  - `PUT /api/auth/profile`: `nombre`, `apellido`, `phoneNumber`, `avatar`.
  - `POST /api/RolesApi/{id}/avatar`: `file`.
- **Errores:** `ErrorDto { message }` para errores controlados; los 401 significan token vencido.
- **Imágenes:** las rutas son relativas. Prefijar con la URL base (función `assetUrl` del ejemplo).

## 7. Endpoints

Públicos (sin token):

| Método | Ruta | Descripción |
| --- | --- | --- |
| POST | `/api/auth/login` | Login, devuelve JWT. |
| POST | `/api/auth/register` | Registro (rol Empleado). |
| GET | `/api/ProductosApi/Filtrados` | Catálogo paginado (`categoriaId`, `nombre`, `page`, `pageSize`). |
| GET | `/api/ProductosApi/Categorias` | Categorías. |
| GET | `/health` | Estado del servicio. |

Protegidos (Bearer):

| Método | Ruta | Roles |
| --- | --- | --- |
| GET | `/api/auth/me`, `PUT /api/auth/profile`, `POST /api/auth/change-password` | cualquier usuario |
| GET | `/api/ProductosApi/Ids`, `GET/PUT/DELETE /api/ProductosApi/{id}` | Admin/Empleado (POST y DELETE solo Admin) |
| GET/POST/PUT/DELETE | `/api/ClientesApi` | Admin/Empleado |
| GET/POST/PUT/DELETE | `/api/VentasApi` (+ `/Filtradas`, `/Resumen`) | Admin/Empleado |
| GET/POST/PUT/DELETE | `/api/CategoriasApi` | Admin |
| GET/PUT/DELETE | `/api/RolesApi` (+ `/roles`, `/Usuarios`, `/{id}/avatar`) | Admin |
| GET | `/api/UserInfo/roles` | cualquier usuario |
