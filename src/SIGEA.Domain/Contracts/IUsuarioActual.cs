namespace SIGEA.Domain.Contracts;

/// <summary>
/// Abstracción del usuario autenticado en la petición actual.
/// La capa de datos la usa para la trazabilidad sin depender de ASP.NET (SOLID "D").
/// </summary>
public interface IUsuarioActual
{
    int? Id { get; }
    string? Nombre { get; }
    string? Ip { get; }
}
