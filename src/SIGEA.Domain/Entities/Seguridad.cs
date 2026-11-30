using System.ComponentModel.DataAnnotations;
using SIGEA.Domain.Common;
using SIGEA.Domain.Enums;

namespace SIGEA.Domain.Entities;

/// <summary>Rol del sistema (Administrador, Organizador, Recepción, Participante...).</summary>
public class Rol : EntidadBase, IDesactivable
{
    [Required, StringLength(50)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Descripcion { get; set; }

    /// <summary>Los roles de sistema no pueden renombrarse ni desactivarse.</summary>
    public bool EsSistema { get; set; }

    /// <summary>Si es true, el usuario entra al portal del participante y no al panel administrativo.</summary>
    public bool EsParticipante { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<RolPermiso> Permisos { get; set; } = new List<RolPermiso>();
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}

/// <summary>Alcance de un rol: módulo al que tiene acceso.</summary>
public class RolPermiso
{
    public int Id { get; set; }
    public int RolId { get; set; }
    public Rol? Rol { get; set; }
    public Modulo Modulo { get; set; }
}

/// <summary>
/// Usuario del sistema. NO se elimina: se da de baja con Activo = 0.
/// Incluye control de intentos fallidos y bloqueo temporal (OWASP A07).
/// </summary>
public class Usuario : EntidadBase, IDesactivable
{
    [Required, StringLength(120)]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required, StringLength(150), EmailAddress]
    public string Correo { get; set; } = string.Empty;

    /// <summary>Hash PBKDF2 con sal (nunca se guarda la contraseña en texto plano).</summary>
    [Required, StringLength(300)]
    public string PasswordHash { get; set; } = string.Empty;

    public int RolId { get; set; }
    public Rol? Rol { get; set; }

    public bool Activo { get; set; } = true;
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHasta { get; set; }
    public DateTime? UltimoAcceso { get; set; }
    public bool DebeCambiarPassword { get; set; }

    public Participante? Participante { get; set; }
}
