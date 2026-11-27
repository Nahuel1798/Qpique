# Qpique — Sistema de gestión para casa de venta de pesca

Aplicación web para administrar productos, categorías, clientes, ventas, usuarios/roles y reportes de la casa de venta de pesca **Qpique**.

## Estructura del proyecto

```
Qpique/
├── backend/
│   └── QpiqueApi/        # ASP.NET Core 8 Web API (Identity + JWT + EF Core / PostgreSQL)
│       ├── Controllers/  # Auth, Productos, Categorias, Clientes, Ventas, Roles, UserInfo
│       ├── Data/         # ApplicationDbContext
│       ├── DTOs/         # DTOs de autenticación
│       ├── Migrations/   # Migraciones de EF Core
│       ├── Models/       # Entidades del dominio
│       └── wwwroot/      # Imágenes subidas en runtime (no versionadas)
├── frontend/             # Vue 3 + Vite (SPA)
│   ├── public/img/       # Imágenes del catálogo y logo
│   └── src/
│       ├── api/          # Cliente Axios central (token JWT y manejo de errores)
│       ├── components/   # Header, sidebar y footer
│       ├── router/       # Rutas y guardias de autenticación/autorización
│       ├── stores/       # Estado de autenticación
│       └── views/        # Pantallas de la aplicación
├── db_qpiqueweb(final).sql  # Script histórico (MySQL)
└── Qpique.sln
```

El backend y el frontend **se ejecutan por separado**: la SPA llama a la API por HTTP con un token JWT. Las imágenes que se suben (productos, categorías, avatares) las sirve el backend; el frontend resuelve esas rutas automáticamente con `assetUrl()`.

## Tecnologías

- **Backend:** ASP.NET Core 8 Web API, ASP.NET Core Identity + roles, JWT, Entity Framework Core, Npgsql (PostgreSQL).
- **Frontend:** Vue 3 (Composition API), Vue Router, Axios, Vite, Bootstrap 5, Bootstrap Icons.
- **Base de datos:** PostgreSQL (ver `ConnectionStrings:PostgreSQL` en `appsettings.json`).

## Puesta en marcha

### 1. Backend

```bash
dotnet restore Qpique.sln
dotnet run --project backend/QpiqueApi
```

La API queda en `http://localhost:5210` (swagger no incluido; `GET /health` responde `{"status":"ok"}`).

Para crear/actualizar la base de datos:

```bash
dotnet ef database update --project backend/QpiqueApi
```

Los roles `Administrador` y `Empleado` se crean automáticamente al iniciar. Los usuarios nuevos se registran con el rol `Empleado`; un administrador puede cambiar el rol desde **Usuarios y Roles**.

### 2. Frontend

Requiere Node.js 18+.

```bash
cd frontend
npm install
cp .env.example .env   # opcional: cambiar la URL de la API
npm run dev
```

La SPA queda en `http://localhost:5173`. Para producción: `npm run build` (genera `frontend/dist/`).

Si el backend corre en otra dirección, configurá `VITE_API_URL` en `frontend/.env` y `Frontend:Origin` en `backend/QpiqueApi/appsettings.json` para el CORS (se aceptan varios orígenes separados por `;`).

## Autenticación y permisos

- `POST /api/auth/login` devuelve `{ token, expiration, user }`; el token se guarda en `localStorage` y se envía como `Authorization: Bearer <token>`.
- `POST /api/auth/register`, `GET /api/auth/me`, `PUT /api/auth/profile` y `POST /api/auth/change-password` completan el flujo de cuenta.
- Rutas protegidas en el frontend según rol: ventas y clientes para `Administrador`/`Empleado`; productos (crear/editar), categorías, usuarios/roles y ganancias solo para `Administrador`.

## Funcionalidades

- **Productos:** catálogo con filtros y paginación; alta, edición y baja lógica con imagen.
- **Categorías:** alta, edición y baja lógica con imagen.
- **Clientes:** búsqueda, paginación, alta, edición y eliminación.
- **Ventas:** carga con selección de productos y clientes, cálculo de totales, descuento/devolución de stock, edición, eliminación e informe de ganancias (día/semana/mes).
- **Usuarios y roles:** alta desde registro, edición de datos/rol, cambio de avatar y contraseña; protecciones para no eliminar el propio usuario ni al último administrador.

> Nota: `db_qpiqueweb(final).sql` es un dump histórico en MySQL; la base actual se gestiona con las migraciones de EF Core sobre PostgreSQL.
