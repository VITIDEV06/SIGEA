using System.ComponentModel.DataAnnotations;

namespace SIGEA.Domain.Entities;

/// <summary>
/// Bitácora de auditoría INDEPENDIENTE e INMUTABLE (Audit Trail).
/// Guarda quién, cuándo, desde qué IP, qué tabla/registro y el estado anterior y
/// posterior (JSON). Cada registro se encadena con el hash del anterior: si alguien
/// borra o modifica un registro de la bitácora, la cadena se rompe y el sistema lo detecta.
/// </summary>
public class AuditLog
{
    public long Id { get; set; }

    [Required, StringLength(60)]
    public string Tabla { get; set; } = string.Empty;

    [StringLength(40)]
    public string? RegistroId { get; set; }

    [Required, StringLength(20)]
    public string Accion { get; set; } = string.Empty;

    public int? UsuarioId { get; set; }

    [StringLength(150)]
    public string? UsuarioNombre { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Now;

    [StringLength(45)]
    public string? Ip { get; set; }

    public string? ValoresAnteriores { get; set; }
    public string? ValoresNuevos { get; set; }

    [StringLength(64)]
    public string HashAnterior { get; set; } = string.Empty;

    [Required, StringLength(64)]
    public string Hash { get; set; } = string.Empty;
}

/// <summary>Evidencia de errores (excepciones) capturados en todo el sistema.</summary>
public class ErrorLog
{
    public long Id { get; set; }

    /// <summary>Código que se muestra al usuario para que soporte lo pueda rastrear.</summary>
    [Required, StringLength(12)]
    public string Referencia { get; set; } = string.Empty;

    public DateTime Fecha { get; set; } = DateTime.Now;

    [Required, StringLength(200)]
    public string Tipo { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Mensaje { get; set; } = string.Empty;

    public string? StackTrace { get; set; }

    [StringLength(400)]
    public string? Ruta { get; set; }

    [StringLength(10)]
    public string? Metodo { get; set; }

    [StringLength(150)]
    public string? Usuario { get; set; }

    [StringLength(45)]
    public string? Ip { get; set; }
}
