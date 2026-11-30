"""Capítulos 7 a 15: modelos UML, datos, despliegue, seguridad, pruebas, evidencias, trazabilidad y conclusiones."""
from base import cap, sec, sub, p, ul, caja, tabla, fig, fig_ancha, img, ruta, e


def modelo_estructural() -> str:
    h = [cap("7", "Modelo estructural")]
    h.append(p("El modelo estructural muestra las piezas estáticas del sistema: cómo se agrupa el código en capas, qué clases "
               "forman el dominio, qué contrato comparten los servicios criptográficos y qué componentes colaboran en tiempo de ejecución."))
    h.append(sec("7.1", "Arquitectura en capas (diagrama de paquetes)"))
    h.append(p("La solución tiene cuatro proyectos. Cada capa depende solo de las inferiores y nunca al revés: el dominio no conoce "
               "a nadie, los datos conocen el dominio, el negocio conoce datos y dominio, y la web los usa a todos a través de "
               "interfaces registradas en el contenedor de inyección de dependencias. El proyecto de pruebas referencia "
               "Business, Data y Domain."))
    h.append(fig("paquetes", "Diagrama de paquetes: las cuatro capas y sus dependencias"))
    h.append(tabla(["Capa", "Responsabilidad", "Contenido principal"], [
        ["<b>SIGEA.Domain</b>", "Núcleo del negocio, sin dependencias externas.", "Entidades, enumeraciones, contratos (<code>ICryptoService</code>, <code>IUsuarioActual</code>, <code>IDesactivable</code>), tipos <code>Resultado</code> y <code>Paginado</code>."],
        ["<b>SIGEA.Data</b>", "Acceso a datos.", "<code>ConexionBD</code>, <code>SigeaDbContext</code>, migraciones, <code>AuditoriaInterceptor</code>, <code>RegistradorAuditoria</code>, repositorio genérico."],
        ["<b>SIGEA.Business</b>", "Reglas de negocio y servicios de aplicación.", "Servicios (Evento, Inscripción, Certificado, Auth, Usuario, Rol, Dashboard, Reportes…), DTO, <code>Sanitizador</code>, <code>Validador</code>, criptografía, PDF, QR, imágenes, datos iniciales."],
        ["<b>SIGEA.Web</b>", "Presentación (MVC).", "Controladores públicos y del área Admin, vistas Razor, middlewares de errores y cabeceras, filtros, autorización por módulo, archivos estáticos."],
    ], ids=False))
    h.append(fig_ancha("7.2", "Diagrama de clases del dominio", "clases_dominio", "Modelo de dominio con atributos, operaciones, asociaciones y multiplicidades",
                       p("Las clases son las entidades de <code>SIGEA.Domain/Entities</code>. Los rombos rellenos indican composición (las imágenes, "
                         "los ponentes del evento y los permisos del rol no existen sin su dueño). <code>Inscripcion</code> es la clase central: une "
                         "participante y evento, y de ella dependen el certificado y la encuesta (cero o uno de cada uno).")))
    h.append(sec("7.3", "Clases base, interfaz de baja lógica y enumeraciones"))
    h.append(p("Todas las entidades de negocio heredan de <code>EntidadBase</code>, que aporta el identificador y las columnas de "
               "auditoría que el interceptor completa automáticamente. Las que admiten baja lógica implementan <code>IDesactivable</code>. "
               "Los estados y catálogos fijos son enumeraciones con valores explícitos, guardados como enteros."))
    h.append(fig("clases_base", "Jerarquía de entidades y enumeraciones del dominio"))
    h.append(sec("7.4", "Contrato criptográfico (programación por interfaces)"))
    h.append(p("Este es el patrón de diseño basado en contratos que exige el proyecto. <code>ICryptoService</code> define dos operaciones: "
               "<code>Transformar</code> (hash, firma o huella) y <code>Verificar</code>. Hay tres implementaciones registradas como "
               "<i>keyed services</i>; cada consumidor pide la que necesita por su clave y nunca depende de la clase concreta. "
               "Es una aplicación directa de los principios de inversión de dependencias (D) y abierto/cerrado (O): cambiar de algoritmo "
               "es agregar una implementación, sin tocar a los consumidores."))
    h.append(fig("clases_cripto", "Contrato ICryptoService, sus tres implementaciones y sus consumidores"))
    h.append(tabla(["Clave", "Implementación", "Transformar", "Verificar", "Usado por"], [
        ["\"password\"", "Pbkdf2PasswordService", "Hash con sal aleatoria (PBKDF2-HMAC-SHA256, 210 000 iteraciones)", "Recalcula y compara en tiempo constante", "AuthService, UsuarioService, DbInicializador"],
        ["\"firma\"", "RsaFirmaDigitalService", "Firma RSA-2048 PKCS#1 v1.5 + SHA-256, en Base64", "Valida la firma con la llave pública", "CertificadoService"],
        ["\"integridad\"", "Sha256IntegridadService", "Huella SHA-256 en hexadecimal", "Compara la huella recalculada", "CertificadoService, RegistradorAuditoria"],
    ], ids=False, cls="tabla-compacta"))
    h.append(sec("7.5", "Bitácoras inmutables"))
    h.append(p("La auditoría no depende de que cada servicio «se acuerde» de registrar: un <code>SaveChangesInterceptor</code> de EF Core "
               "captura cada inserción, modificación y eliminación con sus valores anteriores y nuevos. <code>RegistradorAuditoria</code> "
               "encadena cada registro con el hash del anterior. Los errores se guardan en su propia tabla con un contexto nuevo, para "
               "que la evidencia se conserve aunque la operación original haya fallado."))
    h.append(fig("clases_bitacoras", "Clases de la bitácora de auditoría y del registro de errores"))
    h.append(sec("7.6", "Diagrama de componentes"))
    h.append(p("En tiempo de ejecución, los controladores reciben las peticiones ya filtradas por los middlewares (errores, cabeceras de "
               "seguridad, límite de peticiones, anti-CSRF) y delegan en los servicios de negocio, que a su vez usan los componentes "
               "de criptografía, documentos e imágenes y acceden a SQL Server a través de <code>SigeaDbContext</code>."))
    h.append(fig("componentes", "Componentes de SIGEA y sus dependencias"))
    return "".join(h)


def modelo_dinamico() -> str:
    h = [cap("8", "Modelo dinámico")]
    h.append(p("El modelo dinámico describe el comportamiento: cómo colaboran los objetos para resolver un caso de uso (secuencia), "
               "qué estados atraviesan las entidades principales (estados) y cómo fluye un proceso de principio a fin (actividad)."))
    h.append(sec("8.1", "Secuencia: iniciar sesión (CU-06)"))
    h.append(p("El fragmento <b>alt</b> separa los tres resultados posibles. Observe que el controlador nunca toca la base de datos ni "
               "el algoritmo: todo pasa por <code>AuthService</code> y el contrato criptográfico."))
    h.append(fig("seq_login", "Diagrama de secuencia del inicio de sesión con bloqueo temporal"))
    h.append(sec("8.2", "Secuencia: inscribirse a un evento (CU-09)"))
    h.append(fig("seq_inscripcion", "Diagrama de secuencia de la inscripción con control de cupo"))
    h.append(sec("8.3", "Secuencia: check-in con QR (CU-15)"))
    h.append(p("La lectura del QR ocurre en el navegador (<code>html5-qrcode</code>); el servidor recibe solo el código, con el token "
               "anti-CSRF, y responde JSON. El fragmento <b>opt</b> muestra el cambio automático del evento a «En curso»."))
    h.append(fig("seq_checkin", "Diagrama de secuencia del registro de asistencia"))
    h.append(sec("8.4", "Secuencia: emitir y verificar un certificado (CU-21 y CU-04)"))
    h.append(p("La parte superior muestra la emisión masiva (fragmento <b>loop</b>); la inferior, la verificación pública. La clave de "
               "la detección de alteraciones está en el último paso: el contenido canónico se recalcula con los datos <i>actuales</i> "
               "de la base de datos y se compara con el que se firmó."))
    h.append(fig("seq_certificado", "Diagrama de secuencia de la emisión y la verificación de certificados"))
    h.append(sec("8.5", "Secuencia: control global de errores"))
    h.append(fig("seq_error", "Diagrama de secuencia del manejo de una excepción no controlada"))
    h.append(sec("8.6", "Máquina de estados del evento"))
    h.append(p("Implementada en <code>EventoService.CambiarEstadoAsync</code>; las transiciones no dibujadas son rechazadas con "
               "«Transición no permitida». La prueba <code>Evento_TransicionesPermitidas</code> recorre la tabla de transiciones."))
    h.append(fig("est_evento", "Diagrama de estados del evento"))
    h.append(sec("8.7", "Máquina de estados de la inscripción"))
    h.append(fig("est_inscripcion", "Diagrama de estados de la inscripción"))
    h.append(sec("8.8", "Estados del certificado"))
    h.append(fig("est_certificado", "Diagrama de estados del certificado"))
    h.append(sec("8.9", "Actividad: ciclo completo de un evento"))
    h.append(p("El diagrama de actividad con carriles reparte el proceso entre los cuatro participantes. Las barras negras "
               "representan bifurcación y unión: tras finalizar el evento, la emisión de certificados y la encuesta ocurren en paralelo."))
    h.append(fig("act_ciclo", "Diagrama de actividad del ciclo de vida completo de un evento"))
    h.append(sec("8.10", "Actividad: cancelar inscripción y promover la lista de espera"))
    h.append(fig("act_cancelacion", "Diagrama de actividad de la cancelación con promoción FIFO"))
    h.append(sec("8.11", "Actividad: inicio de sesión con bloqueo"))
    h.append(fig("act_login", "Diagrama de actividad del inicio de sesión"))
    return "".join(h)


DICCIONARIO = [
    ["Roles", "Perfiles de acceso.", "Id", "Nombre (único)", "Baja lógica; EsSistema protege los roles base."],
    ["RolPermisos", "Módulos habilitados por rol.", "Id", "RolId → Roles (cascada); (RolId, Modulo) único", "Modulo es la enumeración de los 12 módulos."],
    ["Usuarios", "Cuentas de acceso.", "Id", "Correo (único); RolId → Roles", "PasswordHash PBKDF2; contador de intentos y bloqueo."],
    ["Participantes", "Perfil de las personas que se inscriben.", "Id", "Cedula (único); UsuarioId (único) → Usuarios", "Sexo, tipo y fecha de nacimiento alimentan el dashboard."],
    ["Categorias", "Tipos de evento.", "Id", "Nombre (único)", "Color e ícono para la interfaz; baja lógica."],
    ["Ponentes", "Expositores.", "Id", "—", "Rutas de foto y miniatura; baja lógica."],
    ["Eventos", "Actividades académicas.", "Id", "Codigo (único); CategoriaId → Categorias", "CHECK FechaFin ≥ FechaInicio y Cupo &gt; 0; índices por Estado y FechaInicio."],
    ["EventoImagenes", "Galería del evento.", "Id", "EventoId → Eventos (cascada)", "Ruta, miniatura, principal y orden."],
    ["EventoPonentes", "Ponentes de cada evento (N:M).", "EventoId + PonenteId", "→ Eventos (cascada), → Ponentes", "Tema de la ponencia."],
    ["Inscripciones", "Participante en un evento.", "Id", "(EventoId, ParticipanteId) único; CodigoQR único; CheckInPorId → Usuarios", "Estado, fechas de check-in y cancelación, IP de registro."],
    ["Certificados", "Certificados firmados.", "Id", "Folio único; InscripcionId único; EmitidoPorId → Usuarios", "Contenido canónico, firma, algoritmo, huella y revocación."],
    ["Encuestas", "Evaluación del evento.", "Id", "InscripcionId único", "CHECK de las tres calificaciones entre 1 y 5."],
    ["AuditLogs", "Bitácora de cambios.", "Id (bigint)", "Sin claves foráneas", "Valores antes/después en JSON y hash encadenado."],
    ["ErrorLogs", "Evidencia de errores.", "Id (bigint)", "Referencia única", "Tipo, mensaje, traza, ruta, método, usuario e IP."],
]


def modelo_datos() -> str:
    h = [cap("9", "Modelo de datos")]
    h.append(fig_ancha("9.1", "Diagrama entidad-relación", "er", "Modelo relacional de SIGEA en SQL Server (notación pata de gallo)",
                       p("El esquema lo generan las migraciones de EF Core a partir de <code>SigeaDbContext</code>. Las claves foráneas se "
                         "crean con eliminación <b>restringida</b>, salvo las tablas de detalle (imágenes, ponentes del evento y permisos), "
                         "que se eliminan en cascada con su dueño.")))
    h.append(sec("9.2", "Diccionario de datos (resumen)"))
    h.append(p("El diccionario completo, columna por columna, está en <code>docs/technical-reference/base-de-datos.md</code> del repositorio. "
               "Todas las tablas de negocio incluyen además <code>FechaCreacion</code>, <code>CreadoPorId</code>, <code>FechaModificacion</code> "
               "y <code>ModificadoPorId</code> (heredadas de <code>EntidadBase</code>)."))
    h.append(tabla(["Tabla", "Propósito", "PK", "Claves e índices", "Observaciones"], DICCIONARIO, titulo="Resumen del diccionario de datos", cls="tabla-compacta"))
    h.append(sec("9.3", "Integridad y normalización"))
    h.append(ul([
        "<b>Primera forma normal:</b> todos los atributos son atómicos; las colecciones (imágenes, ponentes, permisos) están en tablas propias.",
        "<b>Segunda y tercera forma normal:</b> los datos del evento no se repiten en la inscripción ni los del participante en el certificado; "
        "la única excepción intencional es <code>ContenidoFirmado</code>, que guarda una copia de los datos <i>tal como se firmaron</i> para poder detectar alteraciones.",
        "<b>Restricciones de dominio:</b> enumeraciones guardadas como enteros, longitudes máximas en todas las cadenas y restricciones <code>CHECK</code>.",
        "<b>Unicidad:</b> correo, cédula, código de evento, folio, código QR, (evento, participante), (rol, módulo) y una sola encuesta y un solo certificado por inscripción.",
        "<b>Historial protegido:</b> ningún usuario, evento o inscripción se elimina físicamente; las bitácoras no tienen claves foráneas para sobrevivir a cualquier borrado.",
    ]))
    h.append(sec("9.4", "Respaldo y restauración"))
    h.append(tabla(["Recurso", "Ubicación", "Uso"], [
        ["Botón «Generar respaldo»", "Panel de administración", "<code>BACKUP DATABASE</code> + <code>RESTORE VERIFYONLY</code>; descarga el <code>.bak</code>."],
        ["Script de esquema", "<code>database/SIGEA_Esquema.sql</code>", "Crea la base vacía con todas las tablas, índices y restricciones."],
        ["Script de respaldo/restauración", "<code>database/Respaldo_SIGEA.sql</code>", "Comandos para respaldar y restaurar con <code>sqlcmd</code> o SSMS."],
        ["Migraciones", "<code>src/SIGEA.Data/Migraciones</code>", "Se aplican solas al iniciar la aplicación."],
    ], ids=False))
    h.append(caja(p("Al restaurar un respaldo en otro equipo debe copiarse también la carpeta <code>App_Data/llaves</code>. Sin la llave RSA "
                    "original, los certificados del respaldo se verán como ALTERADOS: es la protección contra falsificación funcionando."),
                  "Importante", "oro"))
    return "".join(h)


def despliegue(datos) -> str:
    h = [cap("10", "Arquitectura física, instalación y despliegue")]
    h.append(sec("10.1", "Diagrama de despliegue"))
    h.append(p("En producción SIGEA corre en dos contenedores (aplicación y SQL Server) detrás de un proxy inverso que termina TLS. "
               "Los datos que deben sobrevivir a una actualización viven en volúmenes con nombre."))
    h.append(fig("despliegue", "Diagrama de despliegue con Docker Compose"))
    h.append(sec("10.2", "Requisitos de hardware y software"))
    h.append(tabla(["Componente", "Mínimo", "Recomendado"], [
        ["Procesador", "2 núcleos x64", "4 núcleos"],
        ["Memoria", "4 GB (SQL Server usa 2 GB en contenedor)", "8 GB"],
        ["Disco", "2 GB libres", "SSD con 5 GB libres"],
        ["Cámara", "Opcional", "Celular o cámara web para el check-in"],
    ], ids=False))
    h.append(tabla(["Software", "Versión", "Uso"], [
        [".NET SDK", "10.0 (fijado en <code>global.json</code>)", "Compilar y ejecutar"],
        ["SQL Server", "LocalDB, Express o Developer 2019+", "Base de datos"],
        ["Navegador", "Chrome, Edge o Firefox actuales", "Cliente"],
        ["Docker (producción)", "Engine 24+ con Compose", "Contenedores"],
    ], ids=False))
    h.append(sec("10.3", "Instalación y ejecución local"))
    repo = datos["repositorio"]
    h.append(ul([
        f"Clonar el repositorio: <code>git clone {e(repo)}.git</code> y entrar a la carpeta <code>SIGEA</code>.",
        "Comprobar la cadena de conexión: por defecto usa LocalDB (<code>Server=(localdb)\\MSSQLLocalDB;Database=SIGEA;…</code>). Para otro servidor se usa <code>dotnet user-secrets</code>, nunca el archivo versionado.",
        "Ejecutar <code>dotnet run --project src/SIGEA.Web</code>. En el primer arranque se aplican las migraciones (se crea la base), se generan las llaves RSA en <code>App_Data/llaves</code> y se cargan los datos de demostración.",
        "Abrir <code>http://localhost:5043</code> (o <code>https://localhost:7271</code> con <code>--launch-profile https</code>, necesario para usar la cámara desde otro dispositivo).",
        "Opcional: ejecutar las pruebas con <code>dotnet test</code>.",
    ], ordenada=True))
    h.append(sec("10.4", "Despliegue en un servidor"))
    h.append(p("El repositorio incluye <code>Dockerfile</code> (imagen en dos etapas, usuario sin privilegios, <code>HEALTHCHECK</code>), "
               "<code>docker-compose.yml</code> y <code>.env.example</code>. En un VPS con Dokploy se crea un servicio de tipo Compose "
               "desde el repositorio, se definen las variables (<code>MSSQL_SA_PASSWORD</code>, <code>SIGEA_URL_BASE</code>, "
               "<code>SIGEA_ADMIN_PASSWORD</code>) y se asigna el dominio al servicio <code>sigea</code> en el puerto 8080 con HTTPS. "
               "Sin Dokploy, <code>docker compose --profile https up -d --build</code> levanta además Caddy con certificados automáticos. "
               "La guía completa está en <code>docs/deployment/despliegue.md</code>."))
    h.append(sec("10.5", "Usuarios de prueba"))
    h.append(tabla(["Rol", "Correo", "Puede probar"], [
        ["Administrador", "<code>admin@sigea.local</code>", "Todos los módulos, auditoría, errores y respaldo."],
        ["Organizador", "<code>organizador@sigea.local</code>", "Eventos, certificados, reportes."],
        ["Recepción", "<code>recepcion@sigea.local</code>", "Check-in, inscripciones y dashboard."],
        ["Participante", "<code>participante@sigea.local</code>", "Portal: inscripción, entrada, encuesta y certificados."],
    ], ids=False))
    h.append(p("<span class='peq muted'>Contraseña de todos los usuarios de demostración: <code>Sigea#2026</code>. Solo existen cuando se cargan los "
               "datos de demostración; en producción se crea un único administrador con una contraseña inicial que debe cambiarse.</span>"))
    return "".join(h)


def seguridad() -> str:
    h = [cap("11", "Seguridad y principios de diseño")]
    h.append(sec("11.1", "Recomendaciones de OWASP Top 10"))
    h.append(tabla(["Riesgo", "Medidas implementadas en SIGEA"], [
        ["A01 Control de acceso roto", "Políticas por módulo generadas desde la BD (<code>[Permiso]</code>), control por objeto en el portal, revalidación de la sesión cada 5 minutos, página de acceso denegado (403)."],
        ["A02 Fallas criptográficas", "PBKDF2 con 210 000 iteraciones, RSA-2048, SHA-256, llaves fuera de <code>wwwroot</code> y de Git, HSTS, cookies <code>Secure</code> en producción."],
        ["A03 Inyección", "Consultas parametrizadas de EF Core; <code>Sanitizador</code> para texto libre; codificación de salida de Razor; CSP sin scripts en línea."],
        ["A04 Diseño inseguro", "Reglas de negocio en el servidor, máquina de estados, DTO en lugar de entidades en los formularios (evita <i>over-posting</i>)."],
        ["A05 Configuración insegura", "CSP, <code>X-Frame-Options</code>, <code>nosniff</code>, <code>Referrer-Policy</code>, <code>Permissions-Policy</code>; páginas de error sin detalles técnicos; secretos fuera de los archivos versionados."],
        ["A06 Componentes vulnerables", "Dependencias actuales de .NET 10 y librerías de cliente servidas localmente (sin CDN)."],
        ["A07 Fallas de autenticación", "Bloqueo tras 5 intentos, mensaje genérico, límite de 10 intentos/minuto, política de contraseñas, contraseña temporal obligatoria."],
        ["A08 Integridad de datos", "Certificados firmados; bitácora encadenada por hash; validación de imágenes por firma binaria y re-codificación."],
        ["A09 Registro y monitoreo", "Auditoría automática de todos los cambios, LOGIN/LOGIN_FALLIDO, ErrorLogs con referencia, health checks."],
        ["A10 SSRF", "El servidor no realiza peticiones a URL proporcionadas por el usuario."],
    ], ids=False, cls="tabla-compacta"))
    h.append(sec("11.2", "Firma digital de certificados"))
    h.append(p("Al emitir, el sistema construye el <b>contenido canónico</b> (JSON con los datos del certificado en orden fijo), lo firma con "
               "la llave privada RSA y calcula su huella SHA-256. Al verificar, valida la firma con la llave pública y además recalcula el "
               "contenido canónico con los datos actuales de la base de datos. Así detecta dos ataques distintos:"))
    h.append(ul([
        "<b>Manipular el contenido firmado</b> (por ejemplo, cambiar las horas en la columna <code>ContenidoFirmado</code>): la firma deja de ser válida.",
        "<b>Manipular los datos de origen</b> (por ejemplo, cambiar el nombre del participante en la tabla <code>Participantes</code>): la firma sigue siendo válida, pero el contenido recalculado ya no coincide; el sello muestra ALTERADO y qué campo cambió.",
    ]))
    h.append('<p style="text-align:left">' + ("Las pruebas <code>Verificar_DetectaContenidoFirmadoManipulado</code> y <code>Verificar_DetectaDatosAlteradosEnLaBaseDeDatos</code> "
               "comprueban ambos casos.") + "</p>")
    h.append(sec("11.3", "Principios SOLID y DRY"))
    h.append(tabla(["Principio", "Aplicación en SIGEA"], [
        ["S · Responsabilidad única", "Cada servicio tiene un propósito (inscripciones, certificados, auditoría…); <code>Sanitizador</code> limpia y <code>Validador</code> valida; la generación de PDF, QR e imágenes está en servicios propios."],
        ["O · Abierto/cerrado", "Un algoritmo criptográfico nuevo se agrega como otra implementación de <code>ICryptoService</code> sin modificar a los consumidores."],
        ["L · Sustitución de Liskov", "Las tres implementaciones de <code>ICryptoService</code> son intercambiables para quien usa el contrato; el repositorio genérico funciona igual con cualquier entidad."],
        ["I · Segregación de interfaces", "Interfaces pequeñas y específicas: <code>IUsuarioActual</code>, <code>IDesactivable</code>, <code>IQrService</code>, <code>IPdfService</code>, <code>IImagenService</code>."],
        ["D · Inversión de dependencias", "Controladores y servicios reciben interfaces por constructor; el contenedor de DI decide la implementación (incluidos los <i>keyed services</i>)."],
        ["DRY", "Paginación (<code>PaginarAsync</code> y una vista parcial común), auditoría centralizada en un interceptor, <code>EntidadBase</code> para las columnas comunes, filtros globales (anti-CSRF, cambio de contraseña obligatorio) y un único manejador de errores."],
    ], ids=False))
    h.append(sec("11.4", "Control de errores y evidencias"))
    h.append(p("<code>ManejadorErroresMiddleware</code> envuelve toda la canalización. Ante una excepción no controlada, <code>ErrorLogService</code> "
               "guarda tipo, mensaje, traza, ruta, método, usuario e IP usando un contexto de base de datos nuevo, y devuelve una referencia "
               "de 8 caracteres. El usuario ve una página amigable con esa referencia; el administrador la busca en «Auditoría y errores» "
               "para ver el detalle. Los errores esperados (validaciones, reglas de negocio) no son excepciones: se devuelven como "
               "<code>Resultado.Falla</code> con un mensaje claro."))
    return "".join(h)


PRUEBAS = [
    ("CryptoTests", "4", "PBKDF2 con sal y verificación; SHA-256 determinista; firma RSA y detección de alteración; reutilización de la llave guardada.", "RNF-01, RNF-30"),
    ("ValidacionTests", "30", "Sanitización XSS, longitud y formato de nombres y correos; <i>path traversal</i> en nombres de archivo; cédulas y correos válidos e inválidos; política de contraseñas; imágenes disfrazadas.", "RNF-02, RNF-08, RNF-09"),
    ("ReglasNegocioTests", "15", "Tabla de transiciones del evento; galería mínima; ausentes al finalizar; cupo y lista de espera; promoción FIFO; duplicados; choque de horario; evento en borrador; cancelación ajena; eventos del día.", "RN-04 a RN-12, RN-22"),
    ("CertificadoTests", "6", "Emisión con folio, firma y huella; emisión solo con asistencia y evento finalizado; detección de alteración en la BD y en el contenido firmado; revocación; folio inexistente.", "RN-17 a RN-20"),
    ("DashboardTests", "10", "Clasificación por rango de edad (8 casos, incluido el día exacto del cumpleaños), fecha nula o futura, y cobertura de todos los rangos.", "RF-19"),
]


def pruebas() -> str:
    h = [cap("12", "Pruebas")]
    h.append(sec("12.1", "Estrategia"))
    h.append(p("Las pruebas son unitarias y de integración ligera con <b>xUnit</b>. Las que necesitan base de datos usan el proveedor "
               "<b>EF Core InMemory</b>, de modo que ejercitan los servicios reales (con sus reglas) sin depender de SQL Server. Se ejecutan "
               "con <code>dotnet test</code> y en GitHub Actions en cada <i>push</i>."))
    h.append(sec("12.2", "Suites y cobertura funcional"))
    h.append(tabla(["Suite", "Casos", "Qué verifica", "Requisitos / reglas"],
                   [[f"<code>{a}</code>", b, c, f"<span class='peq'>{d}</span>"] for a, b, c, d in PRUEBAS], titulo="Suites de pruebas automatizadas", ids=False))
    h.append('<div class="kpis"><div class="kpi"><div class="v">65</div><div class="l">casos de prueba</div></div>'
             '<div class="kpi p"><div class="v">65</div><div class="l">aprobados</div></div>'
             '<div class="kpi o"><div class="v">0</div><div class="l">fallidos</div></div>'
             '<div class="kpi"><div class="v">0</div><div class="l">advertencias de compilación</div></div></div>')
    h.append(sec("12.3", "Casos de prueba representativos"))
    h.append(tabla(["Prueba", "Entrada / escenario", "Resultado esperado"], [
        ["Inscripcion_CupoLleno_VaALaListaDeEspera", "Evento con cupo 1 y dos participantes que se inscriben.", "El primero queda Confirmada y el segundo ListaEspera; ambos con códigos QR distintos de 48 caracteres."],
        ["Inscripcion_AlCancelar_SePromueveAlPrimeroDeLaListaDeEspera", "Se cancela la inscripción confirmada.", "La inscripción más antigua en espera pasa a Confirmada."],
        ["Inscripcion_DetectaChoqueDeHorario", "Dos eventos que se solapan una hora; el participante ya está inscrito en el primero.", "La segunda inscripción falla con un mensaje de choque de horario."],
        ["Evento_NoSePublicaSinDosImagenes", "Evento en Borrador sin imágenes; luego se le agregan dos.", "Primero se rechaza la publicación; con dos imágenes se publica."],
        ["Verificar_DetectaDatosAlteradosEnLaBaseDeDatos", "Se cambia el apellido del participante en la BD después de emitir.", "Resultado ALTERADO, con la diferencia en el campo «participante»."],
        ["Verificar_DetectaContenidoFirmadoManipulado", "Se modifica el JSON firmado.", "Resultado ALTERADO (firma inválida)."],
        ["Validador_Imagen_RechazaArchivoDisfrazado", "Un archivo de texto con extensión .png.", "Se rechaza por su firma binaria."],
        ["Sanitizador_NombreArchivo_EvitaPathTraversal", "<code>../../web.config</code> y variantes.", "Se devuelve un nombre sin rutas."],
    ], ids=False, cls="tabla-compacta"))
    h.append(caja(p("Resultado de la última ejecución, 29 de noviembre de 2026: <b>65 pruebas, 65 aprobadas, 0 fallidas</b>; compilación "
                    "<code>Release</code> con <code>-warnaserror</code> sin advertencias. Las pruebas automatizadas no sustituyen la revisión "
                    "manual de la interfaz, que se documenta con las capturas del capítulo 13."), "Resultado", "verde"))
    return "".join(h)


def evidencias() -> str:
    h = [cap("13", "Evidencias de funcionamiento")]
    h.append(p("Capturas reales de la aplicación ejecutándose en un equipo local con los datos de demostración."))
    sc = lambda n: ruta("docs", "assets", "screenshots", n)
    pr = lambda n: ruta("docs", "analisis-y-diseno", "capturas", n)
    h.append(sec("13.1", "Portal público y cuenta"))
    h.append(img(sc("01-inicio.jpg"), "Inicio público con catálogo y buscador (CU-01)"))
    h.append('<div class="dos-col">' + img(sc("02-login.jpg"), "Inicio de sesión (CU-06)") + img(sc("06-registro.jpg"), "Registro de participantes (CU-03)") + "</div>")
    h.append(img(pr("acerca.jpg"), "Página «Acerca de» con el alcance, la tecnología y la autoría (CU-05)", "86%"))
    h.append(sec("13.2", "Panel de operación"))
    h.append(img(pr("dashboard-completo.jpg"), "Dashboard con indicadores y siete gráficas, incluida la de participantes por edad (CU-23)", "86%"))
    h.append('<div class="dos-col">' + img(sc("04-eventos.jpg"), "Gestión de eventos (CU-16)") + img(sc("05-evento-detalle.jpg"), "Detalle del evento, estado y galería (CU-17)") + "</div>")
    h.append('<div class="dos-col">' + img(pr("ponentes.jpg"), "Ponentes con fotografía y miniatura (CU-19)") + img(sc("07-checkin.jpg"), "Check-in con QR (CU-15)") + "</div>")
    h.append('<div class="dos-col">' + img(sc("08-certificados.jpg"), "Emisión y revocación de certificados (CU-21, CU-22)") + img(sc("09-reportes.jpg"), "Reportes con filtros, paginación y Excel (CU-24)") + "</div>")
    h.append(sec("13.3", "Portal del participante y verificación"))
    h.append(img(sc("11-portal.jpg"), "Portal del participante: inscripciones, entradas y certificados (CU-09 a CU-14)"))
    h.append('<div class="dos-col">' + img(sc("10-verificacion-valido.jpg"), "Verificación pública: certificado VÁLIDO (CU-04)") + img(sc("13-verificacion-alterado.jpg"), "Verificación pública: datos ALTERADOS detectados (CU-04)") + "</div>")
    h.append(sec("13.4", "Seguridad y administración"))
    h.append('<div class="dos-col">' + img(pr("usuarios.jpg"), "Usuarios con activación y desactivación (CU-26)") + img(pr("roles.jpg"), "Roles y permisos por módulo (CU-27)") + "</div>")
    h.append('<div class="dos-col">' + img(sc("12-auditoria.jpg"), "Bitácora de auditoría con verificación de integridad (CU-28)") + img(pr("errores.jpg"), "Registro de errores con código de referencia (CU-29)") + "</div>")
    h.append(img(pr("recepcion-denegado.jpg"), "Control de acceso: Recepción intenta abrir Usuarios y recibe «acceso denegado» (RNF-07)", "70%"))
    return "".join(h)


TRAZA = [
    # requisitos, funcionalidad, casos de uso, implementación, pruebas
    ("RF-01, RF-02, RF-03", "Inicio de sesión, bloqueo, cierre de sesión y cambio de contraseña temporal", "CU-06, CU-07, CU-08", "CuentaController · AuthService · CambioPasswordObligatorioFilter", "—"),
    ("RF-04", "Usuarios administrativos con baja lógica", "CU-26", "Admin/Usuarios · UsuarioService", "Validador_Password_*"),
    ("RF-05 · RNF-07", "Roles y permisos por módulo", "CU-27", "Admin/Roles · RolService · PermisoAttribute", "Inscripcion_UnParticipante…"),
    ("RF-06, RF-07", "Categorías y ponentes con fotografía", "CU-18, CU-19", "CategoriaService · PonenteService · ImagenService", "Validador_Imagen_*"),
    ("RF-08, RF-09", "Eventos y galería (al menos 2 imágenes)", "CU-16, CU-02", "Admin/Eventos · EventoService", "Evento_NoSePublicaSinDosImagenes"),
    ("RF-10", "Ciclo de vida del evento", "CU-17", "EventoService.CambiarEstadoAsync", "Evento_TransicionesPermitidas"),
    ("RF-11", "Portal público y «Acerca de»", "CU-01, CU-02, CU-05", "HomeController · Views/Home", "—"),
    ("RF-12", "Registro y perfil del participante", "CU-03, CU-14", "CuentaController.Registro · PortalController.Perfil", "Validador_Cedula, Validador_Correo"),
    ("RF-13", "Inscripción con cupo, lista de espera y choque de horario", "CU-09, CU-10", "InscripcionService · PortalController", "Inscripcion_* (6 pruebas)"),
    ("RF-14", "Entrada PDF con código QR", "CU-11", "PdfService · QrService", "—"),
    ("RF-15", "Check-in con QR y ventana horaria", "CU-15", "Admin/Asistencia · checkin.js · InscripcionService", "Eventos_del_dia_incluye…"),
    ("RF-16 · RNF-30", "Certificados firmados: emisión y revocación", "CU-21, CU-22, CU-13", "CertificadoService · PdfService", "Emitir_*, Revocar_*"),
    ("RF-17", "Verificación pública VÁLIDO / ALTERADO / REVOCADO", "CU-04", "VerificarController · CertificadoService", "Verificar_* (3 pruebas)"),
    ("RF-18", "Encuesta de satisfacción", "CU-12", "PortalController.Encuesta", "—"),
    ("RF-19", "Dashboard: mes, categoría, tipo, sexo, edad, satisfacción", "CU-23", "DashboardService · dashboard.js", "DashboardTests (10)"),
    ("RF-20, RF-24", "Reportes con filtros, paginación y Excel", "CU-24, CU-25, CU-20", "Admin/Reportes · ReporteExcelService", "—"),
    ("RF-21", "Auditoría encadenada por hash", "CU-28", "AuditoriaInterceptor · RegistradorAuditoria", "Sha256_EsDeterministaYDetectaCambios"),
    ("RF-22 · RNF-15", "Registro de errores con código de referencia", "CU-29", "ManejadorErroresMiddleware · ErrorLogService", "—"),
    ("RF-23 · RNF-31", "Respaldo de la BD y conexión mediante una clase", "CU-30", "Data/ConexionBD.cs · Admin/Auditoria/Respaldo", "—"),
    ("RNF-30", "Contrato ICryptoService (3 implementaciones)", "CU-06, CU-21, CU-28", "Domain/Contracts · Business/Seguridad", "CryptoTests (4)"),
    ("RNF-08", "Sanitización y validación de toda entrada", "Todos con entrada", "Validacion/Sanitizador.cs · Validador.cs", "ValidacionTests (30)"),
    ("RNF-01 a RNF-10, RNF-32", "OWASP, DRY y SOLID", "Todos", "Program.cs · Middlewares · capítulo 11", "ValidacionTests"),
]


def trazabilidad(datos) -> str:
    h = [cap("14", "Matriz de trazabilidad")]
    h.append(p("La matriz relaciona los requisitos de este documento con los casos de uso, el código que los implementa y las pruebas "
               "automatizadas que los verifican. Un guion en la última columna indica que la verificación es manual (capturas del "
               "capítulo 13)."))
    h.append(tabla(["Requisitos", "Funcionalidad", "CU", "Implementación", "Prueba"],
                   [[f"<span class='peq'>{a.replace(', ', ',<br>').replace(' · ', '<br>')}</span>", b, f"<span class='peq'>{c}</span>", f"<span class='peq'>{x}</span>", f"<span class='peq'>{y}</span>"]
                    for a, b, c, x, y in TRAZA], titulo="Trazabilidad de los requisitos del sistema", cls="tabla-compacta",
                   anchos=["14%", "25%", "13%", "28%", "20%"]))
    return "".join(h)


def conclusiones() -> str:
    h = [cap("15", "Conclusiones")]
    h.append(p(
        "SIGEA cubre el ciclo completo de un evento académico con 24 requisitos funcionales y 32 no funcionales, todos trazables a código "
        "y, en su mayoría, a pruebas automatizadas. La arquitectura en cuatro capas mantuvo las reglas de negocio en un solo lugar: la "
        "interfaz solo presenta y delega, por lo que las mismas reglas se aplican desde el panel, el portal o cualquier petición manipulada.",
        "El aporte más importante es la <b>certificación verificable</b>. La combinación de firma RSA sobre un contenido canónico y la "
        "comparación con los datos actuales permite que cualquier persona compruebe un certificado sin cuenta y que cualquier alteración "
        "posterior —incluso hecha directamente en la base de datos— quede en evidencia, con el campo exacto que cambió.",
        "El contrato <code>ICryptoService</code> demostró el valor de programar contra interfaces: tres necesidades distintas (contraseñas, "
        "firma e integridad) comparten un mismo contrato y los consumidores no dependen de ningún algoritmo concreto. La bitácora "
        "encadenada y el registro de errores con referencia dan trazabilidad completa de lo que ocurre en el sistema."))
    h.append(sec("15.1", "Trabajo futuro"))
    h.append(ul([
        "Envío de notificaciones por correo (confirmación, promoción desde la lista de espera, certificado disponible).",
        "Firma con certificado X.509 emitido por una autoridad certificadora institucional.",
        "Exportación de certificados en lote (ZIP) y plantillas de certificado configurables por evento.",
        "Pruebas de interfaz automatizadas de extremo a extremo.",
    ]))
    return "".join(h)


def anexos(datos, figuras) -> str:
    h = ['<h1 class="cap" id="anexos"><span class="n">A.</span> Anexos</h1>']
    from base import INDICE
    INDICE.append((1, "A", "Anexos", "anexos"))
    h.append(sec("A.1", "Recursos del proyecto"))
    h.append(tabla(["Recurso", "Ubicación"], [
        ["Repositorio del código fuente", f"<code>{e(datos['repositorio'])}</code>"],
        ["Diagramas de este documento (SVG) y su código generador", "<code>docs/analisis-y-diseno/</code>"],
        ["Script del esquema", "<code>database/SIGEA_Esquema.sql</code> (en el repositorio)"],
        ["Ejemplos generados por el sistema", "<code>docs/examples/</code>: certificado firmado, entrada con QR y reporte Excel"],
        ["Documentación técnica", "<code>docs/</code>: arquitectura, modelo dinámico, requisitos, base de datos, seguridad y despliegue"],
    ], ids=False))
    h.append(sec("A.2", "Índice de figuras"))
    h.append(tabla(["Figura", "Título"], [[n, e(t)] for n, t in figuras], cls="tabla-compacta"))
    return "".join(h)
