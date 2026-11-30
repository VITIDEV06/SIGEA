using System.ComponentModel.DataAnnotations;
using SIGEA.Domain.Common;
using SIGEA.Domain.Enums;

namespace SIGEA.Domain.Entities;

/// <summary>Categoría de evento: Conferencia, Taller, Seminario, Congreso, Webinar, Hackatón...</summary>
public class Categoria : EntidadBase, IDesactivable
{
    [Required, StringLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Descripcion { get; set; }

    /// <summary>Color hexadecimal para distinguir la categoría en la interfaz (#RRGGBB).</summary>
    [StringLength(7)]
    public string Color { get; set; } = "#156082";

    [StringLength(40)]
    public string Icono { get; set; } = "bi-calendar-event";

    public bool Activo { get; set; } = true;

    public ICollection<Evento> Eventos { get; set; } = new List<Evento>();
}

/// <summary>Ponente / expositor de los eventos.</summary>
public class Ponente : EntidadBase, IDesactivable
{
    [Required, StringLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Apellido { get; set; } = string.Empty;

    [StringLength(150), EmailAddress]
    public string? Correo { get; set; }

    [StringLength(100)]
    public string? Especialidad { get; set; }

    [StringLength(120)]
    public string? Institucion { get; set; }

    [StringLength(1500)]
    public string? Biografia { get; set; }

    [StringLength(260)]
    public string? FotoRuta { get; set; }

    [StringLength(260)]
    public string? FotoThumbRuta { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<EventoPonente> Eventos { get; set; } = new List<EventoPonente>();

    public string NombreCompleto => $"{Nombre} {Apellido}";
}

/// <summary>Perfil del participante (estudiante, docente, administrativo o externo). Relación 1:1 con Usuario.</summary>
public class Participante : EntidadBase
{
    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    /// <summary>Cédula o pasaporte. Único en el sistema y no editable una vez registrado.</summary>
    [Required, StringLength(20)]
    public string Cedula { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Apellido { get; set; } = string.Empty;

    public Sexo Sexo { get; set; } = Sexo.NoIndica;
    public DateTime? FechaNacimiento { get; set; }

    [StringLength(20)]
    public string? Telefono { get; set; }

    [StringLength(120)]
    public string? Institucion { get; set; }

    public TipoParticipante Tipo { get; set; } = TipoParticipante.Estudiante;

    public ICollection<Inscripcion> Inscripciones { get; set; } = new List<Inscripcion>();

    public string NombreCompleto => $"{Nombre} {Apellido}";
}
