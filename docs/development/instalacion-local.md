# Instalación local

## 2. Requisitos de instalación

### 2.1 Requisitos de hardware

| Componente | Mínimo | Recomendado |
|---|---|---|
| Procesador | 2 núcleos x64, 2 GHz | 4 núcleos o más |
| Memoria RAM | 4 GB | 8 GB |
| Disco | 2 GB libres (SDK + BD + imágenes) | SSD con 5 GB libres |
| Red | Opcional (todo funciona en `localhost`) | Internet para clonar el repositorio |
| Cámara | Opcional | Webcam o celular para el check-in con QR |

### 2.2 Requisitos de software

| Software | Versión | Uso |
|---|---|---|
| Windows 10/11, Linux o macOS | 64 bits | Sistema operativo |
| .NET SDK | **10.0** o superior | Compilar y ejecutar |
| SQL Server **LocalDB**, Express o Developer | 2019 o superior | Base de datos |
| Navegador | Chrome, Edge o Firefox actualizados | Cliente |
| Visual Studio 2026 / VS Code / Rider | Opcional | Desarrollo |
| SQL Server Management Studio / `sqlcmd` | Opcional | Administrar la BD y restaurar el `.bak` |

Paquetes NuGet principales (se descargan solos con `dotnet restore`):

| Paquete | Licencia | Para qué |
|---|---|---|
| Microsoft.EntityFrameworkCore.SqlServer 10 | MIT | ORM / acceso a datos |
| QuestPDF | Licencia Community de QuestPDF | Certificados y entradas en PDF |
| QRCoder | MIT | Códigos QR |
| ClosedXML | MIT | Reportes en Excel |
| SkiaSharp | MIT | Miniaturas y recompresión de imágenes |
| xUnit + EF InMemory | Apache 2 / MIT | Pruebas unitarias |

Librerías del lado del cliente (incluidas en `wwwroot/lib`, sin CDN): Bootstrap 5, Bootstrap Icons, Chart.js, html5-qrcode y jQuery Validation.

### 2.3 Pasos generales para la instalación

```powershell
# 1. Clonar el repositorio
git clone https://github.com/VITIDEV06/SIGEA
cd SIGEA

# 2. (Opcional) revisar la cadena de conexión en src/SIGEA.Web/appsettings.json
#    "SigeaDb": "Server=(localdb)\\MSSQLLocalDB;Database=SIGEA;Trusted_Connection=True;..."

# 3. Ejecutar (crea la base de datos, las llaves RSA y los datos de demostración)
dotnet run --project src/SIGEA.Web

# 4. Abrir http://localhost:5043  (o https://localhost:7271 con el perfil https)
```

Opcionalmente, se puede restaurar un respaldo `.bak` ([Base de datos, 8.4](../technical-reference/base-de-datos.md#84-respaldo-y-restauración)) o crear el esquema vacío con `database/SIGEA_Esquema.sql`.

---

[Índice de la documentación](../README.md) · [README del proyecto](../../README.md)
