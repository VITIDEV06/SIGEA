"""Capítulo 6: modelo de casos de uso."""
from base import cap, sec, sub, p, ul, caja, tabla, fig, ficha_cu, prioridad as pr

CU = [
    # id, nombre, actor, rf, prioridad
    ("CU-01", "Consultar catálogo de eventos", "Visitante", "RF-11", "Alta"),
    ("CU-02", "Ver detalle y galería del evento", "Visitante", "RF-09, RF-11", "Alta"),
    ("CU-03", "Registrarse como participante", "Visitante", "RF-12", "Alta"),
    ("CU-04", "Verificar certificado", "Visitante", "RF-17", "Alta"),
    ("CU-05", "Consultar «Acerca de»", "Visitante", "RF-11", "Baja"),
    ("CU-06", "Iniciar sesión", "Usuario autenticado", "RF-01, RF-02", "Alta"),
    ("CU-07", "Cambiar contraseña", "Usuario autenticado", "RF-03", "Alta"),
    ("CU-08", "Cerrar sesión", "Usuario autenticado", "RF-01", "Alta"),
    ("CU-09", "Inscribirse a un evento", "Participante", "RF-13", "Alta"),
    ("CU-10", "Cancelar inscripción", "Participante", "RF-13", "Alta"),
    ("CU-11", "Descargar entrada con QR", "Participante", "RF-14", "Alta"),
    ("CU-12", "Responder encuesta de satisfacción", "Participante", "RF-18", "Media"),
    ("CU-13", "Descargar certificado", "Participante", "RF-16", "Alta"),
    ("CU-14", "Editar perfil", "Participante", "RF-12", "Media"),
    ("CU-15", "Registrar asistencia (check-in QR)", "Recepción", "RF-15", "Alta"),
    ("CU-16", "Gestionar eventos y galería", "Organizador", "RF-08, RF-09", "Alta"),
    ("CU-17", "Cambiar estado del evento", "Organizador", "RF-10", "Alta"),
    ("CU-18", "Gestionar categorías", "Organizador", "RF-06", "Media"),
    ("CU-19", "Gestionar ponentes", "Organizador", "RF-07", "Media"),
    ("CU-20", "Consultar inscripciones del evento", "Recepción", "RF-20", "Media"),
    ("CU-21", "Emitir certificados", "Organizador", "RF-16", "Alta"),
    ("CU-22", "Revocar certificado", "Organizador", "RF-16", "Media"),
    ("CU-23", "Consultar dashboard", "Recepción", "RF-19", "Media"),
    ("CU-24", "Generar reportes y Excel", "Organizador", "RF-20", "Alta"),
    ("CU-25", "Consultar participantes", "Organizador", "RF-24", "Media"),
    ("CU-26", "Gestionar usuarios", "Administrador", "RF-04", "Alta"),
    ("CU-27", "Gestionar roles y permisos", "Administrador", "RF-05", "Alta"),
    ("CU-28", "Consultar bitácora de auditoría", "Administrador", "RF-21", "Alta"),
    ("CU-29", "Consultar registro de errores", "Administrador", "RF-22", "Media"),
    ("CU-30", "Generar respaldo y ver estado del sistema", "Administrador", "RF-23", "Media"),
]

MODULOS = ["Dashboard", "Usuarios", "Roles", "Categorías", "Ponentes", "Eventos", "Inscripciones", "Asistencia",
           "Certificados", "Reportes", "Auditoría", "Participantes"]
PERMISOS = {
    "Administrador": set(MODULOS),
    "Organizador": {"Dashboard", "Categorías", "Ponentes", "Eventos", "Inscripciones", "Asistencia", "Certificados", "Reportes", "Participantes"},
    "Recepción": {"Dashboard", "Asistencia", "Inscripciones"},
    "Participante": set(),
}


def casos_de_uso() -> str:
    h = [cap("6", "Modelo de casos de uso")]
    h.append(p("El modelo de casos de uso describe el sistema desde el punto de vista de quienes lo usan. Se compone de los actores, "
               "su jerarquía, los diagramas por área funcional, el catálogo de los 30 casos de uso y la especificación detallada de "
               "los más importantes."))

    # 6.1 Actores
    h.append(sec("6.1", "Actores y jerarquía"))
    h.append(p("Los actores corresponden a los roles que crea la base de datos inicial. La generalización indica que el actor "
               "específico hereda todos los casos de uso del general: un Administrador puede hacer todo lo que hace un Organizador, "
               "y este, todo lo que hace Recepción."))
    h.append(fig("actores", "Jerarquía de actores de SIGEA"))
    h.append(tabla(["Actor", "Tipo", "Descripción", "Hereda de"], [
        ["Visitante", "Humano, primario", "Persona sin sesión. Navega el portal público, se registra y verifica certificados (incluye a la empresa o universidad que valida un folio).", "—"],
        ["Usuario autenticado", "Abstracto", "Cualquier persona con sesión iniciada. Agrupa los casos de uso de la cuenta.", "—"],
        ["Participante", "Humano, primario", "Estudiante, docente, administrativo o externo registrado.", "Visitante, Usuario autenticado"],
        ["Recepción", "Humano, primario", "Personal que registra la asistencia el día del evento.", "Usuario autenticado"],
        ["Organizador", "Humano, primario", "Coordinador de eventos, certificados y reportes.", "Recepción"],
        ["Administrador", "Humano, primario", "Responsable de usuarios, roles, auditoría, errores y respaldos.", "Organizador"],
    ], ids=False))

    # 6.2 Matriz de permisos
    h.append(sec("6.2", "Matriz de roles y módulos"))
    h.append(p("Los roles son configurables desde el módulo <b>Roles</b>; la tabla muestra los permisos con los que se crean. "
               "Cada módulo protege sus rutas con el atributo <code>[Permiso(Modulo.X)]</code>, de modo que ocultar un enlace del "
               "menú no es la única defensa."))
    cab = ["Rol"] + [f"<span style='writing-mode:vertical-rl;transform:rotate(180deg);display:inline-block'>{m}</span>" for m in MODULOS]
    filas = []
    for rol, mods in PERMISOS.items():
        filas.append([rol] + [("<span class='si'>●</span>" if m in mods else "<span class='no'>·</span>") for m in MODULOS])
    h.append(tabla(cab, filas, titulo="Permisos por defecto de cada rol (● = habilitado)", cls="tabla-compacta matriz"))
    h.append(p("El rol <b>Participante</b> no tiene módulos administrativos: su acceso es el portal del participante "
               "(<code>/portal</code>), donde solo ve y opera sus propios registros."))

    # 6.3 Diagramas
    h.append(sec("6.3", "Diagramas de casos de uso"))
    h.append(p("Los diagramas se dividen por área para que sean legibles. Las relaciones «include» indican un comportamiento que "
               "siempre se ejecuta; las «extend», uno opcional o condicionado (la condición se anota entre corchetes)."))
    h.append(fig("uc_visitante", "Casos de uso del portal público"))
    h.append(fig("uc_cuenta", "Casos de uso de la cuenta y la autenticación"))
    h.append(fig("uc_participante", "Casos de uso del portal del participante"))
    h.append(fig("uc_recepcion", "Casos de uso de Recepción"))
    h.append(fig("uc_organizador", "Casos de uso del Organizador"))
    h.append(fig("uc_admin", "Casos de uso de administración y seguridad"))

    # 6.4 Catálogo
    h.append(sec("6.4", "Catálogo de casos de uso"))
    filas = [[i, n, a, f"<span class='peq'>{rf}</span>", pr(prio)] for i, n, a, rf, prio in CU]
    h.append(tabla(["Id", "Caso de uso", "Actor principal", "Requisitos", "Prioridad"], filas, titulo="Catálogo de los 30 casos de uso", cls="tabla-compacta"))

    # 6.5 Especificaciones
    h.append(sec("6.5", "Especificación detallada de casos de uso"))
    h.append(p("Las fichas siguientes describen los casos de uso de mayor prioridad con su flujo básico, flujos alternos, "
               "precondiciones y postcondiciones. Los mensajes entre comillas son los que muestra el sistema."))
    h += FICHAS
    return "".join(h)


FICHAS = [
    ficha_cu("CU-06", "Iniciar sesión", "Usuario autenticado (Participante, Recepción, Organizador, Administrador)",
             "Acceder a las funciones del rol de forma segura.", "RF-01, RF-02 · RNF-01, RNF-03, RNF-06",
             "El usuario tiene una cuenta activa. No hay sesión iniciada.",
             "Existe una cookie de sesión válida por 2 horas (deslizante). Se registra LOGIN en la bitácora y se actualiza <code>UltimoAcceso</code>.",
             ["El usuario abre <code>/cuenta/login</code> e ingresa correo y contraseña.",
              "El sistema sanitiza y valida el formato del correo.",
              "Busca la cuenta y comprueba que no esté bloqueada ni desactivada.",
              "Verifica la contraseña con PBKDF2 (<code>ICryptoService</code> «password»).",
              "Reinicia el contador de intentos, guarda la fecha de acceso y registra LOGIN.",
              "Crea la cookie con los permisos del rol y redirige: panel (personal), portal (participante) o cambio de contraseña (si es temporal)."],
             [("A1. Correo inexistente o contraseña incorrecta:", "se incrementa <code>IntentosFallidos</code>, se registra LOGIN_FALLIDO y se muestra un mensaje genérico (no revela si el correo existe)."),
              ("A2. Quinto intento fallido:", "la cuenta se bloquea 15 minutos."),
              ("A3. Cuenta bloqueada:", "«Cuenta bloqueada temporalmente por intentos fallidos. Intente de nuevo en N minuto(s).»"),
              ("A4. Cuenta desactivada:", "«Su cuenta está desactivada. Contacte al administrador.»"),
              ("A5. Más de 10 intentos por minuto desde la misma IP:", "el sistema responde 429 (límite de peticiones).")],
             "RN-01, RN-02", "Varias veces al día · Alta"),
    ficha_cu("CU-03", "Registrarse como participante", "Visitante", "Crear una cuenta de participante para inscribirse a eventos.",
             "RF-12 · RNF-02, RNF-08", "El visitante no tiene sesión.",
             "Existen un <code>Usuario</code> con rol Participante y su <code>Participante</code> asociado; el visitante queda con sesión iniciada.",
             ["El visitante abre «Crear cuenta».",
              "Ingresa cédula, nombre, apellido, sexo, fecha de nacimiento, teléfono, institución, tipo (estudiante, docente, administrativo o externo), correo y contraseña dos veces.",
              "El sistema sanitiza los textos y valida el formato de la cédula, el correo y la política de contraseñas.",
              "Comprueba que el correo y la cédula no existan.",
              "Crea la cuenta con el hash PBKDF2 de la contraseña y el perfil del participante.",
              "Inicia la sesión y lo lleva al portal."],
             [("A1. Correo repetido:", "«Ya existe una cuenta con ese correo.»"),
              ("A2. Cédula repetida:", "«Ya existe un participante registrado con esa cédula.»"),
              ("A3. Contraseña débil o que contiene el usuario del correo:", "se indica qué regla no cumple."),
              ("A4. Contraseñas distintas:", "«Las contraseñas no coinciden.»")],
             "RN-23", "Una vez por persona · Alta"),
    ficha_cu("CU-09", "Inscribirse a un evento", "Participante", "Reservar un lugar en un evento.", "RF-13 · RNF-07",
             "El participante inició sesión. El evento está Publicado o En curso y no ha terminado.",
             "Existe una inscripción Confirmada o en Lista de espera con un código QR único; la bitácora registra el INSERT.",
             ["El participante abre el detalle del evento y pulsa «Inscribirme».",
              "El sistema verifica que el evento admita inscripciones y que el participante no esté inscrito.",
              "Busca otro evento confirmado del participante que se solape en horario.",
              "Cuenta los lugares ocupados (Confirmadas + Asistió).",
              "Si hay cupo, crea la inscripción Confirmada; genera el código QR de 48 caracteres.",
              "Guarda, registra la IP y redirige a la entrada: «¡Inscripción confirmada! Descargue su entrada con código QR.»"],
             [("A1. Cupo lleno (paso 5):", "la inscripción queda en Lista de espera: «El cupo está lleno: quedó en LISTA DE ESPERA. Le asignaremos un cupo automáticamente si se libera uno.»"),
              ("E1. Ya inscrito:", "«Usted ya está inscrito(a) en este evento.»"),
              ("E2. Choque de horario:", "«Tiene un choque de horario con «Título del otro evento».»"),
              ("E3. Evento no abierto o terminado:", "«Este evento no está abierto a inscripciones.» / «El evento ya terminó.»")],
             "RN-09, RN-10, RN-11, RN-13", "Frecuente en la semana previa al evento · Alta"),
    ficha_cu("CU-10", "Cancelar inscripción", "Participante", "Liberar el lugar reservado.", "RF-13 · RNF-07",
             "La inscripción pertenece al participante y está Confirmada o en Lista de espera; el evento no ha terminado.",
             "La inscripción queda Cancelada con fecha. Si liberó cupo, la más antigua en espera pasa a Confirmada.",
             ["El participante pulsa «Cancelar inscripción» en su portal.",
              "El sistema comprueba que la inscripción sea suya y que sea cancelable.",
              "Cambia el estado a Cancelada y registra la fecha.",
              "Si estaba Confirmada, busca la inscripción más antigua en Lista de espera, la confirma y lo indica en el mensaje («El cupo fue asignado automáticamente a …»).",
              "Guarda los cambios y muestra el resultado."],
             [("E1. No es cancelable:", "«Esta inscripción ya no se puede cancelar.»"),
              ("E2. Inscripción de otra persona:", "se trata como no encontrada (control de acceso por objeto)."),
              ("A1. Lista de espera vacía:", "solo se libera el cupo.")],
             "RN-12, RN-22", "Ocasional · Alta"),
    ficha_cu("CU-15", "Registrar asistencia (check-in QR)", "Recepción (también Organizador y Administrador)",
             "Registrar de forma rápida y confiable quién asiste.", "RF-15 · RNF-04, RNF-20",
             "Sesión con permiso del módulo Asistencia. El participante tiene su entrada.",
             "La inscripción queda en Asistió con fecha, hora y usuario que registró; la bitácora registra CHECKIN. Si es el primero, el evento pasa a En curso.",
             ["Recepción abre «Check-in QR» y activa la cámara (o usa un lector USB o escribe el código).",
              "El lector decodifica el QR y lo envía por POST con el token anti-CSRF.",
              "El sistema busca la inscripción por su código (índice único).",
              "Valida el estado del evento, la ventana horaria y el estado de la inscripción.",
              "Marca Asistió y guarda.",
              "La pantalla muestra una tarjeta verde con el nombre del participante y emite un sonido."],
             [("E1. Código inexistente:", "tarjeta roja."),
              ("E2. Ya registró asistencia o está en lista de espera:", "tarjeta amarilla, sin registrar de nuevo."),
              ("E3. Fuera de la ventana de 2 h antes a 1 h después, o inscripción cancelada:", "tarjeta roja con el motivo.")],
             "RN-14, RN-15, RN-16", "Muy alta el día del evento · Alta", secundarios="Participante (presenta la entrada)"),
    ficha_cu("CU-17", "Cambiar estado del evento", "Organizador", "Controlar el ciclo de vida del evento.", "RF-10",
             "El evento existe y su estado actual admite la transición solicitada.",
             "El evento queda en el nuevo estado; las inscripciones se ajustan según la transición; la bitácora registra el UPDATE.",
             ["El organizador abre el detalle del evento y elige la acción (publicar, iniciar, finalizar, regresar a borrador o cancelar).",
              "El sistema valida la transición con la máquina de estados.",
              "Comprueba las condiciones de la transición (galería, inscritos, motivo).",
              "Aplica los efectos sobre las inscripciones.",
              "Guarda y muestra el nuevo estado."],
             [("E1. Transición no permitida:", "«Transición no permitida: Estado → Nuevo.»"),
              ("E2. Publicar con menos de 2 imágenes:", "«Para publicar, el evento debe tener al menos 2 imágenes en su galería.»"),
              ("E3. Regresar a borrador con inscritos:", "«No puede regresar a borrador un evento que ya tiene inscritos.»"),
              ("E4. Cancelar sin motivo:", "«Indique el motivo de la cancelación.»"),
              ("A1. Finalizar:", "Confirmadas → Ausente; Lista de espera → Cancelada."),
              ("A2. Cancelar:", "Confirmadas y Lista de espera → Cancelada.")],
             "RN-04 a RN-08", "Pocas veces por evento · Alta"),
    ficha_cu("CU-21", "Emitir certificados", "Organizador", "Entregar a los asistentes un certificado auténtico y verificable.",
             "RF-16 · RNF-30", "El evento está Finalizado. Existen inscripciones en Asistió sin certificado.",
             "Cada inscripción pendiente tiene un certificado con folio, contenido canónico, firma RSA y huella SHA-256; la bitácora registra EMITIR.",
             ["El organizador pulsa «Emitir certificados» (masivo) o el botón de una inscripción.",
              "El sistema obtiene las inscripciones en Asistió sin certificado.",
              "Para cada una arma el contenido canónico: JSON con claves ordenadas (folio, nombre y cédula del participante, código, título, categoría, modalidad, horas y fechas del evento, fecha de asistencia, entre otros).",
              "Lo firma con <code>ICryptoService</code> «firma» (RSA-2048) y calcula la huella con «integridad» (SHA-256).",
              "Guarda los certificados y registra la emisión.",
              "Informa cuántos certificados se emitieron."],
             [("E1. Evento no finalizado:", "«El evento debe estar FINALIZADO para emitir certificados.»"),
              ("E2. Participante sin asistencia:", "«El participante no registró asistencia.»"),
              ("E3. Ya emitido:", "«Ya existe el certificado SIGEA-AAAA-NNNNNN.»")],
             "RN-17, RN-18", "Una vez por evento · Alta"),
    ficha_cu("CU-04", "Verificar certificado", "Visitante (verificador externo)",
             "Comprobar que un certificado es auténtico y que sus datos no fueron alterados.", "RF-17 · RNF-30",
             "Ninguna (no requiere sesión).", "Se muestra el sello con el resultado; la consulta no modifica datos.",
             ["El visitante escanea el QR del PDF o escribe el folio en <code>/verificar</code>.",
              "El sistema busca el certificado y los datos actuales de la inscripción, el participante y el evento.",
              "Verifica la firma RSA del contenido guardado y su huella.",
              "Recalcula el contenido canónico con los datos actuales y lo compara campo por campo.",
              "Muestra el sello VÁLIDO con los datos del certificado."],
             [("A1. Firma inválida o datos diferentes:", "sello ALTERADO con la lista de campos que cambiaron."),
              ("A2. Certificado revocado:", "sello REVOCADO con la fecha y el motivo."),
              ("A3. Folio inexistente:", "mensaje «No encontrado».")],
             "RN-20", "Ocasional · Alta"),
    ficha_cu("CU-22", "Revocar certificado", "Organizador", "Invalidar un certificado emitido por error o por fraude.", "RF-16",
             "El certificado existe y no está revocado.", "El certificado queda revocado con fecha y motivo; la verificación pública mostrará REVOCADO.",
             ["El organizador busca el certificado y pulsa «Revocar».",
              "Escribe el motivo.",
              "El sistema valida el motivo, marca el certificado como revocado y registra REVOCAR."],
             [("E1. Motivo corto:", "«Indique un motivo de revocación (mínimo 10 caracteres).»"),
              ("E2. Ya revocado:", "«El certificado ya estaba revocado.»")],
             "RN-19", "Rara · Media"),
    ficha_cu("CU-12", "Responder encuesta de satisfacción", "Participante", "Evaluar el evento al que asistió.", "RF-18",
             "La inscripción del participante está en Asistió y no tiene encuesta.", "Existe una encuesta asociada a la inscripción; alimenta el dashboard y el reporte de encuestas.",
             ["El participante abre «Encuesta» desde su portal.",
              "Califica de 1 a 5 el contenido, los ponentes y la organización.",
              "Elige su nivel de satisfacción, indica si recomendaría el evento y escribe un comentario y un tema sugerido (opcionales).",
              "El sistema valida rangos, sanitiza el texto y guarda."],
             [("E1. No asistió:", "«Solo puede evaluar eventos a los que asistió.»"),
              ("E2. Ya respondió:", "«Ya respondió la encuesta de este evento. ¡Gracias!»")],
             "RN-21", "Una vez por evento asistido · Media"),
    ficha_cu("CU-26", "Gestionar usuarios", "Administrador", "Administrar las cuentas del personal.", "RF-04 · RNF-02",
             "Sesión con permiso del módulo Usuarios.", "La cuenta queda creada, modificada, activada o desactivada; la bitácora registra cada cambio.",
             ["El administrador abre «Usuarios» y busca con filtros y paginación.",
              "Crea un usuario con nombre, correo, rol y contraseña temporal que cumple la política.",
              "Edita los datos de un usuario existente.",
              "Lo desactiva o reactiva (no existe eliminar).",
              "Restablece su contraseña: el sistema genera una temporal y obliga a cambiarla al ingresar."],
             [("E1. Correo repetido:", "«Ya existe una cuenta con ese correo.»"),
              ("E2. Intentar desactivarse a sí mismo:", "«No puede desactivar su propia cuenta.»")],
             "RN-02, RN-03, RN-23", "Ocasional · Alta"),
    ficha_cu("CU-27", "Gestionar roles y permisos", "Administrador", "Definir el alcance de cada perfil.", "RF-05 · RNF-07",
             "Sesión con permiso del módulo Roles.", "El rol queda con los módulos elegidos. Las sesiones abiertas de ese rol refrescan sus permisos en la siguiente revalidación (máximo 5 minutos).",
             ["El administrador abre «Roles y permisos».",
              "Crea o edita un rol con nombre y descripción.",
              "Marca los módulos que el rol habilita.",
              "El sistema valida y guarda los permisos."],
             [("E1. Ningún módulo:", "«Seleccione al menos un módulo.»"),
              ("E2. Desactivar un rol del sistema:", "«Los roles del sistema no se pueden desactivar.»")],
             "RN-03", "Rara · Alta"),
    ficha_cu("CU-28", "Consultar bitácora de auditoría", "Administrador", "Saber quién hizo qué, cuándo y desde dónde.", "RF-21",
             "Sesión con permiso del módulo Auditoría.", "Ninguna (consulta). La exportación queda registrada como EXPORTAR.",
             ["El administrador abre «Auditoría y errores».",
              "Filtra por tabla, acción, usuario o fechas.",
              "Abre un registro para ver los valores anteriores y nuevos (JSON).",
              "Pulsa «Verificar integridad»: el sistema recorre la cadena y recalcula cada hash."],
             [("A1. Cadena íntegra:", "se informa cuántos registros se verificaron."),
              ("A2. Cadena rota:", "se indica el primer registro cuyo hash no coincide."),
              ("A3. Exportar:", "descarga la bitácora filtrada en Excel.")],
             "—", "Ocasional · Alta"),
    ficha_cu("CU-30", "Generar respaldo y ver estado del sistema", "Administrador", "Asegurar la recuperación de la información.", "RF-23 · RNF-17",
             "Sesión con permiso de administración. SQL Server puede escribir en la carpeta de respaldos.",
             "Existe un archivo <code>.bak</code> verificado en la carpeta de respaldos y una copia descargada por el administrador.",
             ["El administrador abre el estado del sistema y prueba la conexión (<code>ConexionBD</code>).",
              "Pulsa «Generar respaldo».",
              "El sistema ejecuta <code>BACKUP DATABASE</code> y luego <code>RESTORE VERIFYONLY</code> sobre el archivo.",
              "Registra RESPALDO en la bitácora y descarga el archivo <code>.bak</code> al navegador."],
             [("E1. Sin conexión o sin permisos de escritura:", "el error se registra en ErrorLogs y se muestra su código de referencia.")],
             "—", "Periódica · Media"),
]
