"""Diagramas UML de SIGEA (todos dibujados a partir del código fuente real)."""
from uml import (D, Seq, Shape, tw, INK, PRI, PRI50, PRI100, NAVY, GOLD, GOLD50, MUTED, LINE, SOFT,
                 GREEN, GREEN50, RED, RED50)

INC = "«include»"
EXT = "«extend»"
DEP = dict(end="m-open", dash="6 4")


def _incl(d, a, b, label=INC, **kw):
    """Relación include/extend: flecha discontinua de a hacia b."""
    return d.connect(a, b, end="m-open", dash="5 4", label=label, **kw)


# =====================================================================
#  CASOS DE USO
# =====================================================================
def actores() -> str:
    d = D(800, 300, "uc Jerarquía de actores")
    vis = d.actor(120, 44, "Visitante")
    aut = d.actor(470, 44, "Usuario autenticado", abstract=True)
    par = d.actor(250, 186, "Participante")
    rec = d.actor(450, 186, "Recepción")
    org = d.actor(590, 186, "Organizador")
    adm = d.actor(730, 186, "Administrador")
    d.path([(par.cx - 14, 186), (vis.cx + 10, 128)], end="m-tri")
    d.path([(par.cx + 14, 186), (aut.cx - 16, 132)], end="m-tri")
    d.path([(rec.cx, 186), (aut.cx - 2, 132)], end="m-tri")
    d.path([(org.cx - 16, 214), (rec.cx + 18, 214)], end="m-tri")
    d.path([(adm.cx - 16, 214), (org.cx + 18, 214)], end="m-tri")
    d.note(18, 220, 170, "Los nombres en cursiva son actores abstractos. Los roles son configurables desde el módulo Roles.", 9.5)
    d.note(570, 40, 210, "Cada especialización hereda los casos de uso del actor general (según los permisos por defecto de la base de datos inicial).", 9.5)
    return d.svg()


def uc_visitante() -> str:
    d = D(760, 380, "uc Portal público")
    d.boundary(180, 34, 562, 334, "SIGEA · Portal público")
    a = d.actor(80, 170, "Visitante")
    ys = [96, 158, 220, 282, 340]
    c1 = d.usecase(330, ys[0], "Consultar catálogo de eventos", 190, code="CU-01")
    c2 = d.usecase(330, ys[1], "Ver detalle y galería del evento", 190, code="CU-02")
    c5 = d.usecase(330, ys[2], "Consultar «Acerca de»", 190, code="CU-05")
    c3 = d.usecase(330, ys[3], "Registrarse como participante", 190, code="CU-03")
    c4 = d.usecase(330, ys[4], "Verificar certificado", 190, code="CU-04")
    f = d.usecase(610, 96, "Filtrar por categoría, modalidad y texto", 200, fill="#fff")
    g = d.usecase(610, 182, "Ampliar imagen de la galería", 200, fill="#fff")
    v = d.usecase(610, 268, "Validar cédula y política de contraseña", 200, fill="#fff")
    s = d.usecase(610, 340, "Validar firma RSA y comparar datos", 200, fill="#fff")
    for c in (c1, c2, c5, c3, c4):
        d.assoc(a, c)
    _incl(d, f, c1, EXT)
    _incl(d, g, c2, EXT)
    _incl(d, c3, v)
    _incl(d, c4, s)
    return d.svg()


def uc_cuenta() -> str:
    d = D(760, 300, "uc Cuenta y autenticación")
    d.boundary(190, 34, 552, 254, "SIGEA · Cuenta")
    a = d.actor(85, 120, "Usuario autenticado", abstract=True)
    c6 = d.usecase(340, 96, "Iniciar sesión", 170, code="CU-06")
    c7 = d.usecase(340, 184, "Cambiar contraseña", 170, code="CU-07")
    c8 = d.usecase(340, 254, "Cerrar sesión", 170, code="CU-08")
    b = d.usecase(610, 96, "Bloquear la cuenta 15 minutos", 190, fill="#fff")
    r = d.usecase(610, 220, "Registrar en la bitácora de auditoría", 190, fill="#fff")
    for c in (c6, c7, c8):
        d.assoc(a, c)
    _incl(d, b, c6, EXT, loff=(0, -6))
    d.text(610, 133, "[5 intentos fallidos]", 9.5, italic=True, fill=MUTED)
    d.path([(300, c7.y), (300, c6.bottom)], end="m-open", dash="5 4")
    d.text(292, 144, EXT, 10.5, "end", fill=NAVY, halo=True)
    d.text(292, 157, "[contraseña temporal]", 9.5, "end", italic=True, fill=MUTED)
    _incl(d, c6, r, loff=(10, -4))
    _incl(d, c8, r, loff=(0, 14))
    return d.svg()


def uc_participante() -> str:
    d = D(760, 430, "uc Portal del participante")
    d.boundary(180, 34, 562, 384, "SIGEA · Portal del participante")
    a = d.actor(80, 200, "Participante")
    ys = [92, 150, 208, 266, 324, 382]
    c9 = d.usecase(330, ys[0], "Inscribirse a un evento", 180, code="CU-09")
    c10 = d.usecase(330, ys[1], "Cancelar inscripción", 180, code="CU-10")
    c11 = d.usecase(330, ys[2], "Descargar entrada con QR", 180, code="CU-11")
    c12 = d.usecase(330, ys[3], "Responder encuesta de satisfacción", 180, code="CU-12")
    c13 = d.usecase(330, ys[4], "Descargar certificado", 180, code="CU-13")
    c14 = d.usecase(330, ys[5], "Editar perfil", 180, code="CU-14")
    v = d.usecase(615, 82, "Validar cupo y choque de horario", 200, fill="#fff")
    e = d.usecase(615, 160, "Quedar en lista de espera", 200, fill="#fff")
    p = d.usecase(615, 238, "Promover al primero de la lista (FIFO)", 200, fill="#fff")
    q = d.usecase(615, 324, "Generar PDF con código QR", 200, fill="#fff")
    for c in (c9, c10, c11, c12, c13, c14):
        d.assoc(a, c)
    _incl(d, c9, v)
    _incl(d, e, c9, EXT, loff=(8, 14))
    d.text(615, 192, "[cupo lleno]", 9.5, italic=True, fill=MUTED)
    _incl(d, c10, p, loff=(0, -6))
    _incl(d, c11, q, loff=(0, -6))
    _incl(d, c13, q)
    return d.svg()


def uc_recepcion() -> str:
    d = D(760, 250, "uc Recepción")
    d.boundary(180, 34, 562, 204, "SIGEA · Panel de operación")
    a = d.actor(80, 92, "Recepción")
    c15 = d.usecase(340, 92, "Registrar asistencia (check-in QR)", 200, code="CU-15")
    c20 = d.usecase(340, 152, "Consultar inscripciones del evento", 200, code="CU-20")
    c23 = d.usecase(340, 210, "Consultar dashboard", 200, code="CU-23")
    v = d.usecase(620, 92, "Validar código, horario y estado", 200, fill="#fff")
    x = d.usecase(620, 180, "Exportar inscritos a Excel", 200, fill="#fff")
    for c in (c15, c20, c23):
        d.assoc(a, c)
    _incl(d, c15, v)
    _incl(d, x, c20, EXT, loff=(6, -4))
    return d.svg()


def uc_organizador() -> str:
    d = D(760, 520, "uc Organizador")
    d.boundary(180, 34, 562, 474, "SIGEA · Panel de operación")
    a = d.actor(80, 240, "Organizador")
    ys = [92, 152, 212, 272, 332, 392, 452, 494]
    c16 = d.usecase(330, 92, "Gestionar eventos y galería", 190, code="CU-16")
    c17 = d.usecase(330, 148, "Cambiar estado del evento", 190, code="CU-17")
    c18 = d.usecase(330, 204, "Gestionar categorías", 190, code="CU-18")
    c19 = d.usecase(330, 260, "Gestionar ponentes", 190, code="CU-19")
    c21 = d.usecase(330, 316, "Emitir certificados", 190, code="CU-21")
    c22 = d.usecase(330, 372, "Revocar certificado", 190, code="CU-22")
    c24 = d.usecase(330, 428, "Generar reportes y Excel", 190, code="CU-24")
    c25 = d.usecase(330, 482, "Consultar participantes", 190, code="CU-25")
    i1 = d.usecase(615, 82, "Subir imágenes y generar miniaturas", 200, fill="#fff")
    i2 = d.usecase(615, 168, "Validar transición del ciclo de vida", 200, fill="#fff")
    i3 = d.usecase(615, 258, "Recortar y redimensionar foto", 200, fill="#fff")
    i4 = d.usecase(615, 336, "Firmar con RSA-2048 / SHA-256", 200, fill="#fff")
    i5 = d.usecase(615, 428, "Exportar a Excel (ClosedXML)", 200, fill="#fff")
    for c in (c16, c17, c18, c19, c21, c22, c24, c25):
        d.assoc(a, c)
    _incl(d, c16, i1)
    _incl(d, c17, i2)
    _incl(d, c19, i3)
    _incl(d, c21, i4)
    _incl(d, i5, c24, EXT)
    d.note(18, 380, 140, "Hereda los casos de uso de Recepción (CU-15, CU-20, CU-23).", 9.5)
    return d.svg()


def uc_admin() -> str:
    d = D(760, 360, "uc Administración y seguridad")
    d.boundary(180, 34, 562, 314, "SIGEA · Administración")
    a = d.actor(80, 150, "Administrador")
    ys = [90, 148, 206, 264, 318]
    c26 = d.usecase(330, ys[0], "Gestionar usuarios", 180, code="CU-26")
    c27 = d.usecase(330, ys[1], "Gestionar roles y permisos", 180, code="CU-27")
    c28 = d.usecase(330, ys[2], "Consultar bitácora de auditoría", 180, code="CU-28")
    c29 = d.usecase(330, ys[3], "Consultar registro de errores", 180, code="CU-29")
    c30 = d.usecase(330, ys[4], "Generar respaldo y ver estado del sistema", 180, code="CU-30")
    r = d.usecase(610, 90, "Restablecer contraseña temporal", 190, fill="#fff")
    v = d.usecase(610, 176, "Verificar cadena de hash SHA-256", 190, fill="#fff")
    x = d.usecase(610, 246, "Exportar bitácora a Excel", 190, fill="#fff")
    p = d.usecase(610, 318, "Probar conexión y verificar el .bak", 190, fill="#fff")
    for c in (c26, c27, c28, c29, c30):
        d.assoc(a, c)
    _incl(d, r, c26, EXT)
    _incl(d, v, c28, EXT, loff=(0, -8))
    _incl(d, x, c28, EXT, loff=(0, 14))
    _incl(d, c30, p)
    d.note(22, 262, 140, "Además hereda todos los casos de uso del Organizador.", 9.5)
    return d.svg()


# =====================================================================
#  ESTRUCTURA
# =====================================================================
def paquetes() -> str:
    d = D(760, 520, "pkg Arquitectura en capas")
    X, W = 70, 600

    def capa(y, nombre, stereo, subs):
        d.package(X, y, W, 96, nombre, fill="#fff", stereo=stereo)
        w = (W - 24 - (len(subs) - 1) * 10) / len(subs)
        for i, n in enumerate(subs):
            d.package(X + 12 + i * (w + 10), y + 36, w, 44, n, fill=SOFT, tabw=min(w - 10, tw(n, 11, True) + 16))

    capa(40, "SIGEA.Web", "presentación · ASP.NET Core MVC", ["Controllers", "Areas.Admin", "Views", "Infraestructura", "wwwroot"])
    capa(160, "SIGEA.Business", "lógica de negocio", ["Servicios", "Dtos", "Validacion", "Seguridad", "Infraestructura"])
    capa(280, "SIGEA.Data", "acceso a datos · EF Core", ["SigeaDbContext", "ConexionBD", "Repositorios", "Auditoria", "Migraciones"])
    capa(400, "SIGEA.Domain", "núcleo · sin dependencias", ["Entities", "Enums", "Contracts", "Common"])
    cx = X + W / 2
    for y in (136, 256, 376):
        d.ortho([(cx, y), (cx, y + 24)], **DEP)
        d.text(cx + 10, y + 16, "«use»", 9.5, "start", fill=MUTED)
    # dependencias que saltan capas
    d.ortho([(X, 100), (44, 100), (44, 330), (X, 330)], **DEP)
    d.ortho([(X, 76), (28, 76), (28, 452), (X, 452)], **DEP)
    d.ortho([(X + W, 226), (X + W + 22, 226), (X + W + 22, 452), (X + W, 452)], **DEP)
    d.text(36, 210, "«use»", 9.5, fill=MUTED, halo=True)
    d.text(X + W + 22, 340, "«use»", 9.5, fill=MUTED, halo=True)
    return d.svg()


def clases_dominio() -> str:
    d = D(1060, 640, "class Modelo de dominio")
    s = 10
    rol = d.klass(12, 40, "Rol", ["+Nombre : string", "+Descripcion : string", "+EsSistema : bool", "+EsParticipante : bool", "+Activo : bool"], size=s)
    rp = d.klass(220, 40, "RolPermiso", ["+Modulo : Modulo"], size=s, min_w=130)
    usu = d.klass(12, 210, "Usuario", ["+NombreCompleto : string", "+Correo : string {único}", "-PasswordHash : string", "+Activo : bool",
                                      "+IntentosFallidos : int", "+BloqueadoHasta : DateTime?", "+UltimoAcceso : DateTime?", "+DebeCambiarPassword : bool"], size=s)
    par = d.klass(12, 430, "Participante", ["+Cedula : string {único}", "+Nombre : string", "+Apellido : string", "+Sexo : Sexo",
                                            "+FechaNacimiento : DateTime?", "+Telefono : string", "+Institucion : string", "+Tipo : TipoParticipante"],
                  ["+NombreCompleto() : string"], size=s)
    cat = d.klass(420, 40, "Categoria", ["+Nombre : string", "+Descripcion : string", "+Color : string", "+Icono : string", "+Activo : bool"], size=s)
    ev = d.klass(390, 205, "Evento", ["+Codigo : string {único}", "+Titulo : string", "+Descripcion : string", "+Modalidad : Modalidad",
                                     "+Lugar : string", "+EnlaceVirtual : string", "+FechaInicio : DateTime", "+FechaFin : DateTime",
                                     "+HorasAcademicas : int", "+Cupo : int", "+Estado : EstadoEvento", "+MotivoCancelacion : string"],
                 ["+ImagenPrincipal() : EventoImagen"], size=s, w=230)
    pon = d.klass(790, 40, "Ponente", ["+Nombre : string", "+Apellido : string", "+Correo : string", "+Especialidad : string",
                                      "+Institucion : string", "+Biografia : string", "+FotoRuta : string", "+FotoThumbRuta : string", "+Activo : bool"], size=s, w=200)
    ep = d.klass(790, 262, "EventoPonente", ["+Tema : string"], size=s, w=200)
    img = d.klass(790, 340, "EventoImagen", ["+Ruta : string", "+ThumbRuta : string", "+EsPrincipal : bool", "+Orden : int"], size=s, w=200)
    ins = d.klass(250, 470, "Inscripcion", ["+Estado : EstadoInscripcion", "+CodigoQR : string {único}", "+IpRegistro : string",
                                            "+FechaCheckIn : DateTime?", "+CheckInPor : Usuario [0..1]", "+FechaCancelacion : DateTime?"], size=s, w=215)
    cer = d.klass(520, 470, "Certificado", ["+Folio : string {único}", "+FechaEmision : DateTime", "+ContenidoFirmado : string", "+Firma : string",
                                            "+AlgoritmoFirma : string", "+Huella : string", "+EmitidoPor : Usuario", "+Revocado : bool", "+MotivoRevocacion : string"], size=s, w=210)
    enc = d.klass(790, 470, "Encuesta", ["+CalificacionContenido : int [1..5]", "+CalificacionPonentes : int [1..5]", "+CalificacionOrganizacion : int [1..5]",
                                         "+Satisfaccion : NivelSatisfaccion", "+Recomendaria : bool", "+Comentario : string", "+Fecha : DateTime"],
                  ["+Promedio() : double"], size=s, w=255)
    y = rp.y + 30
    d.ortho([(rp.x, y), (rol.right, y)], end="m-dia")
    d.mult(rol.right + 26, y - 6, "1"); d.mult(rp.x - 16, y - 6, "0..*")
    d.ortho([(60, rol.bottom), (60, usu.y)])
    d.mult(70, rol.bottom + 13, "1", "start"); d.mult(70, usu.y - 5, "0..*", "start")
    d.ortho([(60, usu.bottom), (60, par.y)])
    d.mult(70, usu.bottom + 13, "1", "start"); d.mult(70, par.y - 5, "0..1", "start")
    yy = ins.y + 40
    d.ortho([(par.right, yy), (ins.x, yy)])
    d.mult(par.right + 10, yy - 6, "1", "start"); d.mult(ins.x - 8, yy - 6, "0..*", "end")
    d.ortho([(470, cat.bottom), (470, ev.y)])
    d.mult(480, cat.bottom + 13, "1", "start"); d.mult(480, ev.y - 5, "0..*", "start")
    d.ortho([(415, ev.bottom), (415, ins.y)])
    d.mult(405, ev.bottom + 13, "1", "end"); d.mult(405, ins.y - 5, "0..*", "end")
    y1 = ep.y + 24
    d.ortho([(ep.x, y1), (ev.right, y1)], end="m-dia")
    d.mult(ev.right + 28, y1 - 6, "1"); d.mult(ep.x - 16, y1 - 6, "0..*")
    y2 = img.y + 30
    d.ortho([(img.x, y2), (ev.right, y2)], end="m-dia")
    d.mult(ev.right + 28, y2 - 6, "1"); d.mult(img.x - 16, y2 - 6, "0..*")
    d.ortho([(890, pon.bottom), (890, ep.y)])
    d.mult(900, pon.bottom + 13, "1", "start"); d.mult(900, ep.y - 5, "0..*", "start")
    y3 = cer.y + 40
    d.ortho([(ins.right, y3), (cer.x, y3)])
    d.mult(ins.right + 8, y3 - 6, "1", "start"); d.mult(cer.x - 8, y3 - 6, "0..1", "end")
    d.ortho([(440, ins.y), (440, 452), (915, 452), (915, enc.y)])
    d.mult(450, ins.y - 5, "1", "start"); d.mult(925, enc.y - 5, "0..1", "start")
    d.note(232, 300, 148, "Para publicar, un evento necesita al menos 2 imágenes (RN-04).", 9.5)
    return d.svg()


def clases_base() -> str:
    d = D(800, 600, "class Clases base y enumeraciones")
    s = 10
    base = d.klass(295, 40, "EntidadBase", ["+Id : int", "+FechaCreacion : DateTime", "+CreadoPorId : int?", "+FechaModificacion : DateTime?", "+ModificadoPorId : int?"],
                   stereo="abstract", italic=True, size=s, w=210)
    hijos = ["Participante", "Evento", "Inscripcion", "Usuario", "Rol", "Categoria", "Ponente"]
    xs = [20 + i * 108 for i in range(7)]
    cajas = [d.klass(x, 212, n, [], size=s, w=96, head=PRI100, headtext=NAVY) for x, n in zip(xs, hijos)]
    d.path([(base.cx, base.bottom), (base.cx, 186)], start="m-tri")
    d.path([(cajas[0].cx, 186), (cajas[-1].cx, 186)])
    for c in cajas:
        d.path([(c.cx, 186), (c.cx, c.y)])
    des = d.klass(500, 296, "IDesactivable", ["+Activo : bool"], stereo="interface", size=s, head=GOLD, w=150)
    d.path([(cajas[3].cx, 272), (cajas[6].cx, 272)], dash="6 4")
    for c in cajas[3:]:
        d.path([(c.cx, c.bottom), (c.cx, 272)], dash="6 4")
    d.path([(des.cx, 272), (des.cx, des.y)], end="m-tri", dash="6 4")
    d.text(des.right + 8, 330, "baja lógica:", 9.5, "start", fill=MUTED)
    d.text(des.right + 8, 343, "no se eliminan", 9.5, "start", fill=MUTED)
    enums = [
        ("EstadoEvento", ["Borrador = 1", "Publicado = 2", "EnCurso = 3", "Finalizado = 4", "Cancelado = 5"]),
        ("EstadoInscripcion", ["Confirmada = 1", "ListaEspera = 2", "Cancelada = 3", "Asistio = 4", "Ausente = 5"]),
        ("Modalidad", ["Presencial = 1", "Virtual = 2", "Hibrido = 3"]),
        ("TipoParticipante", ["Estudiante = 1", "Docente = 2", "Administrativo = 3", "Externo = 4"]),
        ("Sexo", ["Masculino = 1", "Femenino = 2", "NoIndica = 3"]),
        ("NivelSatisfaccion", ["MuyInsatisfecho = 1", "Insatisfecho = 2", "Neutral = 3", "Satisfecho = 4", "MuySatisfecho = 5"]),
    ]
    x = 20
    for nombre, lits in enums:
        w = max(110, tw(nombre, 11, True) + 20)
        d.klass(x, 380, nombre, lits, stereo="enumeration", size=9.5, w=w, head=GOLD50, headtext=NAVY)
        x += w + 10
    d.klass(20, 520, "Modulo", ["Dashboard, Usuarios, Roles, Categorias, Ponentes, Eventos,", "Inscripciones, Asistencia, Certificados, Reportes, Auditoria, Participantes"],
            stereo="enumeration", size=9.5, head=GOLD50, headtext=NAVY)
    d.klass(410, 520, "AccionAuditoria", ["INSERT, UPDATE, DELETE, LOGIN, LOGIN_FALLIDO, LOGOUT,", "AUTORIZAR, CHECKIN, EMITIR, REVOCAR, EXPORTAR, RESPALDO"],
            stereo="enumeration", size=9.5, head=GOLD50, headtext=NAVY)
    return d.svg()


def clases_bitacoras() -> str:
    d = D(760, 310, "class Bitácoras inmutables")
    s = 10
    au = d.klass(20, 40, "AuditLog", ["+Id : long", "+Tabla : string", "+RegistroId : string", "+Accion : string", "+UsuarioId : int?", "+UsuarioNombre : string",
                                       "+Fecha : DateTime", "+Ip : string", "+ValoresAnteriores : json", "+ValoresNuevos : json", "+HashAnterior : string", "+Hash : string"], size=s, w=200)
    reg = d.klass(275, 40, "RegistradorAuditoria", ["-hasher : ICryptoService"], ["+Encadenar(log) : void", "+VerificarCadenaAsync() : (bool, long?, int)"], size=s, w=235)
    itc = d.klass(275, 170, "AuditoriaInterceptor", [], ["+SavingChangesAsync(...)", "+SavedChangesAsync(...)"], stereo="SaveChangesInterceptor", size=s, w=235)
    er = d.klass(550, 40, "ErrorLog", ["+Id : long", "+Referencia : string", "+Fecha : DateTime", "+Tipo : string", "+Mensaje : string", "+StackTrace : string",
                                        "+Ruta : string", "+Metodo : string", "+Usuario : string", "+Ip : string"], size=s, w=190)
    d.ortho([(reg.cx, itc.y), (reg.cx, reg.bottom)], **DEP)
    d.text(reg.cx + 8, (itc.y + reg.bottom) / 2 + 4, "«use»", 9.5, "start", fill=MUTED)
    d.ortho([(reg.x, 100), (au.right, 100)], **DEP)
    d.text((au.right + reg.x) / 2, 94, "«create»", 9.5, fill=MUTED, halo=True)
    d.note(275, 252, 235, "Hash = SHA-256(HashAnterior + datos). Si se borra o altera un registro, la cadena se rompe y se detecta.", 9.5)
    d.note(550, 250, 190, "Lo escribe ErrorLogService con un contexto nuevo, aun si la petición falló.", 9.5)
    return d.svg()


def clases_cripto() -> str:
    d = D(800, 470, "class Contrato criptográfico (programación por interfaces)")
    s = 10
    i = d.klass(285, 40, "ICryptoService", ["+Algoritmo : string {readOnly}"], ["+Transformar(entrada : string) : string", "+Verificar(entrada : string, transformado : string) : bool"],
                stereo="interface", size=s, head=GOLD, w=290)
    p = d.klass(20, 236, "Pbkdf2PasswordService", ["-Iteraciones = 210 000", "-Sal aleatoria por hash"], ["+Transformar(...) : string", "+Verificar(...) : bool"], size=s, w=210)
    r = d.klass(295, 236, "RsaFirmaDigitalService", ["-_rsa : RSA (2048 bits)", "-carpeta de llaves privada"], ["+Transformar(...) : string", "+Verificar(...) : bool", "+Dispose() : void"], size=s, w=230)
    h = d.klass(590, 236, "Sha256IntegridadService", ["+Algoritmo = \"SHA-256\""], ["+Transformar(...) : string", "+Verificar(...) : bool"], size=s, w=190)
    d.path([(i.cx, i.bottom), (i.cx, 200)], start="m-tri", dash="6 4")
    d.path([(p.cx, 200), (h.cx, 200)], dash="6 4")
    for c in (p, r, h):
        d.path([(c.cx, 200), (c.cx, c.y)], dash="6 4")
    for c, k in ((p, "\"password\""), (r, "\"firma\""), (h, "\"integridad\"")):
        d.text(c.cx + 6, 224, f"clave {k}", 9.5, "start", fill=MUTED)
    auth = d.klass(20, 400, "AuthService", [], size=s, head=PRI100, headtext=NAVY, w=110)
    usr = d.klass(140, 400, "UsuarioService", [], size=s, head=PRI100, headtext=NAVY, w=120)
    cert = d.klass(370, 400, "CertificadoService", [], size=s, head=PRI100, headtext=NAVY, w=150)
    regi = d.klass(610, 400, "RegistradorAuditoria", [], size=s, head=PRI100, headtext=NAVY, w=160)
    for c, t in ((auth, p), (usr, p), (cert, r), (regi, h)):
        d.ortho([(c.cx, c.y), (c.cx, t.bottom)], **DEP) if abs(c.cx - t.cx) < 60 else d.connect(c, t, **DEP)
    d.connect(cert, h, **DEP, via=[(560, 384)])
    d.text(560, 372, "«use»", 9.5, fill=MUTED, halo=True)
    d.note(600, 40, 180, "Estrategia + inversión de dependencias: cada servicio pide el contrato por clave y nunca conoce el algoritmo concreto.", 9.5)
    return d.svg()


def componentes() -> str:
    d = D(800, 470, "cmp Componentes")
    nav = d.component(20, 46, 150, 74, "Navegador web", stereo="cliente", detalle=["Bootstrap · Chart.js", "html5-qrcode"])
    d.package(210, 34, 570, 132, "SIGEA.Web", fill="#fff")
    mvc = d.component(224, 70, 130, 82, "Controladores MVC", detalle=["Home, Cuenta, Portal,", "Verificar, Admin/*"])
    mid = d.component(368, 70, 130, 82, "Middlewares", detalle=["Errores, cabeceras,", "rate limiting, CSRF"])
    d.component(512, 70, 120, 82, "Seguridad", detalle=["Cookies, permisos", "por módulo"])
    d.component(646, 70, 120, 82, "Health checks", detalle=["/health", "/health/live"])
    d.package(210, 192, 570, 132, "SIGEA.Business", fill="#fff")
    srv = d.component(224, 236, 150, 78, "Servicios de negocio", detalle=["Evento, Inscripción,", "Certificado, Auth…"])
    cry = d.component(388, 236, 120, 78, "Criptografía", detalle=["ICryptoService ×3"])
    doc = d.component(522, 236, 120, 78, "Documentos", detalle=["PDF (QuestPDF)", "QR · Excel"])
    imgc = d.component(656, 236, 110, 78, "Imágenes", detalle=["SkiaSharp", "miniaturas"])
    d.package(210, 350, 400, 106, "SIGEA.Data", fill="#fff")
    d.component(224, 384, 130, 60, "SigeaDbContext", stereo=None, detalle=["EF Core 10"])
    d.component(366, 384, 110, 60, "ConexionBD", stereo=None, detalle=["prueba · respaldo"])
    aud = d.component(488, 384, 110, 60, "Auditoría", stereo=None, detalle=["interceptor + hash"])
    d.database(705, 372, 110, 80, "SQL Server", "LocalDB / 2022")
    d.connect(nav, mvc, end="m-open", label="HTTPS", loff=(0, -6))
    d.ortho([(270, 152), (270, 236)], **DEP)
    d.ortho([(433, 152), (433, 178), (330, 178), (330, 236)], **DEP)
    d.ortho([(374, 275), (388, 275)], **DEP)
    d.ortho([(350, 236), (350, 222), (711, 222), (711, 236)], **DEP)
    d.ortho([(582, 222), (582, 236)], **DEP)
    d.ortho([(270, 314), (270, 384)], **DEP)
    d.ortho([(543, 384), (543, 340), (448, 340), (448, 314)], **DEP)
    d.ortho([(610, 412), (650, 412)], end="m-open", label="TDS 1433", lpos=(628, 404), lsize=9.5)
    d.text(600, 216, "«use»", 9.5, fill=MUTED, halo=True)
    return d.svg()


def despliegue() -> str:
    d = D(800, 430, "deployment Producción con Docker Compose")
    d.node(16, 60, 150, 110, "PC o celular", stereo="device")
    d.artifact(34, 118, 114, 40, "Navegador", stereo="execution env.")
    d.node(200, 34, 584, 384, "Servidor Linux x64 (VPS)", stereo="device")
    d.node(222, 100, 170, 100, "Proxy inverso", stereo="execution env.", fill="#fff")
    d.text(307, 178, "Traefik (Dokploy) o Caddy", 9.5, fill=MUTED)
    d.text(307, 192, "TLS · puertos 80/443", 9.5, fill=MUTED)
    d.node(420, 100, 170, 150, "Contenedor sigea", stereo="container", fill="#fff")
    d.artifact(436, 160, 138, 40, "SIGEA.Web.dll", stereo="artifact")
    d.text(505, 222, "aspnet:10.0 · puerto 8080", 9.5, fill=MUTED)
    d.text(505, 236, "usuario sin privilegios", 9.5, fill=MUTED)
    d.node(614, 100, 156, 150, "Contenedor sqlserver", stereo="container", fill="#fff")
    d.artifact(630, 160, 124, 40, "Base SIGEA", stereo="database")
    d.text(692, 222, "mssql 2022 · Express", 9.5, fill=MUTED)
    vols = [("appdata", "llaves RSA + Data Protection"), ("uploads", "imágenes"), ("respaldos", ".bak"), ("sqldata", "archivos de la BD")]
    for k, (n, t) in enumerate(vols):
        d.database(284 + k * 140, 300, 124, 62, n, t)
    d.ortho([(166, 120), (222, 140)], end="m-open", label="HTTPS 443", lpos=(194, 118), lsize=9.5)
    d.ortho([(392, 150), (420, 150)], end="m-open", label="HTTP", lpos=(406, 142), lsize=9.5)
    d.ortho([(590, 175), (614, 175)], end="m-open", label="TDS", lpos=(602, 167), lsize=9.5)
    for (x1, x2) in ((284, 450), (424, 490), (564, 560), (564, 650), (704, 700)):
        d.path([(x1, 300), (x2, 250)], dash="4 3")
    d.text(500, 405, "Volúmenes con nombre (persisten entre despliegues)", 10, fill=MUTED)
    return d.svg()


# =====================================================================
#  SECUENCIA
# =====================================================================
def seq_login() -> str:
    s = Seq([("actor", "Usuario"), ("obj", ":CuentaController"), ("obj", ":AuthService"), ("obj", "«password» PBKDF2"), ("db", "SigeaDbContext"), ("obj", ":AuditoriaService")],
            frame="sd CU-06 Iniciar sesión", min_gap=112)
    s.msg(0, 1, "POST /cuenta/login").act(1)
    s.msg(1, 2, "LoginAsync(dto)").act(2)
    s.msg(2, 4, "usuario por correo")
    s.ret(4, 2, "usuario")
    s.frag("alt", "[BloqueadoHasta > ahora]", (1, 5))
    s.ret(2, 1, "Falla: «intente en N minutos»")
    s.else_("[contraseña incorrecta]")
    s.msg(2, 3, "Verificar(clave, hash)")
    s.ret(3, 2, "false")
    s.self_(2, "IntentosFallidos++ (≥ 5 → bloquear 15 min)")
    s.msg(2, 5, "Registrar(LOGIN_FALLIDO)")
    s.ret(2, 1, "Falla: mensaje genérico")
    s.else_("[credenciales válidas y cuenta activa]")
    s.msg(2, 4, "intentos = 0, UltimoAcceso")
    s.msg(2, 5, "Registrar(LOGIN)")
    s.ret(2, 1, "Ok(UsuarioSesion)")
    s.end()
    s.deact(2)
    s.self_(1, "SignInAsync(cookie, 2 h)")
    s.ret(1, 0, "302 → panel, portal o cambio de clave")
    s.deact(1)
    return s.render()


def seq_inscripcion() -> str:
    s = Seq([("actor", "Participante"), ("obj", ":PortalController"), ("obj", ":InscripcionService"), ("db", "SigeaDbContext")],
            frame="sd CU-09 Inscribirse a un evento", min_gap=150)
    s.msg(0, 1, "POST /portal/inscribirse/{eventoId}").act(1)
    s.msg(1, 2, "InscribirAsync(eventoId, participanteId, ip)").act(2)
    s.msg(2, 3, "evento + inscripciones")
    s.ret(3, 2, "evento")
    s.frag("alt", "[no abierto, ya inscrito o choque de horario]", (1, 3))
    s.ret(2, 1, "Falla(motivo)")
    s.else_("[válido]")
    s.self_(2, "ocupados = Confirmadas + Asistió")
    s.frag("alt", "[ocupados < Cupo]", (2, 3))
    s.self_(2, "Estado = Confirmada")
    s.else_("[cupo lleno]")
    s.self_(2, "Estado = ListaEspera")
    s.end()
    s.self_(2, "CodigoQR = 24 bytes aleatorios (hex)")
    s.msg(2, 3, "SaveChanges()  → bitácora INSERT")
    s.ret(2, 1, "Ok(inscripción, mensaje)")
    s.end()
    s.deact(2)
    s.ret(1, 0, "302 → /portal/entrada/{id}")
    s.deact(1)
    return s.render()


def seq_checkin() -> str:
    s = Seq([("actor", "Recepción"), ("boundary", "checkin.js"), ("obj", ":AsistenciaController"), ("obj", ":InscripcionService"), ("db", "SigeaDbContext")],
            frame="sd CU-15 Registrar asistencia con QR")
    s.msg(0, 1, "muestra la entrada a la cámara")
    s.self_(1, "html5-qrcode decodifica")
    s.msg(1, 2, "POST Registrar(codigo) + token CSRF", "async").act(2)
    s.msg(2, 3, "CheckInAsync(codigo, usuarioId)").act(3)
    s.msg(3, 4, "inscripción por CodigoQR")
    s.ret(4, 3, "inscripción + evento")
    s.frag("alt", "[inválido, fuera de horario, ya asistió o en lista de espera]", (1, 4))
    s.ret(3, 2, "ResultadoCheckIn(falla)")
    s.else_("[válido]")
    s.self_(3, "Estado = Asistio; FechaCheckIn; CheckInPor")
    s.frag("opt", "[evento Publicado]", (3, 4))
    s.self_(3, "Evento.Estado = EnCurso")
    s.end()
    s.msg(3, 4, "SaveChanges() + bitácora CHECKIN")
    s.ret(3, 2, "ResultadoCheckIn(éxito)")
    s.end()
    s.deact(3)
    s.ret(2, 1, "JSON {exito, mensaje, tipo}")
    s.deact(2)
    s.ret(1, 0, "tarjeta verde/amarilla/roja + sonido")
    return s.render()


def seq_certificado() -> str:
    s = Seq([("actor", "Organizador"), ("obj", ":CertificadoService"), ("obj", "«firma» RSA"), ("obj", "«integridad» SHA-256"), ("db", "SigeaDbContext"), ("actor", "Verificador")],
            frame="sd CU-21 / CU-04 Emitir y verificar certificado", min_gap=118)
    s.msg(0, 1, "EmitirMasivoAsync(eventoId)").act(1)
    s.msg(1, 4, "inscripciones Asistió sin certificado")
    s.ret(4, 1, "pendientes")
    s.frag("loop", "[por cada inscripción pendiente]", (1, 4))
    s.self_(1, "json = ContenidoCanonico(...)")
    s.msg(1, 2, "Transformar(json)")
    s.ret(2, 1, "firma Base64")
    s.msg(1, 3, "Transformar(json)")
    s.ret(3, 1, "huella hex")
    s.self_(1, "Folio = SIGEA-AAAA-NNNNNN")
    s.end()
    s.msg(1, 4, "SaveChanges() + bitácora EMITIR")
    s.ret(1, 0, "«Se emitieron N certificados»")
    s.deact(1)
    s.gap(6)
    s.msg(5, 1, "GET /verificar/{folio}").act(1)
    s.msg(1, 4, "certificado + inscripción + evento")
    s.msg(1, 2, "Verificar(ContenidoFirmado, Firma)")
    s.msg(1, 3, "Verificar(ContenidoFirmado, Huella)")
    s.self_(1, "comparar con ContenidoCanonico(datos actuales)")
    s.frag("alt", "[firma inválida o datos distintos]", (1, 5))
    s.ret(1, 5, "ALTERADO + diferencias")
    s.else_("[Revocado]")
    s.ret(1, 5, "REVOCADO + motivo")
    s.else_("[todo coincide]")
    s.ret(1, 5, "VÁLIDO")
    s.end()
    s.deact(1)
    return s.render()


def seq_error() -> str:
    s = Seq([("actor", "Usuario"), ("obj", ":ManejadorErrores"), ("obj", ":Controlador"), ("obj", ":ErrorLogService"), ("db", "ErrorLogs")],
            frame="sd Control global de errores")
    s.msg(0, 1, "petición HTTP").act(1)
    s.msg(1, 2, "next(context)")
    s.ret(2, 1, "excepción no controlada")
    s.msg(1, 3, "RegistrarAsync(ex, ruta, método, usuario, ip)").act(3)
    s.self_(3, "Referencia = 8 caracteres hex")
    s.msg(3, 4, "INSERT (contexto nuevo)")
    s.ret(3, 1, "referencia")
    s.deact(3)
    s.ret(1, 0, "302 → /error/500?ref=XXXXXXXX")
    s.deact(1)
    return s.render()


# =====================================================================
#  ESTADOS
# =====================================================================
def est_evento() -> str:
    d = D(800, 340, "stm Evento")
    i = d.initial(40, 110)
    bor = d.state(90, 88, 130, 44, "Borrador")
    pub = d.state(320, 88, 130, 44, "Publicado")
    cur = d.state(550, 88, 130, 44, "En curso")
    fin = d.state(550, 220, 130, 44, "Finalizado")
    can = d.state(320, 220, 130, 44, "Cancelado", fill=RED50, stroke=RED)
    d.final(745, 242)
    d.final(385, 312)
    d.connect(i, bor, end="m-open")
    d.ortho([(220, 104), (320, 104)], end="m-open", label="publicar [≥ 2 imágenes]", lpos=(270, 96), lsize=9.5)
    d.ortho([(320, 120), (220, 120)], end="m-open", label="a borrador [sin inscritos]", lpos=(270, 136), lsize=9.5)
    d.ortho([(450, 110), (550, 110)], end="m-open", label="check-in o iniciar", lpos=(500, 102), lsize=9.5)
    d.ortho([(640, 132), (640, 220)], end="m-open", label="finalizar", lpos=(646, 180), anchor="start", lsize=9.5)
    d.ortho([(155, 132), (155, 242), (320, 242)], end="m-open", label="cancelar [motivo]", lpos=(162, 200), anchor="start", lsize=9.5)
    d.ortho([(385, 132), (385, 220)], end="m-open", label="cancelar [motivo]", lpos=(378, 196), anchor="end", lsize=9.5)
    d.ortho([(575, 132), (575, 172), (430, 172), (430, 220)], end="m-open", label="cancelar [motivo]", lpos=(505, 166), lsize=9.5)
    d.ortho([(680, 242), (735, 242)], end="m-open")
    d.ortho([(385, 264), (385, 302)], end="m-open")
    d.note(18, 272, 150, "Finalizado y Cancelado son terminales: ya no admiten cambios.", 9.5)
    d.note(530, 282, 250, "Al finalizar: Confirmada → Ausente y lista de espera → Cancelada.", 9.5)
    return d.svg()


def est_inscripcion() -> str:
    d = D(800, 350, "stm Inscripción")
    i = d.initial(40, 170)
    d.decision(100, 170)
    con = d.state(200, 60, 150, 44, "Confirmada", fill=GREEN50, stroke=GREEN)
    esp = d.state(200, 250, 150, 44, "Lista de espera", fill=GOLD50, stroke=GOLD)
    asi = d.state(480, 20, 130, 44, "Asistió", fill=GREEN50, stroke=GREEN)
    aus = d.state(480, 110, 130, 44, "Ausente")
    can = d.state(480, 250, 130, 44, "Cancelada", fill=RED50, stroke=RED)
    d.final(730, 170)
    d.ortho([(48, 170), (87, 170)], end="m-open")
    d.ortho([(100, 157), (100, 82), (200, 82)], end="m-open", label="[hay cupo]", lpos=(150, 74), lsize=9.5)
    d.ortho([(100, 183), (100, 272), (200, 272)], end="m-open", label="[cupo lleno]", lpos=(150, 264), lsize=9.5)
    d.ortho([(275, 250), (275, 104)], end="m-open", label="se libera un cupo (FIFO)", lpos=(282, 180), anchor="start", lsize=9.5)
    d.ortho([(350, 66), (400, 66), (400, 42), (480, 42)], end="m-open", label="check-in QR", lpos=(440, 36), lsize=9.5)
    d.ortho([(350, 82), (450, 82), (450, 132), (480, 132)], end="m-open", label="finaliza sin check-in", lpos=(456, 102), anchor="start", lsize=9.5)
    d.ortho([(350, 98), (420, 98), (420, 262), (480, 262)], end="m-open", label="cancelar / evento cancelado", lpos=(414, 220), anchor="end", lsize=9.5)
    d.ortho([(350, 282), (480, 282)], end="m-open", label="cancelar / evento cerrado", lpos=(415, 298), lsize=9.5)
    for s in (asi, aus, can):
        d.ortho([(s.right, s.cy), (690, s.cy), (690, 170), (720, 170)], end="m-open")
    d.note(520, 306, 230, "Solo «Asistió» habilita la encuesta y el certificado.", 9.5)
    return d.svg()


def est_certificado() -> str:
    d = D(800, 190, "stm Certificado")
    i = d.initial(40, 80)
    d.state(250, 58, 160, 44, "Vigente (VÁLIDO)", fill=GREEN50, stroke=GREEN)
    d.state(530, 58, 140, 44, "Revocado", fill=RED50, stroke=RED)
    d.state(530, 128, 170, 40, "ALTERADO (detectado)", fill=GOLD50, stroke=GOLD)
    d.final(745, 80)
    d.ortho([(48, 80), (250, 80)], end="m-open", label="emitir", lpos=(150, 72), lsize=9.5)
    d.text(150, 96, "[asistió y evento finalizado]", 9.5, italic=True, fill=MUTED)
    d.ortho([(410, 80), (530, 80)], end="m-open", label="revocar [motivo ≥ 10]", lpos=(470, 72), lsize=9.5)
    d.ortho([(330, 102), (330, 148), (530, 148)], end="m-open", label="datos modificados en la BD", lpos=(430, 142), lsize=9.5)
    d.ortho([(670, 80), (735, 80)], end="m-open")
    d.note(40, 126, 230, "ALTERADO no se guarda: lo calcula la verificación pública al comparar la firma con los datos actuales.", 9.5)
    return d.svg()


# =====================================================================
#  ACTIVIDAD
# =====================================================================
def act_ciclo() -> str:
    d = D(800, 780, "act Ciclo completo de un evento")
    lanes = [("Organizador", 220), ("Participante", 200), ("Recepción", 170), ("SIGEA", 196)]
    d.lanes(8, 34, 736, lanes)
    xo, xp, xr, xs = 118, 328, 513, 696
    n = d.initial(xo, 78)
    a1 = d.action(xo, 124, "Crear evento en Borrador (datos, ponentes, ≥ 2 imágenes)", 190)
    a2 = d.action(xo, 190, "Publicar evento", 150)
    v1 = d.decision(xs, 190)
    a2b = d.action(xs, 250, "Mostrar en el catálogo público", 170, fill=PRI50)
    p1 = d.action(xp, 250, "Buscar y ver el detalle del evento", 170)
    p2 = d.action(xp, 312, "Inscribirse", 140)
    v2 = d.decision(xs, 312)
    s1 = d.action(xs, 372, "Confirmar y generar QR", 160, fill=PRI50)
    s2 = d.action(xs, 436, "Agregar a lista de espera", 160, fill=GOLD50)
    p3 = d.action(xp, 404, "Descargar entrada PDF con QR", 170)
    r1 = d.action(xr, 480, "Escanear QR el día del evento", 150)
    s3 = d.action(xs, 480, "Validar y marcar «Asistió»", 160, fill=PRI50)
    o3 = d.action(xo, 544, "Finalizar evento", 150)
    s4 = d.action(xs, 544, "Inscritos sin check-in → «Ausente»", 170, fill=PRI50)
    d.bar(230, 600, 340)
    o4 = d.action(xo, 648, "Emitir certificados firmados", 170)
    p4 = d.action(xp, 648, "Responder encuesta", 150)
    d.bar(230, 696, 340)
    p5 = d.action(xp, 740, "Descargar certificado y compartir el folio", 210)
    e = d.final(xr + 20, 740)
    d.connect(n, a1, end="m-open")
    d.connect(a1, a2, end="m-open")
    d.ortho([(a2.right, 190), (v1.x, 190)], end="m-open")
    d.ortho([(v1.cx, v1.y), (v1.cx, 154), (xo + 70, 154), (xo + 70, a1.bottom)], end="m-open", label="[< 2 imágenes] rechazar", lpos=(xs - 4, 149), anchor="end", lsize=9.5)
    d.ortho([(v1.cx, v1.bottom), (v1.cx, a2b.y)], end="m-open", label="[≥ 2]", lpos=(xs + 6, 222), anchor="start", lsize=9.5)
    d.ortho([(a2b.x, 250), (p1.right, 250)], end="m-open")
    d.connect(p1, p2, end="m-open")
    d.ortho([(p2.right, 312), (v2.x, 312)], end="m-open")
    d.ortho([(v2.cx, v2.bottom), (v2.cx, s1.y)], end="m-open", label="[hay cupo]", lpos=(xs + 6, 346), anchor="start", lsize=9.5)
    d.ortho([(v2.right, 312), (xs + 92, 312), (xs + 92, 436), (s2.right, 436)], end="m-open", label="[lleno]", lpos=(xs + 88, 306), anchor="end", lsize=9.5)
    d.ortho([(xs - 50, s2.y), (xs - 50, s1.bottom)], end="m-open", label="cupo liberado", lpos=(xs - 56, 410), anchor="end", lsize=9)
    d.ortho([(s1.x, 372), (xp + 40, 372), (xp + 40, p3.y)], end="m-open")
    d.ortho([(xp, p3.bottom), (xp, 480), (r1.x, 480)], end="m-open")
    d.ortho([(r1.right, 480), (s3.x, 480)], end="m-open")
    d.ortho([(s3.cx, s3.bottom), (s3.cx, 510), (xo, 510), (xo, o3.y)], end="m-open")
    d.ortho([(o3.right, 544), (s4.x, 544)], end="m-open")
    d.ortho([(s4.cx, s4.bottom), (s4.cx, 574), (230, 574), (230, 597)], end="m-open")
    d.ortho([(xo, 603), (xo, o4.y)], end="m-open")
    d.ortho([(xp, 603), (xp, p4.y)], end="m-open")
    d.ortho([(xo, o4.bottom), (xo, 693)], end="m-open")
    d.ortho([(xp, p4.bottom), (xp, 693)], end="m-open")
    d.ortho([(xp, 699), (xp, p5.y)], end="m-open")
    d.ortho([(p5.right, 740), (e.x, 740)], end="m-open")
    return d.svg()


def act_cancelacion() -> str:
    d = D(800, 430, "act CU-10 Cancelar inscripción y promover la lista de espera")
    xs = 400
    n = d.initial(xs, 56)
    a = d.action(xs, 100, "Participante pulsa «Cancelar inscripción»", 260)
    v1 = d.decision(xs, 150)
    err = d.action(650, 150, "Mostrar «no se puede cancelar»", 200, fill=RED50, stroke=RED)
    f1 = d.final(650, 200)
    b = d.action(xs, 204, "Estado = Cancelada; FechaCancelacion = ahora", 280)
    v2 = d.decision(xs, 256)
    c = d.action(xs, 312, "Buscar la inscripción más antigua en lista de espera (FIFO)", 330)
    v3 = d.decision(xs, 362)
    p = d.action(645, 362, "Pasar a «Confirmada» y avisar en el mensaje", 230, fill=GREEN50, stroke=GREEN)
    g = d.action(150, 362, "Guardar cambios (bitácora UPDATE)", 220, fill=PRI50)
    d.final(150, 410)
    d.connect(n, a, end="m-open"); d.connect(a, v1, end="m-open")
    d.ortho([(v1.right, 150), (err.x, 150)], end="m-open", label="[no cancelable]", lpos=(480, 142), lsize=9.5)
    d.ortho([(650, err.bottom), (650, 190)], end="m-open")
    d.ortho([(xs, v1.bottom), (xs, b.y)], end="m-open", label="[Confirmada o en espera y evento abierto]", lpos=(xs + 8, 180), anchor="start", lsize=9.5)
    d.ortho([(xs, b.bottom), (xs, v2.y)], end="m-open")
    d.ortho([(xs, v2.bottom), (xs, c.y)], end="m-open", label="[estaba Confirmada: libera cupo]", lpos=(xs + 8, 284), anchor="start", lsize=9.5)
    d.ortho([(v2.x, 256), (150, 256), (150, g.y)], end="m-open", label="[estaba en espera]", lpos=(270, 250), lsize=9.5)
    d.ortho([(xs, c.bottom), (xs, v3.y)], end="m-open")
    d.ortho([(v3.right, 362), (p.x, 362)], end="m-open", label="[existe]", lpos=(470, 356), lsize=9.5)
    d.ortho([(v3.x, 362), (g.right, 362)], end="m-open", label="[lista vacía]", lpos=(330, 356), lsize=9.5)
    d.ortho([(p.cx, p.bottom), (p.cx, 398), (240, 398), (240, g.bottom)], end="m-open")
    d.ortho([(150, g.bottom), (150, 400)], end="m-open")
    d.note(18, 60, 210, "Un participante solo puede cancelar sus propias inscripciones (control de acceso por objeto, OWASP A01).", 9.5)
    return d.svg()


def act_login() -> str:
    d = D(800, 460, "act CU-06 Inicio de sesión con bloqueo temporal")
    x = 330
    n = d.initial(x, 50)
    a = d.action(x, 92, "Ingresar correo y contraseña", 220)
    v0 = d.decision(x, 140)
    gen = d.action(620, 140, "Mensaje genérico (no revela si el correo existe)", 230)
    v1 = d.decision(x, 190)
    msg = d.action(620, 190, "Mostrar minutos restantes de bloqueo", 230, fill=GOLD50, stroke=GOLD)
    c = d.action(x, 240, "Verificar contraseña con PBKDF2", 240)
    v2 = d.decision(x, 290)
    ok = d.action(620, 290, "Reiniciar intentos, crear cookie y redirigir según el rol", 230, fill=GREEN50, stroke=GREEN)
    inc = d.action(110, 290, "IntentosFallidos++", 160, fill=RED50, stroke=RED)
    v3 = d.decision(110, 342)
    blq = d.action(110, 392, "Bloquear 15 minutos y avisar", 190, fill=RED50, stroke=RED)
    gen2 = d.action(x, 372, "Mensaje genérico", 160)
    f = d.final(x, 432)
    d.connect(n, a, end="m-open"); d.connect(a, v0, end="m-open")
    d.ortho([(v0.right, 140), (gen.x, 140)], end="m-open", label="[correo inválido o inexistente]", lpos=(420, 132), lsize=9.5)
    d.ortho([(x, v0.bottom), (x, v1.y)], end="m-open")
    d.text(x - 18, 186, "¿bloqueada?", 9.5, "end", fill=MUTED)
    d.ortho([(v1.right, 190), (msg.x, 190)], end="m-open", label="[sí]", lpos=(420, 184), lsize=9.5)
    d.ortho([(x, v1.bottom), (x, c.y)], end="m-open", label="[no]", lpos=(x + 8, 214), anchor="start", lsize=9.5)
    d.ortho([(x, c.bottom), (x, v2.y)], end="m-open")
    d.ortho([(v2.right, 290), (ok.x, 290)], end="m-open", label="[correcta]", lpos=(420, 284), lsize=9.5)
    d.ortho([(v2.x, 290), (inc.right, 290)], end="m-open", label="[incorrecta]", lpos=(250, 284), lsize=9.5)
    d.ortho([(110, inc.bottom), (110, v3.y)], end="m-open")
    d.ortho([(110, v3.bottom), (110, blq.y)], end="m-open", label="[≥ 5]", lpos=(118, 368), anchor="start", lsize=9.5)
    d.ortho([(v3.right, 342), (230, 342), (230, 372), (gen2.x, 372)], end="m-open", label="[< 5]", lpos=(236, 336), anchor="start", lsize=9.5)
    d.ortho([(x, gen2.bottom), (x, f.y)], end="m-open")
    d.ortho([(110, blq.bottom), (110, 432), (f.x, 432)], end="m-open")
    for s in (gen, msg, ok):
        d.path([(s.right, s.cy), (770, s.cy)])
    d.ortho([(770, 140), (770, 432), (f.right, 432)], end="m-open")
    return d.svg()


# =====================================================================
#  ENTIDAD-RELACIÓN
# =====================================================================
def er() -> str:
    d = D(1060, 700, "ER Modelo relacional (SQL Server, 14 tablas)")
    s = 9.5
    roles = d.entity(12, 40, "Roles", [("PK", "Id", "int"), ("UQ", "Nombre", "nvarchar(50)"), ("", "EsSistema", "bit"), ("", "EsParticipante", "bit"), ("", "Activo", "bit")], size=s, w=190)
    rp = d.entity(12, 190, "RolPermisos", [("PK", "Id", "int"), ("FK", "RolId", "int"), ("", "Modulo", "int")], size=s, w=190)
    usu = d.entity(240, 40, "Usuarios", [("PK", "Id", "int"), ("UQ", "Correo", "nvarchar(150)"), ("", "PasswordHash", "nvarchar(300)"), ("FK", "RolId", "int"),
                                         ("", "Activo", "bit"), ("", "IntentosFallidos", "int"), ("", "BloqueadoHasta", "datetime2")], size=s, w=210)
    par = d.entity(240, 250, "Participantes", [("PK", "Id", "int"), ("FK", "UsuarioId", "int · único"), ("UQ", "Cedula", "nvarchar(20)"), ("", "Nombre / Apellido", "nvarchar(60)"),
                                                ("", "Sexo · Tipo", "int"), ("", "FechaNacimiento", "datetime2")], size=s, w=210)
    cat = d.entity(840, 40, "Categorias", [("PK", "Id", "int"), ("UQ", "Nombre", "nvarchar(60)"), ("", "Color · Icono", "nvarchar"), ("", "Activo", "bit")], size=s, w=200)
    ev = d.entity(560, 40, "Eventos", [("PK", "Id", "int"), ("UQ", "Codigo", "nvarchar(20)"), ("", "Titulo", "nvarchar(150)"), ("FK", "CategoriaId", "int"),
                                       ("", "Modalidad · Estado", "int"), ("", "FechaInicio · FechaFin", "datetime2"), ("", "Cupo · HorasAcademicas", "int")], size=s, w=230)
    img = d.entity(840, 170, "EventoImagenes", [("PK", "Id", "int"), ("FK", "EventoId", "int"), ("", "Ruta · ThumbRuta", "nvarchar(260)"), ("", "EsPrincipal · Orden", "bit · int")], size=s, w=200)
    pon = d.entity(840, 470, "Ponentes", [("PK", "Id", "int"), ("", "Nombre · Apellido", "nvarchar(60)"), ("", "FotoRuta", "nvarchar(260)"), ("", "Activo", "bit")], size=s, w=200)
    evp = d.entity(840, 320, "EventoPonentes", [("PF", "EventoId", "int"), ("PF", "PonenteId", "int"), ("", "Tema", "nvarchar(150)")], size=s, w=200)
    ins = d.entity(520, 290, "Inscripciones", [("PK", "Id", "int"), ("FK", "EventoId", "int"), ("FK", "ParticipanteId", "int"), ("", "Estado", "int"),
                                               ("UQ", "CodigoQR", "nvarchar(64)"), ("FK", "CheckInPorId", "int · null"), ("", "FechaCheckIn", "datetime2")], size=s, w=230)
    cer = d.entity(480, 520, "Certificados", [("PK", "Id", "int"), ("FK", "InscripcionId", "int · único"), ("UQ", "Folio", "nvarchar(30)"), ("", "ContenidoFirmado · Firma", "nvarchar(max)"),
                                              ("", "Huella", "nvarchar(64)"), ("FK", "EmitidoPorId", "int"), ("", "Revocado", "bit")], size=s, w=240)
    enc = d.entity(240, 520, "Encuestas", [("PK", "Id", "int"), ("FK", "InscripcionId", "int · único"), ("", "Calificaciones (3)", "int 1..5"), ("", "Satisfaccion", "int"), ("", "Comentario", "nvarchar(1000)")], size=s, w=210)
    d.entity(12, 300, "AuditLogs", [("PK", "Id", "bigint"), ("", "Tabla · Accion", "nvarchar"), ("", "UsuarioId · Ip", "int · nvarchar"), ("", "ValoresAnteriores", "nvarchar(max)"),
                                    ("", "ValoresNuevos", "nvarchar(max)"), ("", "HashAnterior · Hash", "nvarchar(64)")], size=s, w=200)
    d.entity(12, 480, "ErrorLogs", [("PK", "Id", "bigint"), ("UQ", "Referencia", "nvarchar(12)"), ("", "Tipo · Mensaje", "nvarchar"), ("", "StackTrace", "nvarchar(max)"), ("", "Ruta · Usuario · Ip", "nvarchar")], size=s, w=200)
    d.path([(110, roles.bottom), (110, rp.y)], start="er-one", end="er-zmany")
    d.path([(roles.right, 80), (usu.x, 80)], start="er-one", end="er-zmany")
    d.path([(330, usu.bottom), (330, par.y)], start="er-one", end="er-zone")
    d.path([(par.right, 330), (ins.x, 330)], start="er-one", end="er-zmany")
    d.path([(cat.x, 80), (ev.right, 80)], start="er-one", end="er-zmany")
    d.path([(ev.right, 160), (815, 160), (815, 210), (img.x, 210)], start="er-one", end="er-many")
    d.path([(770, ev.bottom), (770, 350), (evp.x, 350)], start="er-one", end="er-zmany")
    d.path([(940, pon.y), (940, evp.bottom)], start="er-one", end="er-zmany")
    d.path([(640, ev.bottom), (640, ins.y)], start="er-one", end="er-zmany")
    d.path([(600, ins.bottom), (600, cer.y)], start="er-one", end="er-zone")
    d.path([(545, ins.bottom), (545, 500), (345, 500), (345, enc.y)], start="er-one", end="er-zone")
    d.path([(usu.right, 160), (465, 160), (465, 600), (cer.x, 600)], start="er-one", end="er-zmany")
    d.path([(usu.right, 130), (500, 130), (500, 420), (ins.x, 420)], start="er-zone", end="er-zmany")
    d.text(470, 122, "CheckInPor", 9, fill=MUTED, halo=True)
    d.text(470, 152, "EmitidoPor", 9, fill=MUTED, halo=True)
    lx, ly = 790, 610
    d.rect(lx, ly, 258, 80, rx=4, fill=SOFT, stroke=MUTED, sw=1)
    d.text(lx + 10, ly + 16, "Notación pata de gallo", 10, "start", bold=True, fill=NAVY)
    for k, (m, t) in enumerate([("er-one", "exactamente uno"), ("er-zone", "cero o uno"), ("er-zmany", "cero o muchos"), ("er-many", "uno o muchos")]):
        yy = ly + 34 + (k % 2) * 24
        xx = lx + 10 + (k // 2) * 124
        d.path([(xx, yy), (xx + 34, yy)], end=m)
        d.text(xx + 40, yy + 4, t, 9.5, "start")
    d.text(130, 690, "AuditLogs y ErrorLogs no tienen claves foráneas: son bitácoras independientes que sobreviven a cualquier borrado.", 9.5, "start", fill=MUTED)
    return d.svg()


TODOS = {
    "actores": actores, "uc_visitante": uc_visitante, "uc_cuenta": uc_cuenta, "uc_participante": uc_participante,
    "uc_recepcion": uc_recepcion, "uc_organizador": uc_organizador, "uc_admin": uc_admin,
    "paquetes": paquetes, "clases_dominio": clases_dominio, "clases_base": clases_base, "clases_bitacoras": clases_bitacoras,
    "clases_cripto": clases_cripto, "componentes": componentes, "despliegue": despliegue,
    "seq_login": seq_login, "seq_inscripcion": seq_inscripcion, "seq_checkin": seq_checkin, "seq_certificado": seq_certificado, "seq_error": seq_error,
    "est_evento": est_evento, "est_inscripcion": est_inscripcion, "est_certificado": est_certificado,
    "act_ciclo": act_ciclo, "act_cancelacion": act_cancelacion, "act_login": act_login, "er": er,
}
