using System.ComponentModel.DataAnnotations;
using SIGEA.Domain.Common;
using SIGEA.Domain.Enums;

namespace SIGEA.Domain.Entities;

/// <summary>Evento académico (conferencia, taller, congreso...).</summary>
public class Evento : EntidadBase
{
    /// <summary>Código legible y único, p. ej. EVT-2026-0007.</summary>
    [Required, StringLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Titulo { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    public string Descripcion { get; set; } = string.Empty;

    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    public Modalidad Modalidad { get; set; } = Modalidad.Presencial;

    [StringLength(150)]
    public string? Lugar { get; set; }

    [StringLength(300), Url]
    public string? EnlaceVirtual { get; set; }

    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }

    /// <summary>Horas académicas que acredita el certificado.</summary>
    [Range(1, 500)]
    public int HorasAcademicas { get; set; }

    [Range(1, 10000)]
    public int Cupo { get; set; }

    public EstadoEvento Estado { get; set; } = EstadoEvento.Borrador;

    [StringLength(500)]
    public string? MotivoCancelacion { get; set; }

    public ICollection<EventoImagen> Imagenes { get; set; } = new List<EventoImagen>();
    public ICollection<EventoPonente> Ponentes { get; set; } = new List<EventoPonente>();
    public ICollection<Inscripcion> Inscripciones { get; set; } = new List<Inscripcion>();

    public EventoImagen? ImagenPrincipal => Imagenes.OrderByDescending(i => i.EsPrincipal).ThenBy(i => i.Orden).FirstOrDefault();
}

/// <summary>Imagen de la galería de un evento (imagen original + miniatura).</summary>
public class EventoImagen
{
    public int Id { get; set; }
    public int EventoId { get; set; }
    public Evento? Evento { get; set; }

    [Required, StringLength(260)]
    public string Ruta { get; set; } = string.Empty;

    [Required, StringLength(260)]
    public string ThumbRuta { get; set; } = string.Empty;

    public bool EsPrincipal { get; set; }
    public int Orden { get; set; }
}

/// <summary>Relación muchos-a-muchos Evento - Ponente, con el tema que expone.</summary>
public class EventoPonente
{
    public int EventoId { get; set; }
    public Evento? Evento { get; set; }
    public int PonenteId { get; set; }
    public Ponente? Ponente { get; set; }

    [StringLength(150)]
    public string? Tema { get; set; }
}

/// <summary>Inscripción de un participante a un evento. Genera un código QR único (entrada).</summary>
public class Inscripcion : EntidadBase
{
    public int EventoId { get; set; }
    public Evento? Evento { get; set; }

    public int ParticipanteId { get; set; }
    public Participante? Participante { get; set; }

    public EstadoInscripcion Estado { get; set; } = EstadoInscripcion.Confirmada;

    /// <summary>Token aleatorio no adivinable que va en el QR de la entrada.</summary>
    [Required, StringLength(64)]
    public string CodigoQR { get; set; } = string.Empty;

    [StringLength(45)]
    public string? IpRegistro { get; set; }

    public DateTime? FechaCheckIn { get; set; }
    public int? CheckInPorId { get; set; }
    public Usuario? CheckInPor { get; set; }

    public DateTime? FechaCancelacion { get; set; }

    public Certificado? Certificado { get; set; }
    public Encuesta? Encuesta { get; set; }
}

/// <summary>
/// Certificado de participación firmado digitalmente (RSA-SHA256).
/// Se guarda el contenido canónico que se firmó; si alguien altera los datos de
/// origen en la base de datos, la verificación pública lo detecta (No repudio + integridad).
/// </summary>
public class Certificado
{
    public int Id { get; set; }
    public int InscripcionId { get; set; }
    public Inscripcion? Inscripcion { get; set; }

    /// <summary>Folio público, p. ej. SIGEA-2026-000123.</summary>
    [Required, StringLength(30)]
    public string Folio { get; set; } = string.Empty;

    public DateTime FechaEmision { get; set; } = DateTime.Now;

    /// <summary>JSON canónico con los datos firmados.</summary>
    [Required]
    public string ContenidoFirmado { get; set; } = string.Empty;

    /// <summary>Firma digital en Base64.</summary>
    [Required]
    public string Firma { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string AlgoritmoFirma { get; set; } = string.Empty;

    /// <summary>Huella SHA-256 del contenido (se imprime en el PDF).</summary>
    [Required, StringLength(64)]
    public string Huella { get; set; } = string.Empty;

    public int EmitidoPorId { get; set; }
    public Usuario? EmitidoPor { get; set; }

    public bool Revocado { get; set; }

    [StringLength(300)]
    public string? MotivoRevocacion { get; set; }
}

/// <summary>Encuesta de satisfacción que el participante llena luego de asistir.</summary>
public class Encuesta
{
    public int Id { get; set; }
    public int InscripcionId { get; set; }
    public Inscripcion? Inscripcion { get; set; }

    [Range(1, 5)] public int CalificacionContenido { get; set; }
    [Range(1, 5)] public int CalificacionPonentes { get; set; }
    [Range(1, 5)] public int CalificacionOrganizacion { get; set; }

    public NivelSatisfaccion Satisfaccion { get; set; }

    public bool Recomendaria { get; set; }

    [StringLength(1000)]
    public string? Comentario { get; set; }

    [StringLength(200)]
    public string? TemaSugerido { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Now;

    public double Promedio => Math.Round((CalificacionContenido + CalificacionPonentes + CalificacionOrganizacion) / 3.0, 2);
}
