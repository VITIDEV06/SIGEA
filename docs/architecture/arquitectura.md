# Arquitectura y modelo estructural

## 1. Introducción y alcance

Las universidades organizan cada semestre decenas de conferencias, talleres, seminarios y congresos. Hoy el proceso suele hacerse con formularios sueltos, listas de asistencia en papel y certificados en Word que **cualquiera puede editar y falsificar**.

**SIGEA** resuelve el ciclo completo de un evento académico:

```
Publicar evento → Inscripción en línea (cupo + lista de espera) → Entrada con QR
→ Check-in con cámara el día del evento → Encuesta de satisfacción
→ Certificado PDF firmado digitalmente → Verificación pública anti-falsificación
```

**Alcance**

* **Panel administrativo** (personal de la universidad): usuarios, roles y permisos, categorías, ponentes, eventos con galería, inscripciones, check-in, certificados, participantes, reportes, auditoría y errores.
* **Portal público**: catálogo de eventos, registro de participantes, inscripción, entrada QR, encuesta, certificados y perfil.
* **Verificación pública** de certificados (`/verificar/{folio}`): cualquier empresa o universidad puede comprobar, sin iniciar sesión, si un certificado es auténtico, revocado o **alterado**.

**Fuera del alcance**: pagos en línea, envío de correos reales (el sistema queda preparado para integrarlos) y aplicación móvil nativa (la web es *responsive*).

## 6. Modelo estructural

### 6.1 Arquitectura en capas

```mermaid
flowchart TB
    subgraph Web["SIGEA.Web — Presentación (ASP.NET Core MVC)"]
      C[Controllers + Area Admin]
      V[Views Razor + CSS/JS]
      MW[Middlewares: errores, cabeceras, CSRF, rate limit]
    end
    subgraph Business["SIGEA.Business — Lógica de negocio"]
      S[Servicios: Evento, Inscripción, Certificado, Auth...]
      CR[Seguridad: PBKDF2 / RSA / SHA-256]
      VA[Validación: Sanitizador / Validador]
      IN[Infraestructura: PDF, QR, Imágenes, Excel]
    end
    subgraph Data["SIGEA.Data — Acceso a datos"]
      CX[ConexionBD]
      DB[SigeaDbContext]
      AU[AuditoriaInterceptor + RegistradorAuditoria]
      RP[Repositorio genérico]
    end
    subgraph Domain["SIGEA.Domain — Dominio"]
      E[Entidades + Enums]
      I[Contratos: ICryptoService, IUsuarioActual]
    end
    SQL[(SQL Server)]

    Web --> Business --> Data --> Domain
    Business --> Domain
    Web --> Domain
    Data --> SQL
```

### 6.2 Diagrama de clases del negocio (con relaciones y multiplicidades)

```mermaid
classDiagram
    direction LR
    class EntidadBase {
        <<abstract>>
        +int Id
        +DateTime FechaCreacion
        +int? CreadoPorId
        +DateTime? FechaModificacion
        +int? ModificadoPorId
    }
    class IDesactivable {
        <<interface>>
        +bool Activo
    }
    class Rol {
        +string Nombre
        +string Descripcion
        +bool EsSistema
        +bool EsParticipante
        +bool Activo
    }
    class RolPermiso {
        +int RolId
        +Modulo Modulo
    }
    class Usuario {
        +string NombreCompleto
        +string Correo
        +string PasswordHash
        +bool Activo
        +int IntentosFallidos
        +DateTime? BloqueadoHasta
        +bool DebeCambiarPassword
    }
    class Participante {
        +string Cedula
        +string Nombre
        +string Apellido
        +Sexo Sexo
        +TipoParticipante Tipo
        +string Institucion
        +NombreCompleto() string
    }
    class Categoria {
        +string Nombre
        +string Color
        +string Icono
        +bool Activo
    }
    class Ponente {
        +string Nombre
        +string Apellido
        +string Especialidad
        +string FotoRuta
        +string FotoThumbRuta
        +bool Activo
    }
    class Evento {
        +string Codigo
        +string Titulo
        +Modalidad Modalidad
        +DateTime FechaInicio
        +DateTime FechaFin
        +int Cupo
        +int HorasAcademicas
        +EstadoEvento Estado
        +ImagenPrincipal() EventoImagen
    }
    class EventoImagen {
        +string Ruta
        +string ThumbRuta
        +bool EsPrincipal
        +int Orden
    }
    class EventoPonente {
        +int EventoId
        +int PonenteId
    }
    class Inscripcion {
        +EstadoInscripcion Estado
        +string CodigoQR
        +DateTime? FechaCheckIn
        +DateTime? FechaCancelacion
    }
    class Certificado {
        +string Folio
        +string ContenidoFirmado
        +string Firma
        +string Huella
        +bool Revocado
        +string MotivoRevocacion
    }
    class Encuesta {
        +int CalificacionContenido
        +int CalificacionPonentes
        +int CalificacionOrganizacion
        +NivelSatisfaccion Satisfaccion
        +bool Recomendaria
        +Promedio() double
    }
    class AuditLog {
        +long Id
        +string Tabla
        +string Accion
        +string ValoresAnteriores
        +string ValoresNuevos
        +string HashAnterior
        +string Hash
    }
    class ErrorLog {
        +long Id
        +string Referencia
        +string Tipo
        +string Mensaje
        +string StackTrace
    }

    EntidadBase <|-- Rol
    EntidadBase <|-- Usuario
    EntidadBase <|-- Participante
    EntidadBase <|-- Categoria
    EntidadBase <|-- Ponente
    EntidadBase <|-- Evento
    EntidadBase <|-- Inscripcion
    IDesactivable <|.. Usuario
    IDesactivable <|.. Rol
    IDesactivable <|.. Categoria
    IDesactivable <|.. Ponente

    Rol "1" *-- "0..*" RolPermiso : permisos
    Rol "1" --> "0..*" Usuario : asignado a
    Usuario "1" -- "0..1" Participante : cuenta de
    Categoria "1" --> "0..*" Evento : clasifica
    Evento "1" *-- "0..*" EventoImagen : galería, mín. 2 para publicar
    Evento "1" *-- "0..*" EventoPonente
    Ponente "1" --> "0..*" EventoPonente
    Evento "1" o-- "0..*" Inscripcion : inscritos
    Participante "1" --> "0..*" Inscripcion : se inscribe
    Usuario "0..1" --> "0..*" Inscripcion : registra check-in
    Inscripcion "1" -- "0..1" Certificado : genera
    Inscripcion "1" -- "0..1" Encuesta : responde
    Usuario "1" --> "0..*" Certificado : emite
```

### 6.3 Contrato criptográfico (Programación por Interfaces)

```mermaid
classDiagram
    class ICryptoService {
        <<interface>>
        +string Algoritmo
        +Transformar(string entrada) string
        +Verificar(string entrada, string transformado) bool
    }
    class Pbkdf2PasswordService {
        +Algoritmo PBKDF2-HMAC-SHA256
        -Iteraciones 210000
    }
    class RsaFirmaDigitalService {
        +Algoritmo RSA-2048-SHA-256
        +LlavePublicaPem
    }
    class Sha256IntegridadService {
        +Algoritmo SHA-256
    }
    ICryptoService <|.. Pbkdf2PasswordService : «password»
    ICryptoService <|.. RsaFirmaDigitalService : «firma»
    ICryptoService <|.. Sha256IntegridadService : «integridad»
    AuthService ..> ICryptoService : usa la clave password
    CertificadoService ..> ICryptoService : usa firma e integridad
    RegistradorAuditoria ..> ICryptoService : usa integridad
```

Cambiar el algoritmo (por ejemplo, de PBKDF2 a Argon2, o de RSA a ECDSA) consiste en **registrar otra implementación** en `DependencyInjection.cs`. No se modifica ningún servicio de negocio (principio abierto/cerrado).

### 6.4 Diagrama de componentes

```mermaid
flowchart LR
    Nav[Navegador<br/>Bootstrap · Chart.js · html5-qrcode]
    subgraph Servidor["Servidor Kestrel (.NET 10)"]
      direction TB
      MVC[[SIGEA.Web<br/>MVC + Area Admin]]
      BIZ[[SIGEA.Business]]
      DAT[[SIGEA.Data<br/>EF Core]]
      DOM[[SIGEA.Domain]]
      PDF[[QuestPDF]]
      QR[[QRCoder]]
      XL[[ClosedXML]]
      SK[[SkiaSharp]]
      FS[(wwwroot/uploads<br/>imágenes)]
      KEY[(App_Data/llaves<br/>RSA privada)]
    end
    SQL[(SQL Server<br/>BD SIGEA)]

    Nav -- HTTPS / cookies / anti-CSRF --> MVC
    MVC --> BIZ
    BIZ --> DAT --> SQL
    BIZ --> PDF & QR & XL & SK
    SK --> FS
    BIZ --> KEY
    MVC & BIZ & DAT --> DOM
```

---

[Índice de la documentación](../README.md) · [README del proyecto](../../README.md)
