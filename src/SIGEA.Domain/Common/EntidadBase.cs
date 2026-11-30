namespace SIGEA.Domain.Common;

/// <summary>Clase base de todas las entidades (DRY): identificador y trazabilidad básica de creación/modificación.</summary>
public abstract class EntidadBase
{
    public int Id { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
    public int? CreadoPorId { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public int? ModificadoPorId { get; set; }
}

/// <summary>Marca a las entidades que no se eliminan físicamente, sino que se dan de baja con Activo = 0.</summary>
public interface IDesactivable
{
    bool Activo { get; set; }
}
