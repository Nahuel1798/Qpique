# Qpique como servidor local con Docker

Esta guía deja la aplicación completa (web + API + PostgreSQL) corriendo en esta
computadora y accesible desde otros dispositivos de la red local.

## Qué se levanta

| Servicio | Imagen / build | Puerto en el host | Para qué |
| --- | --- | --- | --- |
| `web` | `frontend/Dockerfile` (Vite + nginx) | `80` (`WEB_PORT`) | Interfaz de Qpique en `http://qpique.local` |
| `api` | `backend/Dockerfile` (ASP.NET Core 8) | `5210` (`API_PORT`) | Swagger, cliente Android, Postman |
| `db` | `postgres:16-alpine` | *no expuesto* | Base de datos |

nginx sirve la SPA y redirige `/api`, `/swagger`, `/health` y las imágenes subidas
(`/img/productos`, `/img/categorias`, `/img/avatars`) a la API. Por eso el navegador
usa **un solo origen** (`http://qpique.local`) y no hay problemas de CORS ni de IP fija.

Los datos se guardan en volúmenes de Docker:

- `qpique_pgdata`: base de datos.
- `qpique_productos`, `qpique_categorias`, `qpique_avatars`: imágenes subidas.

## Requisitos

- Docker Desktop para Windows con backend WSL 2 (ya instalado en esta máquina).
- Puertos `80` y `5210` libres (se pueden cambiar en `.env`).

## Primer arranque

Desde la raíz del proyecto:

```powershell
# 1. Crear la configuración local
Copy-Item .env.docker.example .env

# 2. Editar .env y cambiar como mínimo POSTGRES_PASSWORD, JWT_KEY y ADMIN_PASSWORD
notepad .env

# 3. Construir y levantar todo
docker compose up -d --build
```

Abrir <http://qpique.local> e iniciar sesión con el usuario administrador definido
en `.env` (`ADMIN_EMAIL` / `ADMIN_PASSWORD`). Ese usuario se crea automáticamente la
primera vez, solo si el correo no existe. Las migraciones de EF Core se aplican solas
al arrancar la API (`Database__AutoMigrate=true`).

### Nombre `qpique.local`

El nombre se resuelve con una entrada en el archivo `hosts` de Windows. En esta PC ya
está configurado:

```powershell
# Ejecutar como Administrador (solo la primera vez)
powershell -ExecutionPolicy Bypass -File .\scripts\setup-local-domain.ps1
```

El script agrega `127.0.0.1 qpique.local`, crea la regla de firewall para el puerto 80
y es seguro ejecutarlo varias veces (no duplica entradas).

### URLs

| Recurso | URL |
| --- | --- |
| Aplicación web | <http://qpique.local> (o <http://localhost>) |
| Swagger | <http://localhost:5210/swagger> (solo con `SWAGGER_ENABLED=true`) |
| Health check | <http://localhost:5210/health> |

## Acceso desde otros dispositivos de la red

1. Averiguar la IP de esta computadora:

   ```powershell
   ipconfig
   ```

   Usar la IPv4 de la interfaz activa (por ejemplo `192.168.1.37`).

2. Permitir el puerto en el Firewall de Windows. El script
   `setup-local-domain.ps1` ya crea la regla del puerto 80; si querés hacerlo a mano
   (PowerShell **como administrador**):

   ```powershell
   New-NetFirewallRule -DisplayName "Qpique Web (HTTP)" -Direction Inbound -Protocol TCP -LocalPort 80 -Action Allow
   New-NetFirewallRule -DisplayName "Qpique API" -Direction Inbound -Protocol TCP -LocalPort 5210 -Action Allow
   ```

3. Desde el celular u otra PC:

   - Por IP (funciona siempre): `http://192.168.1.37`.
   - Con el nombre, en **otra PC Windows** ejecutá como administrador:

     ```powershell
     powershell -ExecutionPolicy Bypass -File .\scripts\setup-local-domain.ps1 -ServerIP 192.168.1.37
     ```

     y luego entrá a `http://qpique.local`.

   - Android/iPhone no permiten editar el archivo `hosts` sin root o un perfil de
     configuración, así que en esos casos conviene usar la IP.

> Para que `qpique.local` funcione en **todos** los dispositivos sin configurar cada
> uno, se puede montar un DNS local (por ejemplo AdGuard Home o dnsmasq) y apuntar el
> router a esa DNS. Es opcional.

> Para que la IP no cambie, conviene reservarle una IP fija en el router (DHCP
> reservation) o configurarla manualmente en Windows. Si cambia, actualizá las
> entradas de `hosts` con el nuevo valor de `-ServerIP`.

## Arranque automático

Los contenedores tienen `restart: unless-stopped`, así que vuelven solos cuando Docker
se inicia. Solo hay que asegurarse de que Docker Desktop arranque con Windows.

### Opción A: ajuste de Docker Desktop (recomendada)

1. Abrir Docker Desktop → **Settings** → **General**.
2. Activar **Start Docker Desktop when you sign in to your computer**.
3. Aplicar y reiniciar.

Con esto, al iniciar sesión se levantan solos los contenedores. Es la forma más simple
y estable en Windows.

### Opción B: tarea programada de Windows

Si querés que además se ejecute `docker compose` explícitamente al iniciar sesión:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install-autostart.ps1
```

El script registra la tarea **Qpique Docker**, que abre Docker Desktop si hace falta,
espera a que esté listo y ejecuta `docker compose up -d`.

Para quitarla:

```powershell
Unregister-ScheduledTask -TaskName 'Qpique Docker' -Confirm:$false
```

### Arranque sin iniciar sesión (servidor "headless")

Docker Desktop necesita una sesión de usuario. Si querés que la PC levante Qpique
aunque nadie inicie sesión, tenés dos caminos:

- Activar el inicio de sesión automático de Windows (`netplwiz`) y usar la Opción A/B.
- Instalar Docker Engine dentro de WSL 2 con `systemd` y ejecutar allí
  `docker compose up -d` como servicio. Es más avanzado y no usa Docker Desktop.

## Comandos útiles

```powershell
# Ver estado
docker compose ps

# Ver logs (seguido)
docker compose logs -f api
docker compose logs -f web

# Detener sin borrar datos
docker compose stop

# Volver a levantar
docker compose start

# Actualizar el código y reconstruir
git pull
docker compose up -d --build

# Apagar y borrar contenedores (los datos quedan en volúmenes)
docker compose down
```

## Datos y copias de seguridad

### Backup de la base

```powershell
docker compose exec -T db pg_dump -U qpique -d Qpique -Fc -f /tmp/backup_qpique.dump
docker compose cp db:/tmp/backup_qpique.dump .\backup_qpique.dump
```

(Reemplazar usuario/base si los cambiaste en `.env`.)

### Restaurar un backup

```powershell
docker compose cp .\backup_qpique.dump db:/tmp/backup_qpique.dump
docker compose exec -T db pg_restore -U qpique -d Qpique --clean --if-exists /tmp/backup_qpique.dump
```

### Backup de imágenes subidas

```powershell
docker run --rm -v qpique_productos:/data -v ${PWD}:/backup alpine tar czf /backup/productos.tar.gz -C /data .
docker run --rm -v qpique_categorias:/data -v ${PWD}:/backup alpine tar czf /backup/categorias.tar.gz -C /data .
docker run --rm -v qpique_avatars:/data -v ${PWD}:/backup alpine tar czf /backup/avatars.tar.gz -C /data .
```

## Migrar datos de una base PostgreSQL existente

Si ya tenías Qpique funcionando contra un PostgreSQL local y querés conservar los
datos, exportá e importá antes de empezar a cargar datos nuevos:

```powershell
# Exportar desde el PostgreSQL local (requiere psql instalado)
pg_dump -h localhost -U postgres -d Qpique -Fc -f qpique_local.dump

# Levantar Qpique con Docker y restaurar
docker compose up -d
docker compose cp .\qpique_local.dump db:/tmp/qpique_local.dump
docker compose exec -T db pg_restore -U qpique -d Qpique --clean --if-exists /tmp/qpique_local.dump
```

Las imágenes que ya existían en `backend/QpiqueApi/wwwroot/img/...` se copian a los
volúmenes la primera vez que se crean. Si más adelante agregás imágenes manualmente
al repositorio, hay que copiarlas al volumen o reconstruir desde cero.

## Seguridad

- Creá el `.env` a partir de `.env.docker.example`. `JWT_KEY` y `ADMIN_PASSWORD`
  son obligatorias: el contenedor no arranca si falta alguna, y la API rechaza las
  claves de ejemplo. Cambiá también `POSTGRES_PASSWORD`.
- El `.env` contiene secretos: no lo subas al repositorio ni lo compartas.
- La base de datos no está expuesta fuera de Docker.
- Swagger está apagado por defecto (`SWAGGER_ENABLED=false`). Activalo solo de
  forma temporal.
- El frontend (nginx) aplica cabeceras de seguridad y CSP, limita los intentos de
  login/registro/refresh por IP y oculta la versión del servidor.
- Pensado para **red local**. Si lo vas a publicar en Internet, poné un proxy con
  HTTPS (Caddy, Traefik o nginx con certificados) y mantené Swagger deshabilitado.

## Problemas frecuentes

| Síntoma | Causa / solución |
| --- | --- |
| `port is already allocated` | Otro proceso usa 80 o 5210. Cambiá `WEB_PORT` / `API_PORT` en `.env`. Si ves `QpiqueApi.exe` en 5210, es la API de desarrollo (`dotnet run`): detenela antes de levantar Docker o usá otro `API_PORT`. |
| `qpique.local` no resuelve | Falta la entrada en el archivo `hosts` de esa PC. Ejecutá `scripts/setup-local-domain.ps1` como administrador (en el servidor con `127.0.0.1`, en otras PCs con `-ServerIP <IP-del-servidor>`). |
| La web carga pero la API falla | Ver `docker compose logs -f api`. Si la base tardó en arrancar, el contenedor reintenta por la política `restart`. |
| No entra desde otro dispositivo | Revisar IP, firewall y que el celular esté en la misma red. |
| Cambié `POSTGRES_PASSWORD` y la API no conecta | La contraseña queda fijada al crear el volumen. Volvé al valor anterior, o ejecutá `docker compose down -v` (borra los datos) y volvé a levantar. |
| Quiero empezar de cero | `docker compose down -v` (¡borra base e imágenes!) y volver a `up -d --build`. |
| Cambié código y no se refleja | `docker compose up -d --build`. |
