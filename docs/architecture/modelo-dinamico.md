# Modelo dinámico (UML)

## 7. Modelo dinámico

### 7.1 Diagrama de actividad — Ciclo completo de un evento

```mermaid
flowchart TD
    A([Inicio]) --> B[Organizador crea evento en Borrador]
    B --> C[Sube imágenes y asigna ponentes]
    C --> D{¿Tiene 2 o más imágenes?}
    D -- No --> C
    D -- Sí --> E[Publicar]
    E --> F[Participantes se inscriben]
    F --> G{¿Hay cupo?}
    G -- Sí --> H[Inscripción Confirmada + QR]
    G -- No --> I[Lista de espera]
    I --> J{¿Alguien cancela?}
    J -- Sí --> H
    H --> K[Día del evento: check-in con QR]
    K --> L[Evento En curso]
    L --> M[Finalizar evento]
    M --> N[Sin check-in → Ausente]
    M --> O[Emitir certificados firmados]
    O --> P[Participante responde encuesta y descarga PDF]
    P --> Q[Terceros verifican en /verificar]
    Q --> Z([Fin])
```

### 7.2 Diagrama de actividad — Inicio de sesión con bloqueo

```mermaid
flowchart TD
    A([Inicio]) --> B[Ingresa correo y contraseña]
    B --> C{¿Rate limit superado?<br/>10 por minuto}
    C -- Sí --> X[HTTP 429]
    C -- No --> D{¿Usuario existe y activo?}
    D -- No --> E[Mensaje genérico de error<br/>no revela si el correo existe]
    D -- Sí --> F{¿Bloqueado?}
    F -- Sí --> G[Indica minutos restantes]
    F -- No --> H{¿PBKDF2.Verificar OK?}
    H -- No --> I[IntentosFallidos++ · auditoría LOGIN_FALLIDO]
    I --> J{¿5 intentos?}
    J -- Sí --> K[Bloquear 15 minutos]
    J -- No --> E
    H -- Sí --> L[Reiniciar intentos · cookie con claims · auditoría LOGIN]
    L --> M{¿Debe cambiar contraseña?}
    M -- Sí --> N[Forzar cambio]
    M -- No --> O{¿Es participante?}
    O -- Sí --> P[Portal]
    O -- No --> Q[Panel administrativo]
```

### 7.3 Diagrama de estados — Evento

```mermaid
stateDiagram-v2
    [*] --> Borrador : crear
    Borrador --> Publicado : publicar [imágenes ≥ 2]
    Publicado --> Borrador : despublicar [sin inscritos]
    Publicado --> EnCurso : iniciar / primer check-in
    EnCurso --> Finalizado : finalizar / Confirmada→Ausente
    Borrador --> Cancelado : cancelar [motivo]
    Publicado --> Cancelado : cancelar [motivo] / cancela inscripciones
    EnCurso --> Cancelado : cancelar [motivo]
    Finalizado --> [*]
    Cancelado --> [*]
```

### 7.4 Diagrama de estados — Inscripción

```mermaid
stateDiagram-v2
    [*] --> Confirmada : inscribir [hay cupo]
    [*] --> ListaEspera : inscribir [cupo lleno]
    ListaEspera --> Confirmada : se libera un cupo (FIFO)
    Confirmada --> Cancelada : cancelar
    ListaEspera --> Cancelada : cancelar / evento finaliza
    Confirmada --> Asistio : check-in con QR
    Confirmada --> Ausente : evento finaliza sin check-in
    Cancelada --> Confirmada : volver a inscribirse
    Asistio --> [*] : certificado + encuesta
    Ausente --> [*]
```

### 7.5 Diagrama de secuencia — Emisión y verificación de un certificado

```mermaid
sequenceDiagram
    autonumber
    actor O as Organizador
    participant C as EventosController
    participant CS as CertificadoService
    participant F as ICryptoService «firma» (RSA)
    participant H as ICryptoService «integridad» (SHA-256)
    participant DB as SigeaDbContext
    participant AU as AuditoriaInterceptor
    actor V as Verificador externo
    participant VC as VerificarController

    O->>C: POST EmitirCertificados(id) + token CSRF
    C->>CS: EmitirMasivoAsync(eventoId, usuarioId)
    CS->>DB: Inscripciones Asistió sin certificado
    loop por cada asistente
        CS->>CS: ContenidoCanonico(JSON ordenado)
        CS->>F: Transformar(contenido) → firma
        CS->>H: Transformar(contenido) → huella
    end
    CS->>DB: SaveChangesAsync()
    DB->>AU: SavingChanges → INSERT Certificados (hash encadenado)
    CS-->>C: Resultado.Ok(n)
    C-->>O: «Se emitieron n certificados»

    V->>VC: GET /verificar/SIGEA-2026-000001
    VC->>CS: VerificarAsync(folio)
    CS->>DB: Certificado + Inscripción + Participante + Evento
    CS->>F: Verificar(contenidoFirmado, firma)
    CS->>H: Verificar(contenidoFirmado, huella)
    CS->>CS: ContenidoCanonico(datos actuales) vs firmado
    alt firma OK y datos iguales
        CS-->>VC: Válido
    else firma inválida o datos alterados
        CS-->>VC: Alterado + diferencias
    end
    VC-->>V: Sello verde / rojo
```

### 7.6 Diagrama de secuencia — Check-in con QR

```mermaid
sequenceDiagram
    autonumber
    actor R as Recepción
    participant JS as checkin.js (html5-qrcode)
    participant AC as AsistenciaController
    participant IS as InscripcionService
    participant DB as SQL Server

    R->>JS: Activa la cámara
    JS->>JS: Decodifica el QR (48 hex)
    JS->>AC: fetch POST /Admin/Asistencia/Registrar (codigo + token)
    AC->>IS: CheckInAsync(codigo, usuarioId)
    IS->>DB: SELECT por índice único CodigoQR
    alt válido y en horario
        IS->>DB: Estado = Asistió, FechaCheckIn, CheckInPorId
        IS-->>AC: success «¡Bienvenido(a)!»
    else ya registrado / fuera de horario / inválido
        IS-->>AC: warning o danger
    end
    AC-->>JS: JSON
    JS-->>R: Tarjeta verde, amarilla o roja + sonido + historial
```

---

[Índice de la documentación](../README.md) · [README del proyecto](../../README.md)
