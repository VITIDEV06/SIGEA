# Base de datos

## 8. Base de datos

### 8.1 Diagrama Entidad/Relación

```mermaid
erDiagram
    Roles ||--o{ RolPermisos : "tiene"
    Roles ||--o{ Usuarios : "asigna"
    Usuarios ||--o| Participantes : "cuenta de"
    Categorias ||--o{ Eventos : "clasifica"
    Eventos ||--o{ EventoImagenes : "galería"
    Eventos ||--o{ EventoPonentes : "tiene"
    Ponentes ||--o{ EventoPonentes : "participa"
    Eventos ||--o{ Inscripciones : "recibe"
    Participantes ||--o{ Inscripciones : "realiza"
    Usuarios |o--o{ Inscripciones : "registra check-in"
    Inscripciones ||--o| Certificados : "genera"
    Usuarios ||--o{ Certificados : "emite"
    Inscripciones ||--o| Encuestas : "responde"

    Roles {
        int Id PK
        nvarchar Nombre UK
        bit EsSistema
        bit EsParticipante
        bit Activo
    }
    RolPermisos {
        int Id PK
        int RolId FK
        int Modulo
    }
    Usuarios {
        int Id PK
        nvarchar Correo UK
        nvarchar PasswordHash
        int RolId FK
        bit Activo
        int IntentosFallidos
        datetime2 BloqueadoHasta
    }
    Participantes {
        int Id PK
        int UsuarioId FK
        nvarchar Cedula UK
        nvarchar Nombre
        nvarchar Apellido
        int Tipo
        int Sexo
    }
    Categorias {
        int Id PK
        nvarchar Nombre UK
        nvarchar Color
        nvarchar Icono
        bit Activo
    }
    Ponentes {
        int Id PK
        nvarchar Nombre
        nvarchar Apellido
        nvarchar Correo
        nvarchar FotoRuta
        bit Activo
    }
    Eventos {
        int Id PK
        nvarchar Codigo UK
        nvarchar Titulo
        int CategoriaId FK
        int Modalidad
        datetime2 FechaInicio
        datetime2 FechaFin
        int Cupo
        int Estado
    }
    EventoImagenes {
        int Id PK
        int EventoId FK
        nvarchar Ruta
        nvarchar ThumbRuta
        bit EsPrincipal
    }
    EventoPonentes {
        int EventoId PK
        int PonenteId PK
    }
    Inscripciones {
        int Id PK
        int EventoId FK
        int ParticipanteId FK
        int Estado
        nvarchar CodigoQR UK
        datetime2 FechaCheckIn
    }
    Certificados {
        int Id PK
        int InscripcionId FK
        nvarchar Folio UK
        nvarchar ContenidoFirmado
        nvarchar Firma
        nvarchar Huella
        bit Revocado
    }
    Encuestas {
        int Id PK
        int InscripcionId FK
        int CalificacionContenido
        int CalificacionPonentes
        int CalificacionOrganizacion
    }
    AuditLogs {
        bigint Id PK
        nvarchar Tabla
        nvarchar Accion
        nvarchar ValoresAnteriores
        nvarchar ValoresNuevos
        nvarchar HashAnterior
        nvarchar Hash
    }
    ErrorLogs {
        bigint Id PK
        nvarchar Referencia
        nvarchar Tipo
        nvarchar Mensaje
        nvarchar StackTrace
    }
```

`AuditLogs` y `ErrorLogs` no tienen claves foráneas **a propósito**: la evidencia debe conservarse aunque el registro original cambie.

### 8.2 Diccionario de datos

#### AuditLogs

Bitácora de auditoría inmutable (hash encadenado).

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `bigint IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| Tabla | `nvarchar(60)` | No |  | Tabla afectada |
| RegistroId | `nvarchar(40)` | Sí |  | Id del registro afectado |
| Accion | `nvarchar(20)` | No |  | INSERT, UPDATE, DELETE, LOGIN, CHECKIN, EMITIR, REVOCAR, RESPALDO… |
| UsuarioId | `int` | Sí |  | FK → Usuarios |
| UsuarioNombre | `nvarchar(150)` | Sí |  | Nombre del usuario (copia histórica) |
| Fecha | `datetime2` | No |  | Fecha y hora del registro |
| Ip | `nvarchar(45)` | Sí |  | Dirección IP de origen |
| ValoresAnteriores | `nvarchar(max)` | Sí |  | JSON con los valores antes del cambio |
| ValoresNuevos | `nvarchar(max)` | Sí |  | JSON con los valores después del cambio |
| HashAnterior | `nvarchar(64)` | No |  | Hash del registro anterior (cadena) |
| Hash | `nvarchar(64)` | No |  | SHA-256(contenido + HashAnterior) |

#### Categorias

Tipos de evento (conferencia, taller, seminario…).

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| Nombre | `nvarchar(60)` | No | UK | Nombre |
| Descripcion | `nvarchar(250)` | Sí |  | Descripción |
| Color | `nvarchar(7)` | No |  | Color hexadecimal #RRGGBB |
| Icono | `nvarchar(40)` | No |  | Clase de Bootstrap Icons |
| Activo | `bit` | No |  | 1 = activo, 0 = dado de baja (no se elimina) |
| FechaCreacion | `datetime2` | No |  | Fecha y hora de creación del registro |
| CreadoPorId | `int` | Sí |  | Usuario que creó el registro |
| FechaModificacion | `datetime2` | Sí |  | Fecha de la última modificación |
| ModificadoPorId | `int` | Sí |  | Usuario que hizo la última modificación |

#### ErrorLogs

Evidencia de errores no controlados.

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `bigint IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| Referencia | `nvarchar(12)` | No |  | Código mostrado al usuario (8 caracteres) |
| Fecha | `datetime2` | No |  | Fecha y hora del registro |
| Tipo | `nvarchar(200)` | No |  | Tipo de participante (Estudiante, Docente, …) / tipo de excepción en ErrorLogs |
| Mensaje | `nvarchar(2000)` | No |  | Mensaje de la excepción |
| StackTrace | `nvarchar(max)` | Sí |  | Traza completa de la pila |
| Ruta | `nvarchar(400)` | Sí |  | Ruta de la imagen grande (1600×900) / ruta HTTP del error |
| Metodo | `nvarchar(10)` | Sí |  | Método HTTP |
| Usuario | `nvarchar(150)` | Sí |  | Usuario que estaba en sesión |
| Ip | `nvarchar(45)` | Sí |  | Dirección IP de origen |

#### Ponentes

Expositores de los eventos, con foto.

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| Nombre | `nvarchar(60)` | No |  | Nombre |
| Apellido | `nvarchar(60)` | No |  | Apellido |
| Correo | `nvarchar(150)` | Sí |  | Correo electrónico (único en Usuarios) |
| Especialidad | `nvarchar(100)` | Sí |  | Área de especialidad |
| Institucion | `nvarchar(120)` | Sí |  | Institución de procedencia |
| Biografia | `nvarchar(1500)` | Sí |  | Reseña del ponente |
| FotoRuta | `nvarchar(260)` | Sí |  | Ruta de la foto (800 px) |
| FotoThumbRuta | `nvarchar(260)` | Sí |  | Ruta de la miniatura (240 px) |
| Activo | `bit` | No |  | 1 = activo, 0 = dado de baja (no se elimina) |
| FechaCreacion | `datetime2` | No |  | Fecha y hora de creación del registro |
| CreadoPorId | `int` | Sí |  | Usuario que creó el registro |
| FechaModificacion | `datetime2` | Sí |  | Fecha de la última modificación |
| ModificadoPorId | `int` | Sí |  | Usuario que hizo la última modificación |

#### Roles

Perfiles de acceso del sistema.

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| Nombre | `nvarchar(50)` | No | UK | Nombre |
| Descripcion | `nvarchar(250)` | Sí |  | Descripción |
| EsSistema | `bit` | No |  | Rol del sistema (no se puede desactivar) |
| EsParticipante | `bit` | No |  | Rol asignado a participantes del portal |
| Activo | `bit` | No |  | 1 = activo, 0 = dado de baja (no se elimina) |
| FechaCreacion | `datetime2` | No |  | Fecha y hora de creación del registro |
| CreadoPorId | `int` | Sí |  | Usuario que creó el registro |
| FechaModificacion | `datetime2` | Sí |  | Fecha de la última modificación |
| ModificadoPorId | `int` | Sí |  | Usuario que hizo la última modificación |

#### Eventos

Eventos académicos y su ciclo de vida.

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| Codigo | `nvarchar(20)` | No | UK | Código único EVT-AAAA-NNNN |
| Titulo | `nvarchar(150)` | No |  | Título del evento |
| Descripcion | `nvarchar(4000)` | No |  | Descripción |
| CategoriaId | `int` | No | FK → Categorias | FK → Categorias |
| Modalidad | `int` | No |  | 1 Presencial, 2 Virtual, 3 Híbrido |
| Lugar | `nvarchar(150)` | Sí |  | Lugar físico |
| EnlaceVirtual | `nvarchar(300)` | Sí |  | URL de la sala virtual |
| FechaInicio | `datetime2` | No |  | Inicio del evento |
| FechaFin | `datetime2` | No |  | Fin del evento (≥ FechaInicio) |
| HorasAcademicas | `int` | No |  | Horas que acredita el certificado |
| Cupo | `int` | No |  | Cupo máximo (> 0) |
| Estado | `int` | No |  | Estado (enum EstadoEvento / EstadoInscripcion) |
| MotivoCancelacion | `nvarchar(500)` | Sí |  | Motivo obligatorio al cancelar |
| FechaCreacion | `datetime2` | No |  | Fecha y hora de creación del registro |
| CreadoPorId | `int` | Sí |  | Usuario que creó el registro |
| FechaModificacion | `datetime2` | Sí |  | Fecha de la última modificación |
| ModificadoPorId | `int` | Sí |  | Usuario que hizo la última modificación |

> Restricción `CK_Eventos_Cupo`: `[Cupo] > 0`

> Restricción `CK_Eventos_Fechas`: `[FechaFin] >= [FechaInicio]`

#### RolPermisos

Módulos que puede usar cada rol (permisos).

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| RolId | `int` | No | FK → Roles | FK → Roles |
| Modulo | `int` | No |  | Módulo permitido (enum Modulo: 1 Dashboard … 12 Participantes) |

#### Usuarios

Cuentas de acceso (personal y participantes). Nunca se eliminan: Activo = 0.

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| NombreCompleto | `nvarchar(120)` | No |  | Nombre completo del usuario |
| Correo | `nvarchar(150)` | No | UK | Correo electrónico (único en Usuarios) |
| PasswordHash | `nvarchar(300)` | No |  | Hash PBKDF2$iteraciones$sal$hash (nunca texto plano) |
| RolId | `int` | No | FK → Roles | FK → Roles |
| Activo | `bit` | No |  | 1 = activo, 0 = dado de baja (no se elimina) |
| IntentosFallidos | `int` | No |  | Intentos de login fallidos consecutivos |
| BloqueadoHasta | `datetime2` | Sí |  | Fin del bloqueo temporal (5 intentos → 15 min) |
| UltimoAcceso | `datetime2` | Sí |  | Último inicio de sesión exitoso |
| DebeCambiarPassword | `bit` | No |  | Obliga a cambiar la contraseña temporal |
| FechaCreacion | `datetime2` | No |  | Fecha y hora de creación del registro |
| CreadoPorId | `int` | Sí |  | Usuario que creó el registro |
| FechaModificacion | `datetime2` | Sí |  | Fecha de la última modificación |
| ModificadoPorId | `int` | Sí |  | Usuario que hizo la última modificación |

#### EventoImagenes

Galería de imágenes de cada evento (original + miniatura).

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| EventoId | `int` | No | FK → Eventos | FK → Eventos |
| Ruta | `nvarchar(260)` | No |  | Ruta de la imagen grande (1600×900) / ruta HTTP del error |
| ThumbRuta | `nvarchar(260)` | No |  | Ruta de la miniatura (480×270) |
| EsPrincipal | `bit` | No |  | Imagen principal del evento |
| Orden | `int` | No |  | Orden en la galería |

#### EventoPonentes

Relación muchos a muchos entre eventos y ponentes.

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| EventoId | `int` | No | PK FK → Eventos | FK → Eventos |
| PonenteId | `int` | No | PK FK → Ponentes | FK → Ponentes |
| Tema | `nvarchar(150)` | Sí |  | Tema o título de la ponencia en este evento |

#### Participantes

Datos personales de quienes se inscriben a eventos.

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| UsuarioId | `int` | No | FK → Usuarios UK | FK → Usuarios |
| Cedula | `nvarchar(20)` | No | UK | Cédula panameña o pasaporte (único) |
| Nombre | `nvarchar(60)` | No |  | Nombre |
| Apellido | `nvarchar(60)` | No |  | Apellido |
| Sexo | `int` | No |  | Enum Sexo |
| FechaNacimiento | `datetime2` | Sí |  | Fecha de nacimiento |
| Telefono | `nvarchar(20)` | Sí |  | Teléfono |
| Institucion | `nvarchar(120)` | Sí |  | Institución de procedencia |
| Tipo | `int` | No |  | Tipo de participante (Estudiante, Docente, …) / tipo de excepción en ErrorLogs |
| FechaCreacion | `datetime2` | No |  | Fecha y hora de creación del registro |
| CreadoPorId | `int` | Sí |  | Usuario que creó el registro |
| FechaModificacion | `datetime2` | Sí |  | Fecha de la última modificación |
| ModificadoPorId | `int` | Sí |  | Usuario que hizo la última modificación |

#### Inscripciones

Inscripción de un participante a un evento; contiene el token del QR y el check-in.

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| EventoId | `int` | No | FK → Eventos | FK → Eventos |
| ParticipanteId | `int` | No | FK → Participantes | FK → Participantes |
| Estado | `int` | No |  | Estado (enum EstadoEvento / EstadoInscripcion) |
| CodigoQR | `nvarchar(64)` | No | UK | Token aleatorio de 48 hex (192 bits) del QR, único |
| IpRegistro | `nvarchar(45)` | Sí |  | IP desde la que se inscribió |
| FechaCheckIn | `datetime2` | Sí |  | Fecha y hora del check-in |
| CheckInPorId | `int` | Sí | FK → Usuarios | FK → Usuarios (quien registró la asistencia) |
| FechaCancelacion | `datetime2` | Sí |  | Fecha de cancelación |
| FechaCreacion | `datetime2` | No |  | Fecha y hora de creación del registro |
| CreadoPorId | `int` | Sí |  | Usuario que creó el registro |
| FechaModificacion | `datetime2` | Sí |  | Fecha de la última modificación |
| ModificadoPorId | `int` | Sí |  | Usuario que hizo la última modificación |

#### Certificados

Certificados firmados digitalmente (no repudio).

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| InscripcionId | `int` | No | FK → Inscripciones UK | FK → Inscripciones (único: 1 certificado/encuesta por inscripción) |
| Folio | `nvarchar(30)` | No | UK | Folio público SIGEA-AAAA-NNNNNN (único) |
| FechaEmision | `datetime2` | No |  | Fecha de emisión |
| ContenidoFirmado | `nvarchar(max)` | No |  | JSON canónico que se firmó |
| Firma | `nvarchar(max)` | No |  | Firma RSA-SHA256 en Base64 |
| AlgoritmoFirma | `nvarchar(40)` | No |  | Algoritmo usado (RSA-2048/SHA-256) |
| Huella | `nvarchar(64)` | No |  | SHA-256 del contenido (impreso en el PDF) |
| EmitidoPorId | `int` | No | FK → Usuarios | FK → Usuarios (emisor) |
| Revocado | `bit` | No |  | 1 = certificado anulado |
| MotivoRevocacion | `nvarchar(300)` | Sí |  | Motivo de la revocación |

#### Encuestas

Encuesta de satisfacción respondida por un asistente.

| Columna | Tipo | Nulo | Clave | Descripción |
|---|---|---|---|---|
| Id | `int IDENTITY` | No | PK | Identificador único (PK, autoincremental) |
| InscripcionId | `int` | No | FK → Inscripciones UK | FK → Inscripciones (único: 1 certificado/encuesta por inscripción) |
| CalificacionContenido | `int` | No |  | 1 a 5 |
| CalificacionPonentes | `int` | No |  | 1 a 5 |
| CalificacionOrganizacion | `int` | No |  | 1 a 5 |
| Satisfaccion | `int` | No |  | Nivel de satisfacción general (enum) |
| Recomendaria | `bit` | No |  | ¿Recomendaría el evento? |
| Comentario | `nvarchar(1000)` | Sí |  | Comentario libre |
| TemaSugerido | `nvarchar(200)` | Sí |  | Tema sugerido para futuros eventos |
| Fecha | `datetime2` | No |  | Fecha y hora del registro |

> Restricción `CK_Encuestas_Rango`: `[CalificacionContenido] BETWEEN 1 AND 5 AND [CalificacionPonentes] BETWEEN 1 AND 5 AND [CalificacionOrganizacion] BETWEEN 1 AND 5`

### 8.3 Script de la base de datos

* `database/SIGEA_Esquema.sql`: script completo de creación (tablas, PK, FK, CHECK e índices), generado desde el modelo con `dotnet run --project src/SIGEA.Web -- --exportar-sql database/SIGEA_Esquema.sql`.
* La aplicación también crea la base automáticamente al primer arranque (`DbInicializador`) y carga los datos de demostración: 4 roles, 4 usuarios, 45 participantes, 6 categorías, 6 ponentes, 8 eventos, 150+ inscripciones, encuestas y 51 certificados firmados.

### 8.4 Respaldo y restauración

| Forma | Cómo |
|---|---|
| **Desde el sistema** | Panel → Auditoría y errores → **Sistema** → «Generar respaldo (.bak)». Ejecuta `BACKUP DATABASE … WITH FORMAT` y luego `RESTORE VERIFYONLY`, y descarga el archivo. La acción queda en la bitácora. |
| **Script** | `database/Respaldo_SIGEA.sql` (respaldo, verificación y restauración comentada). |
| **Archivo `.bak`** | Los respaldos no se versionan en Git (`*.bak` está en `.gitignore`). Genere uno desde el panel o con el script. |

Para restaurar en SSMS: *Databases → Restore Database… → Device → SIGEA.bak*. Si se restaura en otra computadora, copie también la carpeta `src/SIGEA.Web/App_Data/llaves` de la máquina original. Sin esa llave RSA, los certificados del respaldo se mostrarán como **ALTERADOS**, porque fueron firmados con otra llave. Ese es justamente el comportamiento de seguridad esperado.

---

[Índice de la documentación](../README.md) · [README del proyecto](../../README.md)
