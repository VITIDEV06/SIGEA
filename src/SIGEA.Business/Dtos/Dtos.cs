using System.ComponentModel.DataAnnotations;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Dtos;

// Los DTO (objetos de transferencia) son los "formularios" que viajan entre la capa
// de presentación y la de negocio. Sus DataAnnotations se validan en el navegador
// (jQuery Validation) y OTRA VEZ en el servidor (Validador.ValidarModelo).

/// <summary>Datos del usuario autenticado que se guardan como Claims en la cookie.</summary>
public record UsuarioSesion(int Id, string Nombre, string Correo, string Rol, bool EsParticipante,
    IReadOnlyList<Modulo> Modulos, int? ParticipanteId, bool DebeCambiarPassword);

public class LoginDto
{
    [Required(ErrorMessage = "Ingrese su correo."), EmailAddress(ErrorMessage = "Correo inválido."), StringLength(150)]
    [Display(Name = "Correo electrónico")]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese su contraseña."), DataType(DataType.Password), StringLength(128)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    public bool Recordarme { get; set; }
    public string? ReturnUrl { get; set; }
}

public class RegistroParticipanteDto
{
    [Required(ErrorMessage = "La cédula es obligatoria."), StringLength(20)]
    [Display(Name = "Cédula / Pasaporte")]
    public string Cedula { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio."), StringLength(60)]
    public string Apellido { get; set; } = string.Empty;

    public Sexo Sexo { get; set; } = Sexo.NoIndica;

    [DataType(DataType.Date), Display(Name = "Fecha de nacimiento")]
    public DateTime? FechaNacimiento { get; set; }

    [StringLength(20), Display(Name = "Teléfono")]
    public string? Telefono { get; set; }

    [StringLength(120), Display(Name = "Institución")]
    public string? Institucion { get; set; }

    [Display(Name = "Tipo de participante")]
    public TipoParticipante Tipo { get; set; } = TipoParticipante.Estudiante;

    [Required(ErrorMessage = "El correo es obligatorio."), EmailAddress(ErrorMessage = "Correo inválido."), StringLength(150)]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria."), DataType(DataType.Password), StringLength(128, MinimumLength = 8)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme la contraseña."), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmarPassword { get; set; } = string.Empty;

    /// <summary>Se valida en el servidor (AuthService).</summary>
    public bool AceptaTerminos { get; set; }
}

public class CambiarPasswordDto
{
    [Required(ErrorMessage = "Ingrese su contraseña actual."), DataType(DataType.Password), Display(Name = "Contraseña actual")]
    public string Actual { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese la nueva contraseña."), DataType(DataType.Password), StringLength(128, MinimumLength = 8), Display(Name = "Nueva contraseña")]
    public string Nueva { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Nueva), ErrorMessage = "Las contraseñas no coinciden."), Display(Name = "Confirmar nueva contraseña")]
    public string Confirmar { get; set; } = string.Empty;
}

public class UsuarioDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(120), Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio."), EmailAddress(ErrorMessage = "Correo inválido."), StringLength(150)]
    public string Correo { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un rol."), Display(Name = "Rol")]
    public int RolId { get; set; }

    /// <summary>Solo al crear. Al editar se usa "Restablecer contraseña".</summary>
    [DataType(DataType.Password), StringLength(128), Display(Name = "Contraseña inicial")]
    public string? Password { get; set; }

    public bool Activo { get; set; } = true;
}

public class RolDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(50)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(250), Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [Display(Name = "Módulos permitidos")]
    public List<Modulo> Modulos { get; set; } = [];

    public bool EsSistema { get; set; }
}

public class CategoriaDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(250), Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Color inválido (#RRGGBB).")]
    public string Color { get; set; } = "#156082";

    [Required, StringLength(40), RegularExpression("^bi-[a-z0-9-]+$", ErrorMessage = "Ícono inválido (ej. bi-mic).")]
    [Display(Name = "Ícono (Bootstrap Icons)")]
    public string Icono { get; set; } = "bi-calendar-event";

    public bool Activo { get; set; } = true;
}

public class PonenteDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio."), StringLength(60)]
    public string Apellido { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Correo inválido."), StringLength(150)]
    public string? Correo { get; set; }

    [StringLength(100)]
    public string? Especialidad { get; set; }

    [StringLength(120), Display(Name = "Institución")]
    public string? Institucion { get; set; }

    [StringLength(1500), Display(Name = "Biografía")]
    public string? Biografia { get; set; }

    public string? FotoThumbRuta { get; set; }
    public bool Activo { get; set; } = true;
}

public class EventoDto
{
    public int Id { get; set; }
    public string? Codigo { get; set; }

    [Required(ErrorMessage = "El título es obligatorio."), StringLength(150, MinimumLength = 5)]
    [Display(Name = "Título")]
    public string Titulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descripción es obligatoria."), StringLength(4000, MinimumLength = 20, ErrorMessage = "La descripción debe tener entre 20 y 4000 caracteres.")]
    [Display(Name = "Descripción")]
    public string Descripcion { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una categoría."), Display(Name = "Categoría")]
    public int CategoriaId { get; set; }

    public Modalidad Modalidad { get; set; } = Modalidad.Presencial;

    [StringLength(150)]
    public string? Lugar { get; set; }

    [StringLength(300), Url(ErrorMessage = "Enlace inválido."), Display(Name = "Enlace virtual")]
    public string? EnlaceVirtual { get; set; }

    [Required, Display(Name = "Fecha y hora de inicio")]
    public DateTime FechaInicio { get; set; } = DateTime.Today.AddDays(7).AddHours(8);

    [Required, Display(Name = "Fecha y hora de fin")]
    public DateTime FechaFin { get; set; } = DateTime.Today.AddDays(7).AddHours(12);

    [Range(1, 500, ErrorMessage = "Las horas deben estar entre 1 y 500."), Display(Name = "Horas académicas")]
    public int HorasAcademicas { get; set; } = 4;

    [Range(1, 10000, ErrorMessage = "El cupo debe estar entre 1 y 10 000.")]
    public int Cupo { get; set; } = 50;

    public EstadoEvento Estado { get; set; } = EstadoEvento.Borrador;

    [Display(Name = "Ponentes")]
    public List<int> PonenteIds { get; set; } = [];
}

public class EncuestaDto
{
    public int InscripcionId { get; set; }

    [Range(1, 5, ErrorMessage = "Califique de 1 a 5."), Display(Name = "Contenido del evento")]
    public int CalificacionContenido { get; set; } = 5;

    [Range(1, 5, ErrorMessage = "Califique de 1 a 5."), Display(Name = "Ponentes")]
    public int CalificacionPonentes { get; set; } = 5;

    [Range(1, 5, ErrorMessage = "Califique de 1 a 5."), Display(Name = "Organización y logística")]
    public int CalificacionOrganizacion { get; set; } = 5;

    [Display(Name = "Satisfacción general")]
    public NivelSatisfaccion Satisfaccion { get; set; } = NivelSatisfaccion.Satisfecho;

    [Display(Name = "¿Recomendaría este evento?")]
    public bool Recomendaria { get; set; } = true;

    [StringLength(1000)]
    public string? Comentario { get; set; }

    [StringLength(200), Display(Name = "¿Qué tema le gustaría en un próximo evento?")]
    public string? TemaSugerido { get; set; }
}

public class PerfilDto
{
    [StringLength(20), Display(Name = "Teléfono")]
    public string? Telefono { get; set; }

    [StringLength(120), Display(Name = "Institución")]
    public string? Institucion { get; set; }

    public TipoParticipante Tipo { get; set; }
    public Sexo Sexo { get; set; }

    [DataType(DataType.Date), Display(Name = "Fecha de nacimiento")]
    public DateTime? FechaNacimiento { get; set; }
}

/// <summary>Filtros comunes de los listados (DRY).</summary>
public class FiltroListado
{
    public string? Buscar { get; set; }
    public int Pagina { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
}
