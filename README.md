<div align="center">

<img src="docs/assets/banner.jpg" alt="SIGEA · Sistema de Gestión de Eventos Académicos y Certificación Digital" width="100%" />

<br />

<img src="src/SIGEA.Web/wwwroot/assets/branding/nexo-icon.png" alt="NEXO" width="88" />

# SIGEA

### Sistema de Gestión de Eventos Académicos y Certificación Digital

Inscripción con cupos y lista de espera, entradas con código QR, check-in desde el celular<br />
y **certificados PDF con firma digital que cualquiera puede verificar y nadie puede falsificar**.

<br />

[![CI](https://github.com/VITIDEV06/SIGEA/actions/workflows/ci.yml/badge.svg)](https://github.com/VITIDEV06/SIGEA/actions/workflows/ci.yml)
![Versión](https://img.shields.io/badge/versión-1.0.0-0B1A3A)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET_Core-MVC-5C2D91?logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/EF_Core-10-512BD4)
![SQL Server](https://img.shields.io/badge/SQL_Server-2019+-CC2927?logo=microsoftsqlserver&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-listo-2496ED?logo=docker&logoColor=white)
![Pruebas](https://img.shields.io/badge/pruebas-65_aprobadas-2EA44F)

<br />

<a href="https://skillicons.dev">
  <img src="https://skillicons.dev/icons?i=cs,dotnet,bootstrap,html,css,js,docker,githubactions&perline=8" alt="Tecnologías" />
</a>

<br /><br />

[Descripción](#descripción) ·
[Capturas](#capturas) ·
[Funcionalidades](#funcionalidades) ·
[Arquitectura](#arquitectura) ·
[Instalación](#instalación-y-ejecución) ·
[Despliegue](#despliegue) ·
[Seguridad](#seguridad) ·
[Documentación](#documentación) ·
[Autoría](#autoría)

</div>

---

## Descripción

<table>
<tr>
<td width="68%" valign="top">

**El problema.** Los eventos académicos (congresos, talleres, conferencias) suelen gestionarse con formularios sueltos, listas de asistencia en papel y certificados hechos en un editor de texto. Hay sobrecupo, no se sabe con certeza quién asistió y los certificados se pueden **editar y falsificar** sin que nadie lo note.

**El objetivo.** Cubrir el ciclo completo de un evento en un solo sistema web, con reglas de negocio en el servidor y trazabilidad criptográfica: desde la publicación del evento hasta la verificación pública del certificado.

**Alcance.** Catálogo público, registro de participantes, inscripción con cupo y lista de espera, entradas QR, control de asistencia, encuestas, certificados firmados con verificación pública, dashboard, reportes Excel, usuarios y roles, bitácora de auditoría, registro de errores y respaldos.

**Público objetivo.** Universidades, facultades, institutos y comunidades técnicas que organizan eventos con certificación de horas académicas.

</td>
<td width="32%" valign="top" align="center">

<img src="src/SIGEA.Web/wwwroot/assets/branding/nexo-primary.png" alt="NEXO, la mascota de SIGEA" width="200" />

<sub><b>NEXO</b>, el colibrí robótico guardián de los certificados.</sub>

</td>
</tr>
</table>

### Capacidades principales

| | Capacidad | Cómo lo resuelve SIGEA |
|---|---|---|
| **01** | Certificados infalsificables | Firma **RSA-2048 / SHA-256** sobre el contenido canónico. La verificación pública detecta cualquier cambio posterior en la base de datos y muestra exactamente qué campo cambió. |
| **02** | Cupo y lista de espera | Inscripción con control de cupo, lista de espera **FIFO** con promoción automática y detección de choques de horario. |
| **03** | Check-in en segundos | Entrada PDF con QR único (token aleatorio de 192 bits); lectura con la cámara del celular o un lector USB y ventana horaria de validez. |
| **04** | Trazabilidad inmutable | Bitácora automática de cada INSERT/UPDATE/DELETE con valores antes/después, **encadenada por hash** y con verificación de integridad. |
| **05** | Un solo contrato criptográfico | `ICryptoService` con tres implementaciones: PBKDF2 (contraseñas), RSA (firma) y SHA-256 (integridad). |
| **06** | Indicadores y reportes | Dashboard con Chart.js, reportes con filtros y paginación, y exportación a Excel (ClosedXML) con varias hojas. |

---

## Capturas

Capturas reales de la aplicación con los datos de demostración.

<table>
<tr>
<td width="50%"><img src="docs/assets/screenshots/01-inicio.jpg" alt="Página de inicio" /><p align="center"><sub><b>Inicio público</b> · catálogo y buscador</sub></p></td>
<td width="50%"><img src="docs/assets/screenshots/02-login.jpg" alt="Inicio de sesión" /><p align="center"><sub><b>Inicio de sesión</b> · bloqueo tras 5 intentos</sub></p></td>
</tr>
<tr>
<td><img src="docs/assets/screenshots/03-dashboard.jpg" alt="Dashboard" /><p align="center"><sub><b>Dashboard</b> · indicadores y gráficas</sub></p></td>
<td><img src="docs/assets/screenshots/04-eventos.jpg" alt="Gestión de eventos" /><p align="center"><sub><b>Gestión de eventos</b> · filtros, cupo y estados</sub></p></td>
</tr>
<tr>
<td><img src="docs/assets/screenshots/05-evento-detalle.jpg" alt="Detalle del evento" /><p align="center"><sub><b>Detalle del evento</b> · ciclo de vida y galería</sub></p></td>
<td><img src="docs/assets/screenshots/06-registro.jpg" alt="Registro de participantes" /><p align="center"><sub><b>Registro de participantes</b></sub></p></td>
</tr>
<tr>
<td><img src="docs/assets/screenshots/07-checkin.jpg" alt="Check-in con QR" /><p align="center"><sub><b>Control de asistencia</b> · check-in con QR</sub></p></td>
<td><img src="docs/assets/screenshots/08-certificados.jpg" alt="Certificados" /><p align="center"><sub><b>Certificados digitales</b> · emisión y revocación</sub></p></td>
</tr>
<tr>
<td><img src="docs/assets/screenshots/10-verificacion-valido.jpg" alt="Verificación válida" /><p align="center"><sub><b>Verificación pública</b> · certificado válido</sub></p></td>
<td><img src="docs/assets/screenshots/13-verificacion-alterado.jpg" alt="Verificación alterada" /><p align="center"><sub><b>Datos alterados en la BD</b> · detectado</sub></p></td>
</tr>
<tr>
<td><img src="docs/assets/screenshots/09-reportes.jpg" alt="Reportes" /><p align="center"><sub><b>Reportes</b> · paginación y Excel</sub></p></td>
<td><img src="docs/assets/screenshots/11-portal.jpg" alt="Portal del participante" /><p align="center"><sub><b>Portal del participante</b> · entradas y certificados</sub></p></td>
</tr>
</table>

Archivos generados por el sistema: [certificado firmado (PDF)](docs/examples/Certificado_SIGEA-2026-000001.pdf) · [entrada con QR (PDF)](docs/examples/Entrada_QR.pdf) · [reporte de estadísticas (Excel)](docs/examples/Reporte_Estadisticas.xlsx)

---

## Funcionalidades

<table>
<tr>
<td width="50%" valign="top">

#### Público
- Catálogo de eventos con búsqueda y filtros (categoría, modalidad, fecha)
- Detalle del evento con galería, ponentes y cupo disponible
- Registro de participantes
- Verificación de certificados por folio o QR: **VÁLIDO**, **ALTERADO** o **REVOCADO**

#### Portal del participante
- Inscripción con cupo, lista de espera y choque de horario
- Entrada PDF con código QR
- Encuesta de satisfacción tras el evento
- Descarga de certificados propios (control de acceso por objeto)

</td>
<td width="50%" valign="top">

#### Panel administrativo
- **Eventos**: máquina de estados *Borrador → Publicado → En curso → Finalizado / Cancelado*, galería con miniaturas (mínimo 2 imágenes para publicar)
- **Ponentes** con fotografía y **categorías**
- **Inscripciones** y **check-in** con cámara o lector USB
- **Certificados**: emisión individual o masiva y revocación con motivo
- **Dashboard** y **reportes** con exportación a Excel
- **Usuarios** (se activan o desactivan, no se eliminan) y **roles** con permisos por módulo
- **Auditoría** con verificación de integridad, **registro de errores** con referencia y **respaldo** `.bak` con un clic

</td>
</tr>
</table>

| Rol | Acceso |
|---|---|
| Administrador | Todos los módulos |
| Organizador | Dashboard, eventos, ponentes, categorías, inscripciones, asistencia, certificados, participantes y reportes |
| Recepción | Dashboard, asistencia e inscripciones |
| Participante | Portal: inscripciones, entradas, encuestas y certificados |

---

## Arquitectura

Aplicación **ASP.NET Core MVC** organizada en cuatro capas. Cada capa depende solo de la inferior y de abstracciones (inyección de dependencias nativa).

```mermaid
flowchart LR
    U([Navegador]) -->|HTTPS| P[Proxy inverso<br/>Caddy / Nginx]
    P --> W

    subgraph APP [SIGEA]
        direction TB
        W["<b>SIGEA.Web</b><br/>Controladores MVC · Vistas Razor<br/>Middlewares de seguridad y errores"]
        B["<b>SIGEA.Business</b><br/>Servicios y reglas de negocio<br/>Criptografía · PDF · QR · Excel · Imágenes"]
        D["<b>SIGEA.Data</b><br/>ConexionBD · DbContext · Migraciones<br/>Interceptor de auditoría · Repositorio genérico"]
        M["<b>SIGEA.Domain</b><br/>Entidades · Enums · Contratos"]
        W --> B --> D --> M
        B --> M
    end

    D -->|EF Core 10| S[(SQL Server)]
    B -.->|llave RSA| K[/App_Data · privado/]
```

### Flujo principal

```mermaid
flowchart LR
    A[Organizador crea<br/>el evento] --> B[Publica<br/>≥ 2 imágenes]
    B --> C[Participante<br/>se inscribe]
    C -->|cupo lleno| E[Lista de espera FIFO]
    E -->|alguien cancela| C
    C --> F[Entrada PDF<br/>con QR]
    F --> G[Check-in<br/>en la puerta]
    G --> H[Evento finalizado<br/>y encuesta]
    H --> I[Certificado firmado<br/>RSA-2048]
    I --> J{Verificación<br/>pública}
    J -->|sin cambios| K[VÁLIDO]
    J -->|datos modificados| L[ALTERADO]
```

### Estructura del repositorio

```
SIGEA/
├── src/
│   ├── SIGEA.Domain/          Entidades, enums y contratos (ICryptoService, IUsuarioActual)
│   ├── SIGEA.Data/            ConexionBD, SigeaDbContext, Migraciones/, auditoría, repositorio
│   ├── SIGEA.Business/        Servicios, seguridad, validación, PDF/QR/Excel/imágenes, datos iniciales
│   └── SIGEA.Web/             MVC: Controllers/, Areas/Admin/, Views/, Infraestructura/, wwwroot/
│       └── wwwroot/assets/    Identidad visual: branding/ (SIGEA + NEXO) y backgrounds/
├── tests/SIGEA.Tests/         Pruebas xUnit + EF Core InMemory
├── database/                  Script del esquema y script de respaldo/restauración
├── deploy/                    Caddyfile y configuración de Nginx
├── docs/                      Documentación técnica, capturas y ejemplos
├── branding/                  Arte original de la marca y variantes recortadas
├── Dockerfile · docker-compose.yml · .env.example
└── global.json · Directory.Build.props · SIGEA.sln
```

---

## Tecnologías

| Capa | Tecnología | Versión | Uso |
|---|---|---|---|
| Lenguaje y plataforma | C# · .NET | 14 · 10 | Toda la solución |
| Web | ASP.NET Core MVC + Razor | 10 | Presentación, autenticación por cookie, *rate limiting*, health checks |
| Datos | Entity Framework Core (SqlServer) | 10.0.15 | ORM, migraciones e interceptor de auditoría |
| Base de datos | SQL Server / LocalDB | 2019+ | Persistencia |
| PDF | QuestPDF | 2026.9 | Certificados y entradas |
| QR | QRCoder | 1.9 | Códigos QR de entradas y certificados |
| Excel | ClosedXML | 0.105 | Reportes |
| Imágenes | SkiaSharp | 4.157 | Miniaturas y re-codificación segura de imágenes subidas |
| Interfaz | Bootstrap · Bootstrap Icons · Chart.js · html5-qrcode | 5.3 · 1.11 · 4.4 · — | Estilos, iconos, gráficas y lector QR (servidos localmente, sin CDN) |
| Pruebas | xUnit · EF Core InMemory | 2.9 · 10 | Pruebas automatizadas |
| Entrega | Docker · GitHub Actions | — | Imagen de producción e integración continua |

---

## Instalación y ejecución

### Requisitos previos

| Software | Versión |
|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.0 (fijado en `global.json`) |
| SQL Server | LocalDB (incluido con Visual Studio), Express o Developer 2019+ |
| Sistema operativo | Windows 10/11 para LocalDB; Linux o macOS con un SQL Server accesible |

### 1. Clonar

```bash
git clone https://github.com/VITIDEV06/SIGEA.git
cd SIGEA
```

### 2. Configurar SQL Server

Por defecto se usa LocalDB, sin configuración adicional:

```json
"ConnectionStrings": {
  "SigeaDb": "Server=(localdb)\\MSSQLLocalDB;Database=SIGEA;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
}
```

Para otro servidor, **no** edite `appsettings.json` con credenciales: use *user secrets* o variables de entorno.

```bash
dotnet user-secrets set "ConnectionStrings:SigeaDb" "Server=localhost,1433;Database=SIGEA;User Id=sigea;Password=…;TrustServerCertificate=True" --project src/SIGEA.Web
```

### 3. Ejecutar

```bash
dotnet run --project src/SIGEA.Web
```

Abra **http://localhost:5043** (o **https://localhost:7271** con `--launch-profile https`; la cámara del check-in requiere HTTPS o `localhost`).

En el primer arranque SIGEA aplica las **migraciones** (crea la base de datos), genera el par de llaves RSA en `src/SIGEA.Web/App_Data/llaves` (fuera de `wwwroot` y fuera de Git) y carga los datos de demostración.

### Migraciones

Las migraciones viven en `src/SIGEA.Data/Migraciones` y se aplican solas al iniciar. Para trabajar con ellas:

```bash
dotnet tool restore                                                          # instala dotnet-ef (local)
dotnet ef migrations add NombreDelCambio -p src/SIGEA.Data -s src/SIGEA.Web -o Migraciones
dotnet ef migrations script --idempotent -p src/SIGEA.Data -s src/SIGEA.Web # script SQL para un DBA
```

Una base creada por versiones anteriores (sin historial de migraciones) se adopta automáticamente sin tocar sus datos.

### Configuración

| Clave | Por defecto | Descripción |
|---|---|---|
| `ConnectionStrings:SigeaDb` | LocalDB | Cadena de conexión a SQL Server |
| `Sigea:UrlBase` | `https://localhost:7271` | URL pública impresa en el QR de los certificados |
| `Sigea:CargarDatosDemo` | `true` | Crea eventos, participantes y certificados ficticios |
| `Sigea:AdminPasswordInicial` | (vacío) | Sin datos demo: contraseña inicial del administrador; si falta, se genera una aleatoria y se muestra una vez en el log |
| `Sigea:NombreInstitucion` · `Sigea:NombreUnidad` | `Universidad Nexo` | Emisor que aparece en los certificados |
| `Sigea:CarpetaDatos` | `App_Data` | Carpeta privada: llaves RSA y de Data Protection |
| `Sigea:CarpetaRespaldos` | `App_Data/respaldos` | Destino de los `.bak` (debe ser visible para SQL Server) |
| `Sigea:RedirigirHttps` | `true` | Desactívelo cuando un proxy termina TLS |

Plantilla completa: [`appsettings.Example.json`](src/SIGEA.Web/appsettings.Example.json) · variables para Docker: [`.env.example`](.env.example).

### Usuarios de demostración

Contraseña de todos: `Sigea#2026` (solo para entornos locales o de demostración).

| Rol | Correo |
|---|---|
| Administrador | `admin@sigea.local` |
| Organizador | `organizador@sigea.local` |
| Recepción | `recepcion@sigea.local` |
| Participante | `participante@sigea.local` |

Todos los nombres, cédulas e instituciones de los datos de demostración son ficticios.

---

## Despliegue

SIGEA incluye una configuración de producción con **Docker Compose**: SQL Server 2022, la aplicación sobre la imagen oficial de ASP.NET Core 10 (usuario sin privilegios), volúmenes persistentes, *health checks* y HTTPS automático opcional con Caddy.

```bash
cp .env.example .env            # defina MSSQL_SA_PASSWORD, SIGEA_URL_BASE y SIGEA_DOMINIO
docker compose --profile https up -d --build
curl -fsS http://127.0.0.1:8080/health
```

| Endpoint | Comprueba |
|---|---|
| `/health/live` | El proceso responde |
| `/health` | Proceso y conexión con SQL Server |

LocalDB no funciona en Linux ni en contenedores; en producción se usa SQL Server (contenedor, Express o Azure SQL). Guía completa, variables, volúmenes y alternativas (Azure App Service, IIS): [**docs/deployment/despliegue.md**](docs/deployment/despliegue.md).

---

## Seguridad

| OWASP Top 10 | Medida |
|---|---|
| A01 Control de acceso | Políticas por módulo generadas desde la BD, control por objeto y revalidación de la sesión cada 5 minutos |
| A02 Criptografía | PBKDF2-HMAC-SHA256 (210 000 iteraciones), RSA-2048, llaves fuera de `wwwroot`, HSTS |
| A03 Inyección | Consultas parametrizadas (EF Core), `Sanitizador`, CSP sin `unsafe-inline` |
| A05 Configuración | CSP, `X-Frame-Options: DENY`, `nosniff`, `Referrer-Policy`, `Permissions-Policy`, páginas de error sin detalles |
| A07 Autenticación | Bloqueo tras 5 intentos (15 min), *rate limiting* (10/min en login), política de contraseñas, cookies `HttpOnly` + `Secure` + `SameSite` |
| A08 Integridad | Certificados firmados y bitácora encadenada por hash |
| A09 Registro | Auditoría automática y tabla de errores con código de referencia |

Además: anti-CSRF global, validación de imágenes por firma binaria y re-codificación, y llaves de Data Protection persistentes. Detalle en [docs/technical-reference/seguridad.md](docs/technical-reference/seguridad.md).

---

## Base de datos

14 tablas en SQL Server, creadas por migraciones de EF Core: `Usuarios`, `Roles`, `RolPermisos`, `Participantes`, `Categorias`, `Ponentes`, `Eventos`, `EventoImagenes`, `EventoPonentes`, `Inscripciones`, `Encuestas`, `Certificados`, `AuditLogs` y `ErrorLogs`.

- Diagrama E/R y diccionario de datos: [docs/technical-reference/base-de-datos.md](docs/technical-reference/base-de-datos.md)
- Script del esquema: [database/SIGEA_Esquema.sql](database/SIGEA_Esquema.sql)
- Respaldo y restauración: [database/Respaldo_SIGEA.sql](database/Respaldo_SIGEA.sql) o el botón «Generar respaldo» del panel

> Al restaurar un respaldo en otro equipo, copie también `App_Data/llaves`. Sin la llave RSA original, los certificados del respaldo se verán como **ALTERADOS**: es la protección contra falsificación funcionando.

---

## Pruebas

```bash
dotnet test
```

65 pruebas automatizadas (xUnit + EF Core InMemory) que se ejecutan también en GitHub Actions en cada *push*:

| Suite | Cubre |
|---|---|
| `CryptoTests` | PBKDF2 con sal, SHA-256, firma RSA, detección de alteración y persistencia de la llave |
| `ValidacionTests` | Sanitización XSS, correos, cédulas, *path traversal*, política de contraseñas, imágenes disfrazadas |
| `ReglasNegocioTests` | Máquina de estados, galería mínima, cupo, lista de espera FIFO, duplicados, choque de horario, acceso por objeto |
| `CertificadoTests` | Emisión, firma, verificación, alteración en BD y en el contenido firmado, revocación |
| `DashboardTests` | Clasificación de participantes por rango de edad para el dashboard y el reporte de estadísticas |

---

## Documentación

| Documento | Contenido |
|---|---|
| [**Análisis y diseño (PDF)**](docs/analisis-y-diseno/SIGEA_Documentacion_UML.pdf) | Documento completo: requisitos, 30 casos de uso, 26 diagramas UML, diccionario de datos, pruebas y trazabilidad ([diagramas en SVG](docs/analisis-y-diseno/diagramas)) |
| [**Presentación (PDF)**](docs/presentacion/SIGEA_Presentacion.pdf) | 17 diapositivas: problema, capacidades, ciclo del evento, arquitectura, capturas, seguridad, pruebas y despliegue ([versión PowerPoint](docs/presentacion/SIGEA_Presentacion.pptx)) |
| [Arquitectura](docs/architecture/arquitectura.md) | Alcance, capas, diagrama de clases, contrato criptográfico y componentes |
| [Modelo dinámico](docs/architecture/modelo-dinamico.md) | Diagramas de actividad, estados y secuencia |
| [Requisitos y casos de uso](docs/development/requisitos-y-casos-de-uso.md) | Requisitos funcionales y no funcionales, casos de uso |
| [Instalación local](docs/development/instalacion-local.md) | Hardware, software y pasos |
| [Calidad y pruebas](docs/development/calidad-y-pruebas.md) | SOLID, DRY, control de errores y pruebas |
| [Base de datos](docs/technical-reference/base-de-datos.md) | E/R, diccionario de datos, script y respaldos |
| [Seguridad](docs/technical-reference/seguridad.md) | OWASP Top 10 y criptografía |
| [Despliegue](docs/deployment/despliegue.md) | Docker, variables, volúmenes, HTTPS y otras plataformas |

---

## Autoría

<table>
<tr>
<td width="110" align="center">
<a href="https://github.com/VITIDEV06"><img src="https://github.com/VITIDEV06.png?size=200" width="96" alt="Victor Montes" /></a>
</td>
<td>

**Victor Montes**: desarrollador y autor de SIGEA.<br />
Diseño, arquitectura, desarrollo, identidad visual y documentación del sistema.

[![GitHub](https://img.shields.io/badge/GitHub-VITIDEV06-181717?logo=github&logoColor=white)](https://github.com/VITIDEV06)

</td>
</tr>
</table>

## Licencia

Este repositorio todavía no tiene una licencia de código abierto: el código se publica para consulta y portafolio, y todos los derechos están reservados por su autor. QuestPDF se usa bajo su licencia Community, según los términos de [QuestPDF](https://www.questpdf.com/license/).

<div align="center">
<br />
<img src="src/SIGEA.Web/wwwroot/assets/branding/sigea-compact.png" alt="SIGEA" height="48" />
<br />
<sub>SIGEA · © 2026 Victor Montes</sub>
</div>
