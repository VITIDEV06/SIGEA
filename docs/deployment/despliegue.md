# Despliegue en producción

Guía para publicar SIGEA en un servidor y acceder mediante una URL con HTTPS.

## 1. Qué necesita SIGEA en producción

| Necesidad | Detalle |
|---|---|
| Runtime | ASP.NET Core **10** (imagen `mcr.microsoft.com/dotnet/aspnet:10.0`). |
| Base de datos | **SQL Server** 2019 o superior (Express sirve). LocalDB **no** funciona en Linux ni en Docker: es solo para desarrollo en Windows. |
| Datos privados persistentes | `App_Data/llaves` (llave RSA que firma los certificados) y `App_Data/dataprotection` (llaves de cookies y anti-CSRF). Si se pierden, los certificados emitidos dejan de verificarse como válidos y las sesiones se invalidan. |
| Archivos subidos | `wwwroot/uploads` (galerías de eventos y fotos de ponentes). |
| URL pública | `Sigea:UrlBase`: con ella se generan los QR de verificación de los certificados. |
| HTTPS | Lo termina un proxy inverso (Caddy, Nginx o el balanceador del proveedor). La aplicación acepta `X-Forwarded-For` y `X-Forwarded-Proto`. |

## 2. Opción recomendada: Docker Compose

El repositorio trae todo lo necesario:

| Archivo | Para qué |
|---|---|
| [`Dockerfile`](../../Dockerfile) | Imagen en dos etapas (SDK → runtime), usuario sin privilegios, `HEALTHCHECK`. |
| [`docker-compose.yml`](../../docker-compose.yml) | SQL Server 2022 + SIGEA + volúmenes persistentes + Caddy opcional. |
| [`.env.example`](../../.env.example) | Variables a definir (copiar a `.env`, que Git ignora). |
| [`deploy/Caddyfile`](../../deploy/Caddyfile) | HTTPS automático con Let's Encrypt. |
| [`deploy/nginx-sigea.conf`](../../deploy/nginx-sigea.conf) | Alternativa con Nginx en el host. |

### Requisitos del servidor

* Linux **x64** (la imagen oficial de SQL Server no existe para ARM), 2 vCPU y **4 GB de RAM** como mínimo (SQL Server necesita 2 GB).
* Docker Engine 24+ con el plugin Compose.
* Un dominio con un registro DNS `A` apuntando al servidor y los puertos 80 y 443 abiertos (solo para HTTPS).

### Pasos

```bash
git clone https://github.com/VITIDEV06/SIGEA.git
cd SIGEA
cp .env.example .env
nano .env                      # cambie MSSQL_SA_PASSWORD, SIGEA_URL_BASE y SIGEA_DOMINIO

# Solo HTTP en 127.0.0.1:8080 (para probar o si ya tiene un proxy propio)
docker compose up -d --build

# Con HTTPS automático (Caddy en los puertos 80/443)
docker compose --profile https up -d --build
```

En el primer arranque SIGEA aplica las **migraciones** de Entity Framework Core (crea la base de datos `SIGEA`), genera el par de llaves RSA y crea los roles y el usuario administrador. Con `SIGEA_DATOS_DEMO=true` carga además eventos, participantes y certificados ficticios.

> **Acceso inicial.** Sin datos demo se crea un único usuario, `admin@sigea.local`, con la contraseña de `SIGEA_ADMIN_PASSWORD` o, si se deja vacía, con una contraseña aleatoria que aparece una sola vez en `docker compose logs sigea`. Al ingresar, el sistema obliga a cambiarla. Con `SIGEA_DATOS_DEMO=true` se crean los usuarios demo con la contraseña **pública** `Sigea#2026`: úselo solo para demostraciones.

### Variables de configuración

ASP.NET Core lee la configuración desde `appsettings.json` y la sobrescribe con variables de entorno (`:` se escribe `__`). Plantilla con todos los valores: [`appsettings.Example.json`](../../src/SIGEA.Web/appsettings.Example.json).

| Variable | Ejemplo | Descripción |
|---|---|---|
| `ConnectionStrings__SigeaDb` | `Server=sqlserver,1433;Database=SIGEA;User Id=…;Password=…;Encrypt=True;TrustServerCertificate=True` | Cadena de conexión. **Nunca** se escribe en archivos versionados. |
| `Sigea__UrlBase` | `https://sigea.ejemplo.com` | URL pública que se imprime en el QR de cada certificado. |
| `Sigea__CargarDatosDemo` | `false` | `true` solo para demostraciones. |
| `Sigea__AdminPasswordInicial` | (vacío) | Contraseña inicial del administrador cuando no hay datos demo. Vacío = aleatoria mostrada en el log. |
| `Sigea__NombreInstitucion` / `Sigea__NombreUnidad` | `Universidad Nexo` | Emisor que aparece en los certificados. |
| `Sigea__CarpetaDatos` | `/app/App_Data` | Carpeta privada (llaves). Ya definida en la imagen. |
| `Sigea__CarpetaRespaldos` | `/var/opt/sigea/respaldos` | Carpeta compartida entre SQL Server y SIGEA para el botón «Generar respaldo». |
| `Sigea__RedirigirHttps` | `false` | La imagen la desactiva porque el proxy termina TLS. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` | Confía en `X-Forwarded-*` (IP real para el *rate limiting* y la bitácora). |

### Volúmenes

| Volumen | Contenido | ¿Respaldar? |
|---|---|---|
| `sqldata` | Archivos de SQL Server | Sí (o use los `.bak`) |
| `appdata` | Llave RSA de firma y llaves de Data Protection | **Sí, y en lugar seguro**: sin la llave RSA los certificados emitidos se verán como ALTERADOS |
| `uploads` | Imágenes de eventos y ponentes | Sí |
| `respaldos` | `.bak` generados desde el panel | Copiar fuera del servidor |

### Verificación

```bash
docker compose ps                         # sqlserver y sigea en estado "healthy"
curl -fsS http://127.0.0.1:8080/health    # "Healthy" = proceso + SQL Server
docker compose logs -f sigea
```

| Endpoint | Qué comprueba |
|---|---|
| `/health/live` | El proceso responde (lo usa el `HEALTHCHECK` del contenedor). |
| `/health` | Proceso y conexión con SQL Server (sin exponer detalles del error). |

### Actualizar

```bash
git pull
docker compose up -d --build     # las migraciones nuevas se aplican solas al arrancar
```

Para revisar el SQL antes de aplicarlo en un servidor administrado por un DBA:

```bash
dotnet tool restore
dotnet ef migrations script --idempotent -p src/SIGEA.Data -s src/SIGEA.Web -o migraciones.sql
```

## 3. Seguridad en producción

* La aplicación publica el puerto solo en `127.0.0.1`: el acceso desde Internet pasa por el proxy HTTPS.
* Use un usuario de SQL Server propio para la aplicación en lugar de `sa` (permisos `db_owner` sobre `SIGEA` mientras se usen migraciones automáticas).
* `AllowedHosts` puede limitarse al dominio: `AllowedHosts=sigea.ejemplo.com`.
* En Linux las llaves de Data Protection se guardan sin cifrar dentro del volumen `appdata`: restrinja el acceso al servidor y a sus copias.
* HSTS se activa automáticamente fuera de `Development`.

## 4. Otras plataformas

| Plataforma | Cómo |
|---|---|
| **Azure App Service (Linux) + Azure SQL** | Publique la imagen en un registro de contenedores o use `dotnet publish`. Defina las mismas variables en *Configuración*. Monte Azure Files en `/app/App_Data` y `/app/wwwroot/uploads`. El botón de respaldo `.bak` no aplica en Azure SQL (use las copias automáticas del servicio). |
| **Windows Server + IIS** | Instale el *Hosting Bundle* de .NET 10, publique con `dotnet publish -c Release` y use SQL Server Express (no LocalDB). Las llaves de Data Protection se protegen con DPAPI automáticamente. |

### Dokploy (VPS propio, por ejemplo Contabo)

Dokploy ya trae su propio proxy (Traefik) en los puertos 80/443, así que **no** se usa el perfil `https` de Caddy.

1. Servidor Linux **x64** con al menos 4 GB de RAM (SQL Server necesita 2 GB por sí solo) y Dokploy instalado.
2. Registro DNS tipo `A` del dominio (p. ej. `sigea.ejemplo.com`) apuntando a la IP del servidor.
3. En Dokploy: *Create Service* → **Compose**, tipo *Docker Compose*. Origen: el repositorio de GitHub, rama `main`, archivo `docker-compose.yml`.
4. Pestaña **Environment**: pegue las variables de [`.env.example`](../../.env.example) con valores reales. Como mínimo `MSSQL_SA_PASSWORD` (clave fuerte), `SIGEA_URL_BASE=https://sigea.ejemplo.com` y `SIGEA_ADMIN_PASSWORD`. No defina `SIGEA_DOMINIO` (es solo para Caddy).
5. Pestaña **Domains**: servicio `sigea`, host `sigea.ejemplo.com`, puerto **8080**, HTTPS activado con Let's Encrypt.
6. **Deploy**. La primera vez tarda varios minutos (descarga SQL Server y compila la imagen). En los logs del servicio `sigea` debe aparecer la aplicación escuchando en el puerto 8080.
7. Verifique `https://sigea.ejemplo.com/health` (debe responder `Healthy`) e ingrese con `admin@sigea.local` y la contraseña inicial; se pedirá cambiarla.

Los volúmenes con nombre (`sqldata`, `appdata`, `uploads`, `respaldos`) conservan los datos entre despliegues. Respáldelos periódicamente, en especial `appdata` (llaves de firma de los certificados) y `sqldata`.

## 5. Estado del despliegue

El proyecto no tiene todavía un servidor ni un dominio asignados. El `Dockerfile` y el `docker-compose.yml` están preparados y la imagen se compila en GitHub Actions ([`.github/workflows/ci.yml`](../../.github/workflows/ci.yml)). Para publicarlo hace falta:

1. Un servidor Linux x64 (VPS) con Docker.
2. Un dominio apuntando a ese servidor.
3. Definir `.env` y ejecutar `docker compose --profile https up -d --build`.

---

[Índice de la documentación](../README.md) · [README del proyecto](../../README.md)
