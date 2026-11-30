"""Capítulos 1 a 5: introducción, descripción general, requisitos y reglas de negocio."""
from base import cap, sec, sub, p, ul, caja, tabla, prioridad as pr, e


def introduccion() -> str:
    h = [cap("1", "Introducción")]
    h.append(sec("1.1", "Propósito del documento"))
    h.append(p(
        "Este documento reúne el <strong>análisis y el diseño</strong> de SIGEA, el Sistema de Gestión de Eventos Académicos y "
        "Certificación Digital. Especifica qué hace el sistema (requisitos funcionales), con qué calidad lo hace (requisitos no "
        "funcionales), qué reglas de negocio aplica, quién lo usa (actores y casos de uso) y cómo está construido (modelos UML "
        "estructurales, dinámicos, de datos y de despliegue).",
        "Todo lo descrito aquí se obtuvo del <strong>código fuente real</strong> de la versión 1.0: cada requisito indica el "
        "componente que lo implementa y, cuando existe, la prueba automatizada que lo verifica. Los diagramas se dibujaron a "
        "partir de las entidades, servicios y controladores del repositorio, no de un diseño idealizado."))
    h.append(sec("1.2", "Planteamiento del problema"))
    h.append(p(
        "Las universidades organizan cada semestre conferencias, talleres, seminarios, congresos y hackatones. En la práctica "
        "el proceso se resuelve con formularios sueltos, listas de asistencia en papel y certificados elaborados en un editor de "
        "texto. Esto produce tres problemas concretos:"))
    h.append(ul([
        "<strong>Sobrecupo y desorden en la inscripción.</strong> No hay control del aforo, ni lista de espera, ni forma de saber si un participante ya está inscrito en otro evento a la misma hora.",
        "<strong>Asistencia poco confiable.</strong> Las listas en papel se firman por otros, se pierden o se transcriben con errores; después no se sabe con certeza quién asistió.",
        "<strong>Certificados falsificables.</strong> Un PDF hecho en Word se edita en minutos. Quien recibe el certificado (una empresa, otra universidad) no tiene manera de comprobar que es auténtico ni que sus datos no se modificaron.",
    ]))
    h.append(sec("1.3", "Objetivos"))
    h.append(sub("Objetivo general"))
    h.append(p("Desarrollar una aplicación web en C# con arquitectura en capas que gestione el ciclo completo de un evento académico "
               "—desde su publicación hasta la verificación pública del certificado— con reglas de negocio aplicadas en el servidor, "
               "control de acceso por roles y trazabilidad criptográfica."))
    h.append(sub("Objetivos específicos"))
    h.append(ul([
        "Controlar la inscripción con cupo, lista de espera automática por orden de llegada (FIFO) y detección de choques de horario.",
        "Emitir entradas PDF con un código QR único y registrar la asistencia escaneándolo con la cámara de un celular o un lector USB.",
        "Emitir certificados PDF con <strong>firma digital RSA-2048 / SHA-256</strong> que cualquier persona pueda verificar en línea, detectando si los datos fueron alterados.",
        "Registrar en una bitácora inmutable (encadenada por hash SHA-256) cada inserción, modificación y eliminación, y guardar la evidencia de cada error con un código de referencia.",
        "Ofrecer indicadores (dashboard) y reportes con filtros, paginación y exportación a Excel.",
        "Aplicar las recomendaciones de OWASP y los principios SOLID y DRY, con un único contrato criptográfico (<code>ICryptoService</code>) y clases dedicadas a la conexión, la sanitización y la validación.",
    ], ordenada=True))
    h.append(sec("1.4", "Alcance"))
    h.append(tabla(["Incluido en la versión 1.0", "Fuera del alcance"], [
        ["Portal público: catálogo con buscador y filtros, detalle con galería, «Acerca de», registro y verificación de certificados.",
         "Pagos en línea o cobro de inscripciones."],
        ["Portal del participante: inscripción, cancelación, entrada QR, encuesta, certificados y perfil.",
         "Envío real de correos o notificaciones push (los mensajes se muestran en pantalla)."],
        ["Panel administrativo: eventos, galería, ponentes, categorías, inscripciones, check-in, certificados, participantes, dashboard y reportes.",
         "Aplicación móvil nativa (la interfaz web es adaptable a celulares)."],
        ["Seguridad: usuarios, roles y permisos por módulo, auditoría, registro de errores, respaldo y estado de la base de datos.",
         "Integración con sistemas académicos externos (matrícula, LDAP institucional)."],
    ], ids=False))
    h.append(sec("1.5", "Definiciones, acrónimos y abreviaturas"))
    h.append(tabla(["Término", "Definición"], [
        ["Evento", "Actividad académica (conferencia, taller, seminario, congreso, webinar, hackatón) con fecha, cupo y horas académicas."],
        ["Inscripción", "Relación entre un participante y un evento. Tiene un estado (Confirmada, Lista de espera, Asistió, Ausente, Cancelada) y un código QR único."],
        ["Lista de espera (FIFO)", "Cola de inscripciones que no alcanzaron cupo. Al liberarse un lugar se promueve la más antigua (<i>first in, first out</i>)."],
        ["Check-in", "Registro de asistencia en la entrada del evento, leyendo el QR de la inscripción."],
        ["Folio", "Identificador único y legible del certificado con formato <code>SIGEA-AAAA-NNNNNN</code>."],
        ["Contenido canónico", "JSON con los datos del certificado en un orden fijo. Es exactamente lo que se firma y lo que se recalcula al verificar."],
        ["Firma digital", "Valor calculado con la llave privada RSA de la institución sobre el contenido canónico; solo la llave pública correspondiente lo valida."],
        ["Huella (hash)", "Resumen SHA-256 de un contenido. Cualquier cambio, por mínimo que sea, produce una huella distinta."],
        ["Bitácora encadenada", "Registro de auditoría en el que cada fila incluye el hash de la anterior; borrar o alterar una fila rompe la cadena."],
        ["Baja lógica", "Desactivar un registro con el campo <code>Activo</code> en lugar de eliminarlo físicamente."],
        ["CU / RF / RNF / RN", "Caso de uso / Requisito funcional / Requisito no funcional / Regla de negocio."],
        ["MVC", "Modelo-Vista-Controlador, patrón de la capa de presentación (ASP.NET Core MVC)."],
        ["EF Core", "Entity Framework Core 10, el ORM que mapea las entidades de C# a tablas de SQL Server."],
        ["PBKDF2", "<i>Password-Based Key Derivation Function 2</i>: derivación lenta de contraseñas con sal (HMAC-SHA256, 210 000 iteraciones)."],
        ["RSA-2048", "Algoritmo de criptografía asimétrica con llaves de 2048 bits, usado para firmar certificados."],
        ["CSRF / XSS", "Falsificación de peticiones entre sitios / inyección de scripts entre sitios."],
        ["CSP", "<i>Content Security Policy</i>: cabecera que indica al navegador desde dónde puede cargar scripts y estilos."],
        ["OWASP", "<i>Open Worldwide Application Security Project</i>; su Top 10 enumera los riesgos web más críticos."],
        ["SOLID / DRY", "Cinco principios de diseño orientado a objetos / <i>Don't Repeat Yourself</i>."],
    ], titulo="Glosario", cls="tabla-compacta"))
    h.append(sec("1.6", "Convenciones y organización del documento"))
    h.append(p("Los identificadores son estables y se usan en todo el documento y en la matriz de trazabilidad: "
               "<code>RF-nn</code> requisitos funcionales, <code>RNF-nn</code> requisitos no funcionales, <code>RN-nn</code> reglas "
               "de negocio y <code>CU-nn</code> casos de uso. Los diagramas siguen la notación UML 2.5; el modelo de datos usa notación "
               "«pata de gallo». La prioridad se clasifica como "
               f"{pr('Alta')} (imprescindible para el ciclo del evento), {pr('Media')} (aporta control o calidad) y {pr('Baja')} (conveniencia)."))
    h.append(p("Los capítulos 2 a 5 describen <strong>qué</strong> hace el sistema; el 6 lo modela desde el punto de vista del usuario "
               "(casos de uso); los capítulos 7 a 9 describen <strong>cómo</strong> está construido; el 10 explica la instalación y el "
               "despliegue; el 11 y el 12 cubren seguridad y calidad; y los capítulos 13 a 15 aportan evidencias, trazabilidad y conclusiones."))
    return "".join(h)


def descripcion_general() -> str:
    h = [cap("2", "Descripción general del sistema")]
    h.append(sec("2.1", "Perspectiva del producto"))
    h.append(p(
        "SIGEA es una aplicación web independiente. Se ejecuta en un servidor con ASP.NET Core 10 y guarda sus datos en SQL Server. "
        "Los usuarios acceden con cualquier navegador moderno, desde una computadora o un celular. No depende de servicios externos "
        "en tiempo de ejecución: las librerías del cliente (Bootstrap, Chart.js, html5-qrcode) se sirven desde el propio servidor, "
        "y la generación de PDF, códigos QR, hojas de Excel e imágenes se hace con librerías .NET locales."))
    h.append(p("El sistema tiene tres «puertas» de entrada, cada una con su propia interfaz:"))
    h.append(tabla(["Puerta", "Ruta", "Para quién", "Qué ofrece"], [
        ["Portal público", "<code>/</code>, <code>/eventos</code>, <code>/acerca</code>", "Cualquier visitante", "Catálogo, detalle con galería, registro, inicio de sesión."],
        ["Portal del participante", "<code>/portal</code>", "Participantes con sesión", "Inscripciones, entradas QR, encuestas, certificados y perfil."],
        ["Panel administrativo", "<code>/Admin/*</code>", "Personal con rol administrativo", "Los 12 módulos de gestión, según los permisos del rol."],
        ["Verificación pública", "<code>/verificar/{folio}</code>", "Cualquier persona", "Sello VÁLIDO, ALTERADO o REVOCADO del certificado."],
    ], ids=False))
    h.append(sec("2.2", "Funciones principales"))
    h.append('<div class="kpis"><div class="kpi"><div class="v">12</div><div class="l">módulos administrativos</div></div>'
             '<div class="kpi p"><div class="v">30</div><div class="l">casos de uso</div></div>'
             '<div class="kpi o"><div class="v">14</div><div class="l">tablas en SQL Server</div></div>'
             '<div class="kpi"><div class="v">65</div><div class="l">pruebas automatizadas</div></div></div>')
    h.append(tabla(["Área", "Funciones"], [
        ["Gestión de eventos", "Eventos con galería de imágenes, ponentes y categorías; ciclo de vida controlado por una máquina de estados."],
        ["Inscripción y asistencia", "Cupo, lista de espera FIFO, choque de horario, entrada PDF con QR y check-in con cámara o lector USB."],
        ["Certificación digital", "Emisión individual o masiva con firma RSA, folio y QR; revocación con motivo; verificación pública con detección de alteraciones."],
        ["Análisis", "Dashboard con 4 indicadores y 7 gráficas; reportes filtrables y paginados; 6 informes Excel."],
        ["Seguridad y control", "Usuarios con baja lógica, roles con permisos por módulo, bitácora encadenada, registro de errores, respaldo y estado de la BD."],
    ], ids=False))
    h.append(sec("2.3", "Perfiles de usuario"))
    h.append(tabla(["Perfil", "Características", "Uso típico"], [
        ["Visitante", "Persona sin sesión: estudiante interesado, empresa que verifica un certificado.", "Consulta el catálogo, se registra o verifica un folio."],
        ["Participante", "Estudiante, docente, administrativo o externo con cuenta propia. Conocimientos básicos de navegación.", "Se inscribe, descarga su entrada y su certificado, responde encuestas."],
        ["Recepción", "Personal que atiende la entrada del evento, normalmente desde un celular.", "Escanea entradas el día del evento y consulta inscritos."],
        ["Organizador", "Coordinador académico responsable de los eventos.", "Crea y publica eventos, emite certificados, revisa reportes."],
        ["Administrador", "Responsable técnico del sistema.", "Gestiona usuarios, roles, auditoría, errores y respaldos."],
    ], ids=False))
    h.append(sec("2.4", "Entorno operativo"))
    h.append(tabla(["Elemento", "Desarrollo y demostración", "Producción"], [
        ["Sistema operativo", "Windows 10/11 (64 bits)", "Linux x64 con Docker (o Windows Server con IIS)"],
        ["Plataforma", ".NET SDK 10.0.403 (fijado en <code>global.json</code>)", "Imagen <code>mcr.microsoft.com/dotnet/aspnet:10.0</code>"],
        ["Base de datos", "SQL Server LocalDB", "SQL Server 2022 (Express) en contenedor, o 2019+"],
        ["Cliente", "Chrome, Edge o Firefox actuales", "Igual; la cámara del check-in requiere HTTPS"],
        ["Red", "<code>http://localhost:5043</code>", "Proxy inverso con TLS (Traefik/Dokploy, Caddy o Nginx)"],
    ], ids=False))
    h.append(sec("2.5", "Restricciones generales"))
    h.append(ul([
        "Lenguaje C# y aplicación web con ASP.NET Core MVC, organizada en cuatro capas: <code>Domain</code>, <code>Data</code>, <code>Business</code> y <code>Web</code>.",
        "Persistencia en SQL Server mediante Entity Framework Core; el esquema se crea y evoluciona con migraciones.",
        "Todas las operaciones criptográficas pasan por un único contrato, <code>ICryptoService</code>.",
        "La conexión se administra desde una clase (<code>ConexionBD</code>); la limpieza y la validación de datos, desde <code>Sanitizador</code> y <code>Validador</code>.",
        "Los usuarios y demás catálogos no se eliminan: se desactivan (baja lógica).",
        "La llave privada RSA y las llaves de Data Protection se guardan fuera de <code>wwwroot</code> y fuera del control de versiones.",
    ]))
    h.append(sec("2.6", "Supuestos y dependencias"))
    h.append(ul([
        "La institución custodia la carpeta <code>App_Data/llaves</code>. Si la llave RSA se pierde, los certificados ya emitidos se verán como ALTERADOS (comportamiento intencional: nadie puede firmar sin esa llave).",
        "La hora del servidor es correcta: la ventana de check-in, el cierre de inscripciones y el bloqueo de cuentas dependen de ella.",
        "En producción existe un proxy inverso que termina TLS y reenvía las cabeceras <code>X-Forwarded-For</code> y <code>X-Forwarded-Proto</code>.",
        "Los datos de demostración (nombres, cédulas, instituciones) son ficticios y se cargan solo si <code>Sigea:CargarDatosDemo</code> es verdadero.",
    ]))
    return "".join(h)


RF = [
    # id, nombre, descripción, prioridad, cu
    ("RF-01", "Iniciar y cerrar sesión", "El sistema autentica con correo y contraseña, crea una sesión por cookie y permite cerrarla. Redirige al panel, al portal o al cambio de contraseña según el usuario.", "Alta", "CU-06, CU-08"),
    ("RF-02", "Bloqueo temporal de la cuenta", "Tras 5 intentos fallidos consecutivos la cuenta se bloquea 15 minutos. El mensaje de error es genérico y no revela si el correo existe.", "Alta", "CU-06"),
    ("RF-03", "Cambio de contraseña", "El usuario cambia su contraseña. Si tiene una contraseña temporal (creada o restablecida por el administrador), el sistema lo obliga a cambiarla antes de continuar.", "Alta", "CU-07"),
    ("RF-04", "Gestión de usuarios administrativos", "El administrador crea, consulta y modifica usuarios (nombre, correo, rol), los activa o desactiva con el campo <code>Activo</code> y restablece su contraseña. No existe la opción de eliminar.", "Alta", "CU-26"),
    ("RF-05", "Roles y permisos por módulo", "El administrador crea y edita roles y elige qué módulos habilita cada uno. El menú y el acceso a cada ruta se ajustan a los permisos del rol.", "Alta", "CU-27"),
    ("RF-06", "Catálogo de categorías", "CRUD de categorías de evento con nombre, descripción, color e ícono, con baja lógica.", "Media", "CU-18"),
    ("RF-07", "Catálogo de ponentes", "CRUD de ponentes con fotografía; el sistema genera la foto (800×800) y su miniatura (240×240) y muestra la vista ampliada al hacer clic.", "Media", "CU-19"),
    ("RF-08", "Gestión de eventos", "Alta y edición de eventos: título, descripción, categoría, modalidad (presencial, virtual o híbrida), lugar o enlace, fechas, cupo, horas académicas y ponentes con su tema. Código automático <code>EVT-AAAA-NNNN</code>.", "Alta", "CU-16"),
    ("RF-09", "Galería del evento", "Cada evento tiene una galería: imagen grande (1600×900) y miniatura (480×270), imagen principal y orden. Se requieren al menos 2 imágenes para publicar.", "Alta", "CU-16, CU-02"),
    ("RF-10", "Ciclo de vida del evento", "Los cambios de estado siguen la máquina Borrador → Publicado → En curso → Finalizado, o Cancelado con motivo. Un evento finalizado o cancelado no admite cambios.", "Alta", "CU-17"),
    ("RF-11", "Portal público", "Catálogo de eventos publicados con búsqueda por texto y filtros (categoría, modalidad, fecha), detalle con galería y ponentes, y página «Acerca de».", "Alta", "CU-01, CU-02, CU-05"),
    ("RF-12", "Registro y perfil del participante", "Registro con cédula, nombres, apellidos, sexo, fecha de nacimiento, institución, tipo, correo y contraseña. La cédula y el correo son únicos. El participante edita su perfil.", "Alta", "CU-03, CU-14"),
    ("RF-13", "Inscripción con cupo y lista de espera", "Inscripción en línea con control de cupo, lista de espera automática (FIFO), detección de duplicados y de choques de horario, y cancelación con promoción del siguiente en espera.", "Alta", "CU-09, CU-10"),
    ("RF-14", "Entrada con código QR", "Cada inscripción tiene un código aleatorio único; el participante descarga su entrada en PDF con el QR.", "Alta", "CU-11"),
    ("RF-15", "Control de asistencia (check-in)", "Recepción registra la asistencia leyendo el QR con la cámara, un lector USB o escribiendo el código. Se validan duplicados, estado y ventana horaria.", "Alta", "CU-15"),
    ("RF-16", "Emisión y revocación de certificados", "Emisión individual o masiva de certificados PDF firmados (RSA-2048/SHA-256) con folio, huella y QR, solo para asistentes de eventos finalizados. Revocación con motivo.", "Alta", "CU-21, CU-22, CU-13"),
    ("RF-17", "Verificación pública", "Cualquier persona verifica un certificado por folio o QR. El sistema valida la firma, compara con los datos actuales y muestra VÁLIDO, ALTERADO (con las diferencias) o REVOCADO.", "Alta", "CU-04"),
    ("RF-18", "Encuesta de satisfacción", "Los asistentes responden una encuesta por evento: tres calificaciones de 1 a 5, nivel de satisfacción, si lo recomendarían, comentario y tema sugerido.", "Media", "CU-12"),
    ("RF-19", "Dashboard estadístico", "Indicadores y gráficas: inscripciones por mes y por categoría, satisfacción, participantes por tipo, por sexo y por edad, y eventos con más inscritos.", "Media", "CU-23"),
    ("RF-20", "Reportes y exportación a Excel", "Reportes con buscador, filtros (nombre, cédula, sexo, evento, categoría, fechas, estado) y paginación. Informes Excel con cada dato en su celda y varias hojas.", "Alta", "CU-24, CU-25, CU-20"),
    ("RF-21", "Auditoría", "Cada INSERT, UPDATE y DELETE se registra con usuario, IP, fecha, tabla, valores anteriores y nuevos, encadenado por hash SHA-256 y con verificación de integridad.", "Alta", "CU-28"),
    ("RF-22", "Registro de errores", "Toda excepción no controlada se guarda en la base de datos con un código de referencia, que es lo único que ve el usuario. El administrador consulta el detalle.", "Alta", "CU-29"),
    ("RF-23", "Respaldo y estado de la base de datos", "Desde el panel se prueba la conexión y se genera un respaldo <code>.bak</code> (<code>BACKUP DATABASE</code> + <code>RESTORE VERIFYONLY</code>).", "Media", "CU-30"),
    ("RF-24", "Consulta de participantes", "El personal autorizado busca participantes y revisa su historial de inscripciones, asistencia y certificados.", "Media", "CU-25"),
]


def requisitos_funcionales() -> str:
    h = [cap("3", "Requisitos funcionales")]
    h.append(p("Los requisitos funcionales describen los servicios que el sistema presta. La columna <b>CU</b> remite a los casos "
               "de uso del capítulo 6. La implementación y las pruebas de cada requisito se detallan en la matriz de trazabilidad "
               "(capítulo 14)."))
    filas = [[i, f"<b>{n}</b><br><span class='peq'>{d}</span>", pr(prio), f"<span class='peq'>{cu}</span>"]
             for i, n, d, prio, cu in RF]
    h.append(tabla(["Id", "Requisito", "Prioridad", "CU"], filas, titulo="Requisitos funcionales de SIGEA"))
    h.append(caja(p("El contrato criptográfico <code>ICryptoService</code>, la clase única de conexión, la aplicación de OWASP, SOLID "
                    "y DRY, y la sanitización y validación de toda entrada no son funciones visibles para el usuario sino "
                    "<strong>restricciones de diseño y de seguridad</strong>; por eso se especifican como requisitos no funcionales "
                    "en el capítulo 4."),
                  "Nota sobre los requisitos de diseño", "oro"))
    return "".join(h)


RNF = [
    ("Seguridad", [
        ("RNF-01", "Las contraseñas se almacenan solo como hash PBKDF2-HMAC-SHA256 con sal aleatoria y 210 000 iteraciones.", "Prueba <code>CryptoTests.Pbkdf2_GeneraHashConSalYVerifica</code>; columna <code>PasswordHash</code>."),
        ("RNF-02", "Política de contraseñas: entre 8 y 128 caracteres, con mayúscula, minúscula, número y símbolo, y sin contener el usuario del correo.", "Pruebas <code>Validador_Password_*</code>."),
        ("RNF-03", "La sesión usa una cookie <code>HttpOnly</code> y <code>SameSite=Lax</code>, marcada <code>Secure</code> fuera del entorno de desarrollo, con vencimiento deslizante de 2 horas. Cada 5 minutos se revalida que el usuario siga activo.", "<code>Program.cs</code> (configuración de cookies y evento de validación)."),
        ("RNF-04", "Todo formulario POST exige token anti-CSRF.", "Filtro global <code>AutoValidateAntiforgeryToken</code>; un POST sin token responde 400."),
        ("RNF-05", "Las respuestas incluyen CSP sin <code>unsafe-inline</code> para scripts, <code>X-Frame-Options: DENY</code>, <code>nosniff</code>, <code>Referrer-Policy</code> y <code>Permissions-Policy</code>; HSTS fuera de desarrollo.", "<code>CabecerasSeguridadMiddleware</code>; revisión de cabeceras con el navegador."),
        ("RNF-06", "Limitación de peticiones: 10 por minuto en el inicio de sesión y 40 por minuto en las páginas públicas.", "<code>AddRateLimiter</code> en <code>Program.cs</code>."),
        ("RNF-07", "Control de acceso por módulo (políticas generadas desde la BD) y por objeto (un participante solo opera sus propias inscripciones y certificados).", "<code>PermisoAttribute</code>; prueba <code>Inscripcion_UnParticipanteNoPuedeCancelarLaDeOtro</code>."),
        ("RNF-08", "Toda entrada se sanitiza y valida en el servidor antes de usarse (texto, nombres, correos, cédulas, teléfonos, colores, nombres de archivo).", "Clases <code>Sanitizador</code> y <code>Validador</code>; 12 pruebas en <code>ValidacionTests</code>."),
        ("RNF-09", "Las imágenes subidas se aceptan solo como JPG, PNG o WEBP de hasta 4 MB, verificadas por su firma binaria, y se re-codifican antes de guardarse.", "Pruebas <code>Validador_Imagen_*</code>; <code>ImagenService</code>."),
        ("RNF-10", "La llave privada RSA y las llaves de Data Protection se guardan fuera de <code>wwwroot</code> y fuera de Git.", "<code>Sigea:CarpetaDatos</code>; <code>.gitignore</code>."),
    ]),
    ("Rendimiento", [
        ("RNF-11", "Los listados se paginan en el servidor (10 registros por página en el panel y 9 tarjetas en el catálogo) para que el tiempo de respuesta no crezca con el volumen de datos.", "<code>PaginarAsync</code> en <code>Repositorio.cs</code>."),
        ("RNF-12", "Las búsquedas frecuentes usan índices: correo, cédula, código de evento, folio, código QR y (evento, participante).", "Índices únicos en <code>SigeaDbContext</code>."),
        ("RNF-13", "Los listados muestran miniaturas (480×270 y 240×240); la imagen grande solo se descarga al abrir el detalle.", "<code>ImagenService</code>; vistas de listado."),
        ("RNF-14", "Las consultas de solo lectura no rastrean entidades (<code>AsNoTracking</code>).", "Servicios de la capa Business."),
    ]),
    ("Fiabilidad y disponibilidad", [
        ("RNF-15", "Ninguna excepción llega al usuario como pantalla técnica: se registra y se muestra una página de error con un código de referencia de 8 caracteres.", "<code>ManejadorErroresMiddleware</code>; diagrama de secuencia 8.5."),
        ("RNF-16", "El sistema expone <code>/health/live</code> (proceso) y <code>/health</code> (proceso y SQL Server) para monitoreo.", "<code>BaseDatosHealthCheck</code>; <code>HEALTHCHECK</code> del Dockerfile."),
        ("RNF-17", "Los respaldos se verifican después de generarse (<code>RESTORE VERIFYONLY</code>).", "<code>ConexionBD</code>."),
        ("RNF-18", "Las migraciones pendientes se aplican al iniciar, de modo que el esquema siempre corresponde a la versión desplegada.", "<code>DbInicializador</code>."),
    ]),
    ("Usabilidad", [
        ("RNF-19", "Interfaz en español, adaptable a celulares (Bootstrap 5), con la misma identidad visual en el portal y el panel.", "Capturas del capítulo 13."),
        ("RNF-20", "Mensajes de resultado claros tras cada operación; el check-in responde con tarjeta verde, amarilla o roja y un sonido.", "<code>checkin.js</code>; vistas con <code>TempData</code>."),
        ("RNF-21", "El menú muestra solo los módulos permitidos al rol del usuario.", "Barra lateral del panel; captura de roles."),
    ]),
    ("Mantenibilidad y portabilidad", [
        ("RNF-22", "Arquitectura de 4 capas con dependencias en un solo sentido e inyección de dependencias nativa.", "Diagrama de paquetes 7.1; referencias entre proyectos."),
        ("RNF-23", "Suite de 65 pruebas automatizadas que se ejecuta en cada <i>push</i> (GitHub Actions).", "<code>dotnet test</code>; <code>.github/workflows/ci.yml</code>."),
        ("RNF-24", "La compilación en modo Release no produce advertencias.", "<code>dotnet build -c Release -warnaserror</code>."),
        ("RNF-25", "El sistema corre en Windows o Linux (.NET 10) y se empaqueta como imagen Docker con un usuario sin privilegios.", "<code>Dockerfile</code>, <code>docker-compose.yml</code>."),
        ("RNF-26", "Sin dependencias de CDN: todas las librerías del cliente se sirven localmente.", "<code>wwwroot/lib</code>; CSP <code>script-src 'self'</code>."),
    ]),
    ("Base de datos", [
        ("RNF-27", "Modelo relacional normalizado (3FN) de 14 tablas con integridad referencial; eliminación restringida en relaciones críticas y en cascada solo en tablas de detalle.", "Diagrama E-R 9.1."),
        ("RNF-28", "Restricciones <code>CHECK</code>: <code>FechaFin ≥ FechaInicio</code>, <code>Cupo &gt; 0</code> y calificaciones de la encuesta entre 1 y 5.", "<code>CK_Eventos_Fechas</code>, <code>CK_Eventos_Cupo</code>, <code>CK_Encuestas_Rango</code>."),
        ("RNF-29", "Columnas de auditoría en todas las entidades de negocio: creación y modificación (fecha y usuario).", "<code>EntidadBase</code>."),
    ]),
    ("Restricciones de diseño", [
        ("RNF-30", "Un único contrato criptográfico, <code>ICryptoService</code>, con tres implementaciones registradas por clave: contraseñas (PBKDF2), firma (RSA) e integridad (SHA-256).", "Diagrama 7.4; <code>CryptoTests</code>."),
        ("RNF-31", "La conexión a la base de datos se realiza mediante una clase: <code>ConexionBD</code> (cadena, prueba de conexión y respaldo).", "<code>SIGEA.Data/ConexionBD.cs</code>."),
        ("RNF-32", "Aplicación de SOLID y DRY: servicios con una sola responsabilidad, contratos en lugar de clases concretas, componentes reutilizables (paginación, validación, auditoría).", "Sección 11.3."),
    ]),
]


def requisitos_no_funcionales() -> str:
    h = [cap("4", "Requisitos no funcionales")]
    h.append(p("Los requisitos no funcionales fijan la calidad con la que el sistema presta sus servicios. Cada uno es verificable: "
               "la última columna indica la prueba, la configuración o el componente donde puede comprobarse."))
    n = 1
    for categoria, filas in RNF:
        h.append(sec(f"4.{n}", categoria))
        h.append(tabla(["Id", "Requisito", "Cómo se verifica"], [[a, b, f"<span class='peq'>{c}</span>"] for a, b, c in filas]))
        n += 1
    return "".join(h)


RN = [
    ("RN-01", "Bloqueo de cuenta", "5 intentos fallidos consecutivos bloquean la cuenta 15 minutos. Un acceso correcto reinicia el contador.", "AuthService"),
    ("RN-02", "Contraseña temporal", "Una contraseña creada o restablecida por el administrador obliga a cambiarla al primer ingreso; la nueva debe ser distinta.", "CambioPasswordObligatorioFilter"),
    ("RN-03", "Baja lógica", "Usuarios, roles, categorías y ponentes se desactivan, no se eliminan. Nadie puede desactivar su propia cuenta y los roles del sistema no se desactivan.", "UsuarioService, RolService, CategoriaService, PonenteService"),
    ("RN-04", "Galería mínima", "Un evento necesita al menos 2 imágenes para publicarse, y un evento publicado debe conservarlas.", "EventoService"),
    ("RN-05", "Transiciones del evento", "Borrador→{Publicado, Cancelado}; Publicado→{En curso, Borrador, Cancelado}; En curso→{Finalizado, Cancelado}. Finalizado y Cancelado son terminales.", "EventoService.CambiarEstadoAsync"),
    ("RN-06", "Regreso a borrador", "Un evento publicado solo vuelve a Borrador si no tiene inscripciones activas.", "EventoService"),
    ("RN-07", "Cancelación del evento", "Cancelar exige un motivo y cancela todas las inscripciones Confirmadas y en Lista de espera.", "EventoService"),
    ("RN-08", "Cierre del evento", "Al finalizar, las inscripciones Confirmadas (sin check-in) pasan a Ausente y las de Lista de espera a Cancelada.", "EventoService"),
    ("RN-09", "Apertura de inscripciones", "Solo se admite inscribirse a eventos Publicados o En curso que no hayan terminado.", "InscripcionService"),
    ("RN-10", "Cupo", "Ocupan cupo las inscripciones Confirmadas y las de Asistió. Si ocupados &lt; Cupo la inscripción queda Confirmada; si no, en Lista de espera.", "InscripcionService"),
    ("RN-11", "Duplicados y choque", "Un participante no se inscribe dos veces al mismo evento ni a dos eventos que se solapen en horario.", "InscripcionService"),
    ("RN-12", "Promoción FIFO", "Al cancelarse una inscripción Confirmada, la inscripción más antigua en Lista de espera pasa a Confirmada.", "InscripcionService"),
    ("RN-13", "Código QR", "Cada inscripción recibe un código de 24 bytes aleatorios (48 caracteres hexadecimales), único en la tabla.", "InscripcionService"),
    ("RN-14", "Ventana de check-in", "El check-in se acepta desde 2 horas antes del inicio hasta 1 hora después del fin, en eventos Publicados o En curso.", "InscripcionService"),
    ("RN-15", "Estado válido para check-in", "Se rechaza el check-in de inscripciones Canceladas o Ausentes; si ya asistió o está en espera se advierte sin registrar.", "InscripcionService"),
    ("RN-16", "Inicio automático", "El primer check-in de un evento Publicado lo pasa a En curso.", "InscripcionService"),
    ("RN-17", "Derecho a certificado", "Solo se certifica a inscripciones con estado Asistió de eventos Finalizados; un certificado por inscripción.", "CertificadoService"),
    ("RN-18", "Folio", "El folio tiene el formato SIGEA-AAAA-NNNNNN y es único.", "CertificadoService"),
    ("RN-19", "Revocación", "Revocar exige un motivo de al menos 10 caracteres; un certificado revocado no se revoca de nuevo.", "CertificadoService"),
    ("RN-20", "Resultado de la verificación", "No encontrado si el folio no existe; ALTERADO si la firma es inválida o los datos actuales difieren del contenido firmado; REVOCADO si fue revocado; VÁLIDO en otro caso.", "CertificadoService.VerificarAsync"),
    ("RN-21", "Encuesta", "Solo responde quien asistió, una vez por inscripción; cada calificación va de 1 a 5.", "PortalController, CK_Encuestas_Rango"),
    ("RN-22", "Cancelación propia", "Un participante solo puede cancelar sus propias inscripciones, mientras estén Confirmadas o en Lista de espera.", "InscripcionService"),
    ("RN-23", "Unicidad de identidad", "El correo de cada cuenta y la cédula de cada participante son únicos.", "Índices únicos"),
]


def reglas_negocio() -> str:
    h = [cap("5", "Reglas de negocio")]
    h.append(p("Las reglas de negocio son las políticas que el sistema aplica sin excepción. Están implementadas en la capa "
               "<code>Business</code> (nunca solo en la interfaz), de modo que se cumplen aunque alguien envíe una petición "
               "manipulada. La mayoría está cubierta por pruebas automatizadas (capítulo 12)."))
    h.append(tabla(["Id", "Regla", "Descripción", "Implementación"],
                   [[a, f"<b>{b}</b>", c, f"<code class='peq'>{d}</code>"] for a, b, c, d in RN], titulo="Reglas de negocio", cls="tabla-compacta"))
    return "".join(h)
