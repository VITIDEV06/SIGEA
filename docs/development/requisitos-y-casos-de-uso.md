# Requisitos y casos de uso

## 3. Requisitos funcionales

| Id | Requisito | Módulo / evidencia |
|---|---|---|
| **R1** | El sistema autentica a los usuarios con correo y contraseña. Bloquea la cuenta 15 minutos tras 5 intentos fallidos y obliga a cambiar la contraseña temporal. | `CuentaController`, `AuthService` |
| **R2** | El administrador registra, modifica y consulta usuarios (nombre, correo, rol). **Los usuarios no se eliminan**: se dan de baja con el campo `Activo` (1/0). El registro se hace desde el panel, no desde el login. | `UsuariosController`, `UsuarioService` |
| **R3** | El administrador define roles y les asigna permisos por módulo. El menú y el acceso se ajustan al rol. | `RolesController`, `PermisoAttribute` |
| **R4** | Todas las operaciones criptográficas (hash de contraseñas, firma digital e integridad) se implementan detrás de un **único contrato** `ICryptoService`. | `SIGEA.Domain/Contracts/ICryptoService.cs` |
| **R5** | Una sola **clase de conexión** administra la cadena de conexión. Una clase **sanitiza** y otra **valida** todas las entradas. | `ConexionBD`, `Sanitizador`, `Validador` |
| **R6** | CRUD de categorías de evento (conferencia, taller, seminario…) con color e ícono. | `CategoriasController` |
| **R7** | CRUD de ponentes con foto y miniatura (240×240). | `PonentesController` |
| **R8** | CRUD de eventos: título, descripción, categoría, modalidad (presencial, virtual o híbrida), lugar o enlace, fechas, cupo, horas académicas y ponentes. Código automático `EVT-AAAA-NNNN`. | `EventosController`, `EventoService` |
| **R9** | Cada evento tiene una **galería de imágenes**: mínimo 2 para publicarse, miniatura uniforme (480×270) de la imagen principal, y al dar clic se ve la imagen en tamaño razonable (1600×900). | `ImagenService`, vista `Home/Evento` |
| **R10** | Los eventos siguen un ciclo de vida controlado: Borrador → Publicado → En curso → Finalizado, o Cancelado con motivo. | `EventoService.CambiarEstadoAsync` |
| **R11** | El portal público muestra el catálogo con búsqueda y filtros, el detalle de cada evento y la página «¿Por qué SIGEA?». | `HomeController` |
| **R12** | Los participantes se registran solos. La cédula panameña se valida y es única. | `CuentaController.Registro` |
| **R13** | Inscripción en línea con control de cupo, **lista de espera automática (FIFO)**, detección de choques de horario y cancelación. | `InscripcionService` |
| **R14** | El participante descarga su **entrada digital con código QR** (PDF). | `PortalController.EntradaPdf`, `PdfService` |
| **R15** | Recepción registra la asistencia escaneando el QR con la cámara, con un lector USB o escribiendo el código. Al finalizar el evento, los inscritos que no llegaron quedan como «Ausente». | `AsistenciaController`, `checkin.js` |
| **R16** | Se emiten certificados PDF **firmados digitalmente** (RSA-2048/SHA-256) con folio, código QR y huella SHA-256, de forma individual o masiva. Se pueden revocar con un motivo. | `CertificadoService` |
| **R17** | Cualquier persona verifica un certificado en `/verificar/{folio}`. El sistema detecta si la firma es inválida o si los datos de la BD se alteraron después de firmar. | `VerificarController` |
| **R18** | Solo quien asistió puede responder la encuesta de satisfacción. | `PortalController.Encuesta` |
| **R19** | Dashboard con indicadores y 7 gráficos estadísticos (incluye participantes por sexo y por rango de edad). | `DashboardService`, `dashboard.js` |
| **R20** | Reportes con filtros y **paginación**, exportables a **Excel**: participación, inscritos, participantes, estadísticas, encuestas y bitácora. | `ReporteExcelService` |
| **R21** | Bitácora de auditoría con usuario, IP, fecha, valores antes y después en JSON, y **hash encadenado** verificable. | `AuditoriaInterceptor`, `RegistradorAuditoria` |
| **R22** | Control de errores global: se guarda la evidencia en `ErrorLogs` y al usuario solo se le muestra un código de referencia. | `ManejadorErroresMiddleware` |
| **R23** | Respaldo de la base de datos desde el panel (`BACKUP DATABASE` + `RESTORE VERIFYONLY`). | `ConexionBD.RespaldarAsync` |

---

## 4. Requisitos no funcionales

### 4.1 Requisitos de rendimiento

* Las páginas de listado responden en **menos de 1 s** con 10 000 registros, gracias a la paginación en el servidor (`PaginarAsync`, 15 registros por página) y a los índices sobre `Estado`, `FechaInicio`, `Cedula`, `Folio` y `CodigoQR`.
* El check-in responde en **menos de 300 ms** (búsqueda por índice único de `CodigoQR`), así que una fila de 100 personas pasa en pocos minutos.
* Las imágenes se re-codifican a JPEG y se sirven en miniatura (≈30 KB) en los listados. La imagen grande solo se descarga al ver el detalle.
* Las consultas de solo lectura usan `AsNoTracking()` y `AsSplitQuery()` donde hay colecciones múltiples.
* *Rate limiting*: 10 intentos por minuto en el login y 40 peticiones por minuto en las páginas públicas.

### 4.2 Requisitos lógicos de la base de datos

* Motor SQL Server. Modelo relacional en 3FN con 14 tablas ([Base de datos](../technical-reference/base-de-datos.md)).
* Integridad referencial con claves foráneas. `ON DELETE NO ACTION` en las relaciones críticas, para que no se borre historial en cascada; `CASCADE` solo en tablas de detalle (imágenes, permisos y ponentes del evento).
* Restricciones `CHECK`: cupo mayor que 0, `FechaFin ≥ FechaInicio` y calificaciones de la encuesta entre 1 y 5.
* Índices únicos: correo de usuario, cédula, folio, código QR, código de evento, (evento, participante) e (inscripción → certificado).
* Columnas de auditoría en todas las entidades: `FechaCreacion`, `CreadoPorId`, `FechaModificacion` y `ModificadoPorId`.
* Ningún registro de usuarios, eventos o inscripciones se elimina físicamente: se inactiva o cambia de estado.

### 4.3 Restricciones de diseño

* Lenguaje **C#**, aplicación **web** con ASP.NET Core MVC.
* **Arquitectura en capas** (4 proyectos): `Domain` → `Data` → `Business` → `Web`. La capa web nunca accede directo a `DbContext` para reglas de negocio.
* Patrón **MVC** con *Areas* (`Admin`) y *ViewModels/DTOs*. Las entidades nunca se reciben directo de un formulario, para evitar *over-posting*.
* Inyección de dependencias nativa. Los servicios criptográficos se registran como *keyed services* bajo un mismo contrato.
* Sin dependencias de CDN: todas las librerías del cliente se sirven localmente, para que funcione sin internet y cumpla la CSP.
* Ningún JavaScript *inline*: todo el JS está en archivos, lo que exige la política CSP `script-src 'self'`.

### 4.4 Atributos del sistema

| Atributo | Cómo se logra |
|---|---|
| **Seguridad** | OWASP Top 10 ([Seguridad](../technical-reference/seguridad.md)), PBKDF2, firma RSA, anti-CSRF, CSP, *rate limiting*, bloqueo de cuentas y control de acceso por objeto. |
| **Integridad / No repudio** | Certificados firmados con la llave privada de la institución; bitácora con hash encadenado. |
| **Trazabilidad** | Todo INSERT, UPDATE y DELETE se registra automáticamente (interceptor de EF Core) con valores antes y después. |
| **Disponibilidad** | Manejo global de errores (la app nunca muestra una pantalla de excepción), conexión verificable y respaldo desde el panel. |
| **Mantenibilidad** | Capas, SOLID, DRY, servicios pequeños y 65 pruebas automatizadas. |
| **Usabilidad** | Diseño *responsive*, mensajes claros, confirmaciones antes de acciones destructivas e indicadores visuales de estado. |
| **Portabilidad** | .NET multiplataforma; la cadena de conexión está en un único archivo de configuración. |

---

## 5. Modelado funcional: casos de uso

### 5.1 Actores

| Actor | Descripción |
|---|---|
| **Visitante** | Persona sin sesión. Ve el catálogo, se registra y verifica certificados. |
| **Participante** | Estudiante, docente o público registrado. Se inscribe, descarga su entrada y su certificado, y responde encuestas. |
| **Recepción** | Personal que registra la asistencia el día del evento. |
| **Organizador** | Gestiona eventos, ponentes, inscripciones, certificados y reportes. |
| **Administrador** | Control total: usuarios, roles, auditoría, errores y respaldo. |
| **Verificador externo** | Empresa o universidad que valida un certificado (es un Visitante). |

### 5.2 Diagrama de casos de uso

```mermaid
flowchart LR
    V([Visitante])
    P([Participante])
    R([Recepción])
    O([Organizador])
    A([Administrador])

    subgraph SIGEA
      CU1((Consultar catálogo))
      CU2((Registrarse))
      CU3((Verificar certificado))
      CU4((Iniciar sesión))
      CU5((Inscribirse a evento))
      CU6((Descargar entrada QR))
      CU7((Responder encuesta))
      CU8((Descargar certificado))
      CU9((Registrar asistencia QR))
      CU10((Gestionar eventos y galería))
      CU11((Gestionar ponentes y categorías))
      CU12((Emitir / revocar certificados))
      CU13((Generar reportes Excel))
      CU14((Gestionar usuarios y roles))
      CU15((Consultar auditoría y errores))
      CU16((Respaldar base de datos))
    end

    V --- CU1 & CU2 & CU3
    P --- CU4 & CU5 & CU6 & CU7 & CU8
    R --- CU4 & CU9
    O --- CU4 & CU10 & CU11 & CU12 & CU13 & CU9
    A --- CU14 & CU15 & CU16
    A -. hereda .-> O
    P -. hereda .-> V
    CU5 -. «include» .-> CU4
    CU9 -. «include» .-> CU6
    CU8 -. «extend» .-> CU3
```

### 5.3 Descripción textual de los casos de uso principales

#### CU5 — Inscribirse a un evento

| | |
|---|---|
| **Actor principal** | Participante |
| **Precondiciones** | El participante inició sesión. El evento está en estado *Publicado* o *En curso* y no ha terminado. |
| **Postcondición** | Existe una inscripción *Confirmada* o en *Lista de espera* con un código QR único de 48 caracteres. |
| **Flujo principal** | 1. El participante abre el detalle del evento. 2. Pulsa «Inscribirme». 3. El sistema verifica que no esté inscrito y que no tenga otro evento confirmado a la misma hora. 4. Si hay cupo, crea la inscripción *Confirmada* y genera el QR. 5. Muestra el mensaje de éxito y el enlace a la entrada. |
| **Flujo alterno 4a** | El cupo está lleno: la inscripción queda en *Lista de espera*. Si alguien cancela, el primero de la lista pasa a *Confirmada* automáticamente (FIFO). |
| **Excepciones** | E1: ya está inscrito → «Usted ya está inscrito(a)». E2: choque de horario → se indica con qué evento. E3: evento no abierto → mensaje. |

#### CU9 — Registrar asistencia con QR (check-in)

| | |
|---|---|
| **Actor principal** | Recepción (u Organizador) |
| **Precondiciones** | Sesión con permiso del módulo *Asistencia*. El evento es de hoy y está *Publicado* o *En curso*. |
| **Postcondición** | La inscripción pasa a *Asistió* con fecha, hora y usuario que registró. Si es el primer check-in, el evento pasa a *En curso*. |
| **Flujo principal** | 1. Recepción abre «Check-in QR» y activa la cámara. 2. El participante muestra su entrada. 3. El sistema lee el código y lo envía por POST (con token anti-CSRF). 4. Valida el código, el horario (desde 2 h antes) y el estado. 5. Muestra «¡Bienvenido(a), Nombre!» en verde con un sonido de confirmación. |
| **Excepciones** | Código inválido (rojo), ya registró su asistencia (amarillo, con la hora), fuera de horario, inscripción cancelada o en lista de espera. |

#### CU12 — Emitir certificado firmado

| | |
|---|---|
| **Actor principal** | Organizador |
| **Precondiciones** | El evento está *Finalizado* y la inscripción está en *Asistió* sin certificado previo. |
| **Postcondición** | Existe un certificado con folio `SIGEA-AAAA-NNNNNN`, contenido canónico, firma RSA, huella SHA-256 y registro en la bitácora. |
| **Flujo principal** | 1. El organizador pulsa «Emitir certificados» (masivo) o el botón individual. 2. El sistema arma el JSON canónico con los datos del participante y del evento. 3. Lo firma con la llave privada (`ICryptoService` «firma») y calcula la huella (`ICryptoService` «integridad»). 4. Guarda y registra la acción en la auditoría. 5. El PDF incluye un QR que apunta a `/verificar/{folio}`. |

#### CU3 — Verificar certificado

| | |
|---|---|
| **Actor principal** | Visitante / verificador externo |
| **Flujo principal** | 1. Escanea el QR del PDF o escribe el folio. 2. El sistema verifica la firma del contenido guardado. 3. Recalcula el contenido canónico con los datos actuales de la BD y lo compara campo por campo. 4. Muestra el sello **VÁLIDO** (verde). |
| **Flujos alternos** | Firma inválida o datos diferentes → sello **ALTERADO** (rojo) con la lista de diferencias. Revocado → sello **REVOCADO** con el motivo. Folio inexistente → «No encontrado». |

#### CU14 — Gestionar usuarios

| | |
|---|---|
| **Actor principal** | Administrador |
| **Flujo principal** | 1. Lista los usuarios con filtros y paginación. 2. Crea uno nuevo (nombre, correo, rol y contraseña temporal que cumple la política). 3. Edita sus datos. 4. Lo desactiva o reactiva (no se elimina). 5. Restablece su contraseña: se genera una temporal y el usuario debe cambiarla al entrar. |
| **Reglas** | No puede desactivarse a sí mismo. El correo es único. Las contraseñas nunca se muestran ni se guardan en texto plano. |

---

[Índice de la documentación](../README.md) · [README del proyecto](../../README.md)
