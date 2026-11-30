# Calidad: SOLID, DRY, control de errores y pruebas

## 10. Principios SOLID y DRY

| Principio | Aplicación concreta |
|---|---|
| **S — Responsabilidad única** | Cada servicio tiene un solo motivo de cambio: `InscripcionService` (inscripciones), `CertificadoService` (certificados), `PdfService` (solo dibuja PDF), `QrService`, `ImagenService` y `ReporteExcelService`. `ConexionBD` solo maneja la conexión. |
| **O — Abierto/cerrado** | Se agrega un algoritmo criptográfico nuevo sin tocar el negocio (nueva implementación de `ICryptoService`). Se agrega una tabla auditada sin escribir código (el interceptor audita toda entidad). |
| **L — Sustitución de Liskov** | Las tres implementaciones de `ICryptoService` se usan indistintamente a través del contrato; las pruebas reemplazan `IAuditoriaService` por un doble (`AuditoriaFalsa`). |
| **I — Segregación de interfaces** | Interfaces pequeñas por servicio (`IEventoService`, `IQrService`, `IPdfService`, `IUsuarioActual`…) en lugar de un «servicio dios». |
| **D — Inversión de dependencias** | Los controladores y servicios dependen de abstracciones inyectadas (constructores primarios + DI nativa). La capa Data depende de `IUsuarioActual` (definido en Domain), no de `HttpContext`. |

| DRY | Dónde |
|---|---|
| Repositorio genérico `IRepositorio<T>` + `PaginarAsync` | Toda paginación del sistema usa la misma extensión y el mismo parcial `_Paginacion.cshtml`. |
| `EntidadBase` | Campos de auditoría heredados por todas las entidades. |
| `BaseController` | `Exito()`, `Error()`, `Mostrar(Resultado)`, `Excel()`: mensajes y descargas uniformes. |
| `Resultado` / `Resultado<T>` | Un solo patrón de respuesta del negocio a la presentación. |
| `UI` helpers y `site.js` con atributos `data-*` | Badges, íconos, fechas, confirmaciones y vistas previas reutilizados en todas las vistas. |
| `Sanitizador` / `Validador` | Una sola implementación de limpieza y validación para todo el sistema. |

---

## 11. Control de errores y evidencias

1. **Middleware global** `ManejadorErroresMiddleware`: captura cualquier excepción no controlada y la guarda en `ErrorLogs` (tipo, mensaje, *stack trace*, ruta, método, usuario e IP) con una **referencia de 8 caracteres**. Al usuario solo le muestra «Ocurrió un error (ref. XXXXXXXX)».
2. **Try/catch específicos** donde hay recuperación posible: login (conteo de intentos), carga de imágenes, firma y verificación (JSON manipulado), conexión a la BD (`ProbarAsync`) y respaldo.
3. **Errores de validación**: DataAnnotations en el cliente y en el servidor, más `Validador.ValidarModelo`.
4. **Páginas de estado** 400/403/404/429/500 con diseño propio (`UseStatusCodePagesWithReExecute`).
5. **Evidencia consultable**: Panel → Auditoría → Errores (búsqueda, detalle, *stack trace*) y el botón «Generar error de prueba» para demostrar el mecanismo en vivo.

---

## 12. Pruebas

`tests/SIGEA.Tests` contiene **65 pruebas automatizadas** (xUnit + EF Core InMemory):

| Archivo | Qué prueba |
|---|---|
| `CryptoTests` | PBKDF2 con sal aleatoria y verificación; SHA-256 determinista; firma RSA, detección de alteración y persistencia de la llave. |
| `ValidacionTests` | Sanitización XSS, formato de nombres y correos, *path traversal*, cédulas panameñas, política de contraseñas e imágenes disfrazadas (*magic bytes*). |
| `ReglasNegocioTests` | Máquina de estados, mínimo 2 imágenes para publicar, ausentes al finalizar, cupo y lista de espera FIFO, duplicados, choque de horario, eventos del día para el check-in y control de acceso por objeto. |
| `CertificadoTests` | Emisión con folio, firma y huella; verificación válida; detección de datos alterados en la BD y de contenido firmado manipulado; revocación; folio inexistente. |
| `DashboardTests` | Clasificación por rango de edad (incluido el día exacto del cumpleaños), fecha nula o futura y cobertura de todos los rangos del gráfico. |

```powershell
dotnet test
```

Además, se verificó manualmente de punta a punta: las 40 rutas del panel y el portal responden 200, el check-in (lectura válida, duplicada, fuera de horario e inválida), los PDF de certificado y entrada, y la detección de alteración modificando la BD directamente con `UPDATE`.

---

[Índice de la documentación](../README.md) · [README del proyecto](../../README.md)
