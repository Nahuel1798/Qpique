<div align="center">
  <img src="frontend/public/img/QpiqueLogo.jpeg" alt="Qpique" width="170" />

  <h1>Qpique</h1>

  <p><strong>Sistema de gestión para una casa de venta de pesca</strong></p>

  <p>
    Aplicación web full stack para administrar catálogo, stock, clientes, ventas,
    usuarios y reportes de ganancias, con un sitio público y un panel de gestión
    protegido por roles.
  </p>

  <p>
    <img src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 8" />
    <img src="https://img.shields.io/badge/Vue-3-42B883?logo=vuedotjs&logoColor=white" alt="Vue 3" />
    <img src="https://img.shields.io/badge/Vite-5-646CFF?logo=vite&logoColor=white" alt="Vite 5" />
    <img src="https://img.shields.io/badge/PostgreSQL-4169E1?logo=postgresql&logoColor=white" alt="PostgreSQL" />
    <img src="https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white" alt="Bootstrap 5" />
  </p>
</div>

---

## Contenido

- [Descripción](#descripción)
- [Funcionalidades](#funcionalidades)
- [Stack tecnológico](#stack-tecnológico)
- [Arquitectura](#arquitectura)
- [Estructura del repositorio](#estructura-del-repositorio)
- [Requisitos](#requisitos)
- [Puesta en marcha](#puesta-en-marcha)
- [Configuración](#configuración)
- [Roles y permisos](#roles-y-permisos)
- [API](#api)
- [Base de datos](#base-de-datos)
- [Cliente Android](#cliente-android)
- [Autor](#autor)

## Descripción

**Qpique** es una aplicación web pensada para una casa de pesca. Combina un sitio
público (inicio, catálogo, nosotros y contacto) con un panel de gestión protegido
por autenticación y roles.

El repositorio es un **monorepo** con dos aplicaciones que se ejecutan por separado
y se comunican por HTTP:

- `backend/` — API REST en **ASP.NET Core 8** con **PostgreSQL**.
- `frontend/` — SPA en **Vue 3 + Vite**.

| Servicio | URL por defecto |
| --- | --- |
| API | <http://localhost:5210> |
| Swagger UI | <http://localhost:5210/swagger> |
| SPA | <http://localhost:5173> |

## Funcionalidades

### Sitio público

- Inicio con carrusel y secciones informativas.
- Catálogo de productos con filtros por categoría, búsqueda y paginación.
- Carrito y compra online en dos pasos: confirmación del pedido, elección del
  método de pago (Mercado Pago o tarjeta) y envío del resumen por WhatsApp.
- Páginas de **Nosotros** y **Contacto**.
- Registro e inicio de sesión.

### Panel de gestión

- **Productos:** catálogo, filtros, alta y edición con imagen, baja lógica y
  generación/descarga de código de barras.
- **Categorías:** alta, edición y baja lógica con imagen.
- **Clientes:** búsqueda, paginación, alta, edición y eliminación.
- **Ventas:** carrito, selección de cliente, métodos de pago, cálculo de totales,
  descuento y devolución de stock, edición, eliminación y filtros por fecha,
  cliente o producto.
- **Ganancias:** totales del día, la semana y el mes, más un gráfico por rango de fechas.
- **Usuarios y roles:** edición de datos y rol, avatar y cambio de contraseña.
  Protecciones para no eliminar el propio usuario ni al último administrador.
- **Perfil:** datos personales, avatar y contraseña.

## Stack tecnológico

| Capa | Tecnologías |
| --- | --- |
| **Backend** | ASP.NET Core 8, ASP.NET Core Identity, JWT Bearer, Entity Framework Core 8, Npgsql, Swashbuckle (Swagger/OpenAPI) |
| **Frontend** | Vue 3 (Composition API), Vue Router 4, Axios, Vite 5, Bootstrap 5, Bootstrap Icons, JsBarcode |
| **Base de datos** | PostgreSQL |
| **Herramientas** | .NET 8 SDK, Node.js 18+, npm, EF Core CLI |

## Arquitectura

```text
┌──────────────────┐        HTTP + JWT        ┌───────────────────┐
│   Vue 3 SPA      │ ───────────────────────► │  ASP.NET Core 8   │
│   (Vite, Axios)  │ ◄─────────────────────── │  Web API          │
└──────────────────┘      JSON en camelCase    └─────────┬─────────┘
                                                         │ EF Core
                                                         ▼
                                                ┌───────────────────┐
                                                │    PostgreSQL     │
                                                └───────────────────┘
```

- El frontend guarda el token en `localStorage` y lo envía como
  `Authorization: Bearer <token>`.
- Las imágenes subidas se sirven desde `backend/QpiqueApi/wwwroot`; la API devuelve
  rutas relativas y el frontend las completa con `assetUrl()`.
- La API documenta sus contratos con **Swagger/OpenAPI**, lo que permite generar
  clientes para otras plataformas (por ejemplo, Android/Kotlin).

## Estructura del repositorio

```text
Qpique/
├── backend/
│   └── QpiqueApi/
│       ├── Controllers/        # Auth y endpoints de la API
│       ├── Data/               # ApplicationDbContext
│       ├── DTOs/               # Contratos de entrada y salida
│       ├── Migrations/         # Migraciones de EF Core
│       ├── Models/             # Entidades del dominio
│       ├── Swagger/            # Configuración de OpenAPI
│       ├── docs/               # Guía y cliente de ejemplo para Android
│       ├── wwwroot/            # Imágenes servidas por la API
│       ├── Program.cs
│       ├── appsettings.json
│       └── README.md           # Documentación específica del backend
├── frontend/
│   ├── public/img/             # Logo, carrusel e imágenes base
│   └── src/
│       ├── api/                # Cliente Axios, JWT y manejo de errores
│       ├── components/         # Header, sidebar, footer, toasts, etc.
│       ├── composables/        # Utilidades reutilizables
│       ├── router/             # Rutas y guardias por rol
│       ├── stores/             # Estado de autenticación
│       ├── utils/              # Códigos de barras
│       └── views/              # Pantallas de la aplicación
├── db_qpiqueweb(final).sql     # Dump histórico (MySQL, no utilizado)
├── Qpique.sln
└── README.md
```

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 18+](https://nodejs.org/) y npm
- [PostgreSQL](https://www.postgresql.org/) en ejecución
- Opcional: `dotnet-ef` para aplicar migraciones

  ```bash
  dotnet tool install --global dotnet-ef
  ```

## Puesta en marcha

### 1. Clonar el repositorio

```bash
git clone https://github.com/Nahuel1798/Qpique.git
cd Qpique
```

### 2. Backend

```bash
dotnet restore Qpique.sln
dotnet run --project backend/QpiqueApi
```

La API queda disponible en <http://localhost:5210>.

| Recurso | URL |
| --- | --- |
| Swagger UI | <http://localhost:5210/swagger> |
| OpenAPI JSON | <http://localhost:5210/swagger/v1/swagger.json> |
| Health check | <http://localhost:5210/health> |

Antes de iniciar, configurá la conexión a PostgreSQL en
`backend/QpiqueApi/appsettings.json` o mediante variables de entorno. Luego aplicá
las migraciones:

```bash
dotnet ef database update --project backend/QpiqueApi
```

Los roles `Administrador` y `Empleado` se crean automáticamente al iniciar. Todo
usuario que se registre queda con el rol `Empleado`; un administrador puede
cambiar el rol desde **Usuarios y roles**.

### 3. Frontend

```bash
cd frontend
npm install
cp .env.example .env
npm run dev
```

La SPA queda disponible en <http://localhost:5173>.

Si la API corre en otra dirección, ajustá `VITE_API_URL` en `frontend/.env` y
agregá el origen del frontend en `Frontend:Origins` del backend para habilitar CORS.

### 4. Build de producción

```bash
cd frontend
npm run build   # genera frontend/dist/
```

### 5. Docker (servidor local)

La forma más simple de dejar Qpique corriendo como servidor es Docker Compose:
levanta PostgreSQL, la API y la SPA (servida por nginx) con un solo comando.

```bash
cp .env.docker.example .env    # editar claves y contraseñas
docker compose up -d --build
```

La aplicación queda en <http://qpique.local> (o <http://localhost>) y la API en
<http://localhost:5210>. El nombre se configura con
`scripts/setup-local-domain.ps1`. Las migraciones y el usuario administrador inicial
se crean automáticamente. La guía completa (acceso desde la red local, firewall,
arranque automático en Windows, backups y migración de datos) está en
[`DOCKER.md`](DOCKER.md).

## Configuración

### Backend (`backend/QpiqueApi/appsettings.json`)

| Clave | Descripción |
| --- | --- |
| `ConnectionStrings:PostgreSQL` | Cadena de conexión a PostgreSQL. |
| `Jwt:Key` | Clave de firma del token (mínimo 32 bytes). **Cambiarla en producción.** |
| `Jwt:Issuer` / `Jwt:Audience` | Emisor y audiencia del JWT. |
| `Frontend:Origins` | Orígenes web permitidos por CORS (array). |
| `ReverseProxy:Enabled` | Usa `X-Forwarded-For/Proto` cuando la API corre detrás de nginx (Docker). |
| `Swagger:Enabled` | Habilita `/swagger` y el documento OpenAPI. Por defecto solo en Development. |

Las claves se pueden sobrescribir con variables de entorno usando `__` como
separador. Por ejemplo: `ConnectionStrings__PostgreSQL`, `Jwt__Key` o
`Swagger__Enabled=false`.

### Frontend (`frontend/.env`)

| Variable | Descripción |
| --- | --- |
| `VITE_API_URL` | URL base del backend. Por defecto `http://localhost:5210`. |
| `VITE_WHATSAPP_NUMBER` | Número que recibe los pedidos por WhatsApp, solo dígitos y con código de país (ej. `5492664123456`). Si no se configura, se oculta la opción de enviar el pedido. |

> **Seguridad:** las credenciales incluidas en `appsettings.json` son de desarrollo.
> No las uses en producción. Configurá secretos con variables de entorno o
> `dotnet user-secrets`.
>
> Medidas incluidas: contraseñas de 8+ caracteres con mayúscula, minúscula, número
> y símbolo; bloqueo temporal tras 5 intentos fallidos; límite de intentos por IP
> en login/registro/refresh; validación real de imágenes subidas (tamaño, formato y
> firma binaria); cabeceras de seguridad y CSP; Swagger apagado por defecto fuera
> de Development. En Docker, `JWT_KEY` y `ADMIN_PASSWORD` son obligatorias y las
> claves de ejemplo hacen fallar el arranque en producción.

## Roles y permisos

Acceso desde la interfaz:

| Módulo | Administrador | Empleado | Público |
| --- | :---: | :---: | :---: |
| Inicio, catálogo, nosotros y contacto | ✅ | ✅ | ✅ |
| Ver productos | ✅ | ✅ | ✅ |
| Crear, editar o eliminar productos | ✅ | — | — |
| Ventas y clientes | ✅ | ✅ | — |
| Ganancias | ✅ | — | — |
| Categorías | ✅ | — | — |
| Usuarios y roles | ✅ | — | — |
| Perfil propio | ✅ | ✅ | — |

> La tabla refleja el acceso desde la interfaz. La API puede habilitar operaciones
> adicionales para `Empleado` (por ejemplo, editar productos o consultar ganancias);
> el detalle completo está en Swagger.

## API

La API usa **JWT Bearer** (sin cookies), responde JSON en **camelCase** y documenta
todos sus endpoints en Swagger. En la UI de Swagger, usá **Authorize** y pegá solo
el token, sin la palabra `Bearer`.

### Autenticación

```bash
curl -X POST http://localhost:5210/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"usuario@qpique.com","password":"TuPassword123!"}'
```

La respuesta tiene la forma:

```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiration": "2026-12-01T12:00:00Z",
  "refreshToken": "…",
  "refreshTokenExpiration": "2026-12-08T12:00:00Z",
  "user": { "id": "...", "nombre": "...", "roles": ["Administrador"] }
}
```

El access token dura **15 minutos**. Cuando vence, el frontend lo renueva con
`POST /api/auth/refresh` (el refresh token dura 7 días y rota en cada uso). Enviar
el access token en las llamadas protegidas como `Authorization: Bearer <token>`.

### Endpoints públicos

| Método | Endpoint | Descripción |
| --- | --- | --- |
| `POST` | `/api/auth/login` | Inicia sesión y devuelve el access token y el refresh token. |
| `POST` | `/api/auth/refresh` | Rota el refresh token y devuelve un nuevo access token. |
| `POST` | `/api/auth/logout` | Revoca el refresh token (cierre de sesión). |
| `POST` | `/api/auth/register` | Registra un usuario con rol `Empleado`. |
| `GET` | `/api/ProductosApi/Filtrados` | Catálogo paginado (`categoriaId`, `nombre`, `page`, `pageSize`). |
| `GET` | `/api/ProductosApi/Categorias` | Lista de categorías para el catálogo. |
| `GET` | `/health` | Estado del servicio. |

### Endpoints protegidos

| Recurso | Endpoints | Acceso |
| --- | --- | --- |
| **Cuenta** | `GET /api/auth/me`, `PUT /api/auth/profile`, `POST /api/auth/change-password` | Autenticado |
| **Productos** | `GET /api/ProductosApi/{id}`, `GET /api/ProductosApi/Ids`, `PUT /api/ProductosApi/{id}` | Admin / Empleado |
|  | `POST /api/ProductosApi`, `DELETE /api/ProductosApi/{id}` | Solo Admin |
| **Clientes** | `GET/POST /api/ClientesApi`, `GET/PUT/DELETE /api/ClientesApi/{id}`, `/Paginado`, `/Buscar` | Admin / Empleado |
| **Ventas** | `GET/POST /api/VentasApi`, `PUT/DELETE /api/VentasApi/{id}`, `/Filtradas`, `/Resumen` | Admin / Empleado |
| **Categorías** | `GET/POST /api/CategoriasApi`, `GET/PUT/DELETE /api/CategoriasApi/{id}` | Solo Admin |
| **Usuarios y roles** | `GET/PUT/DELETE /api/RolesApi/{id}`, `/roles`, `/Usuarios`, `POST /{id}/avatar` | Solo Admin |
| **Info del usuario** | `GET /api/UserInfo/roles` | Autenticado |

### Convenciones

- **Errores controlados:** `{ "message": "..." }` con el código HTTP correspondiente.
- **Errores de validación:** `ValidationProblemDetails`
  (`{ "title": "...", "errors": { "campo": ["mensaje"] } }`).
- **Fechas:** las respuestas usan UTC ISO 8601. Los filtros de ventas
  (`dia`, `fechaDesde`, `fechaHasta`) se interpretan como días calendario de
  Argentina (`America/Argentina/Buenos_Aires`).
- **Dinero:** usar `decimal`/`BigDecimal`; evitar punto flotante.
- **Imágenes:** la API devuelve rutas relativas; el cliente debe prefijarlas con la
  URL base.
- **Archivos:** las altas y ediciones con imagen usan `multipart/form-data`.

## Base de datos

- El esquema se gestiona con **migraciones de EF Core** en
  `backend/QpiqueApi/Migrations`.
- Productos y categorías usan **baja lógica** mediante el campo `Estado`.
- Las imágenes subidas en runtime no se versionan (ver `.gitignore`); las imágenes
  base del catálogo sí.
- `db_qpiqueweb(final).sql` es un dump histórico en **MySQL** y no se usa para la
  base actual.

## Cliente Android

La API está preparada para clientes nativos. La guía completa está en
[`backend/QpiqueApi/docs/ANDROID.md`](backend/QpiqueApi/docs/ANDROID.md) e incluye:

- URLs según emulador o dispositivo físico.
- Configuración de Retrofit y del interceptor JWT.
- Cliente de ejemplo en
  [`QpiqueApiClient.kt`](backend/QpiqueApi/docs/android/QpiqueApiClient.kt).
- Reglas del contrato y listado de endpoints.

También se puede generar un cliente automáticamente a partir del OpenAPI JSON:

```bash
openapi-generator-cli generate \
  -i http://localhost:5210/swagger/v1/swagger.json \
  -g kotlin \
  -o android-client
```

## Autor

Desarrollado por [Nahuel](https://github.com/Nahuel1798).

Repositorio: [github.com/Nahuel1798/Qpique](https://github.com/Nahuel1798/Qpique)
