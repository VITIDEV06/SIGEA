using System.ComponentModel.DataAnnotations;

namespace SIGEA.Domain.Enums;

/// <summary>Módulos del sistema. Cada rol tiene permiso sobre uno o varios módulos (alcance).</summary>
public enum Modulo
{
    [Display(Name = "Dashboard")] Dashboard = 1,
    [Display(Name = "Usuarios")] Usuarios = 2,
    [Display(Name = "Roles y permisos")] Roles = 3,
    [Display(Name = "Categorías")] Categorias = 4,
    [Display(Name = "Ponentes")] Ponentes = 5,
    [Display(Name = "Eventos")] Eventos = 6,
    [Display(Name = "Inscripciones")] Inscripciones = 7,
    [Display(Name = "Check-in / Asistencia")] Asistencia = 8,
    [Display(Name = "Certificados")] Certificados = 9,
    [Display(Name = "Reportes y estadísticas")] Reportes = 10,
    [Display(Name = "Auditoría y errores")] Auditoria = 11,
    [Display(Name = "Participantes")] Participantes = 12
}

public enum Modalidad
{
    Presencial = 1,
    Virtual = 2,
    [Display(Name = "Híbrido")] Hibrido = 3
}

/// <summary>Máquina de estados del evento: Borrador → Publicado → EnCurso → Finalizado (Cancelado desde cualquiera excepto Finalizado).</summary>
public enum EstadoEvento
{
    Borrador = 1,
    Publicado = 2,
    [Display(Name = "En curso")] EnCurso = 3,
    Finalizado = 4,
    Cancelado = 5
}

public enum EstadoInscripcion
{
    Confirmada = 1,
    [Display(Name = "Lista de espera")] ListaEspera = 2,
    Cancelada = 3,
    [Display(Name = "Asistió")] Asistio = 4,
    Ausente = 5
}

public enum TipoParticipante
{
    Estudiante = 1,
    Docente = 2,
    Administrativo = 3,
    Externo = 4
}

public enum Sexo
{
    Masculino = 1,
    Femenino = 2,
    [Display(Name = "Prefiero no decir")] NoIndica = 3
}

public enum NivelSatisfaccion
{
    [Display(Name = "Muy satisfecho")] MuySatisfecho = 5,
    Satisfecho = 4,
    Neutral = 3,
    Insatisfecho = 2,
    [Display(Name = "Muy insatisfecho")] MuyInsatisfecho = 1
}

public enum AccionAuditoria
{
    INSERT, UPDATE, DELETE, LOGIN, LOGIN_FALLIDO, LOGOUT, AUTORIZAR, CHECKIN, EMITIR, REVOCAR, EXPORTAR, RESPALDO
}
