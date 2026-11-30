using SIGEA.Business.Servicios;
using SIGEA.Domain.Common;
using SIGEA.Domain.Entities;

namespace SIGEA.Web.Models;

public record InicioVm(IReadOnlyList<Evento> Proximos, IReadOnlyList<Categoria> Categorias, ResumenDashboard Resumen);

public record EventoPublicoVm(Evento Evento, int CuposDisponibles, Inscripcion? MiInscripcion);

public record ErrorVm(int Codigo, string? Referencia)
{
    public string Titulo => Codigo switch
    {
        404 => "Página no encontrada",
        403 => "Acceso denegado",
        429 => "Demasiadas solicitudes",
        _ => "Ocurrió un error inesperado"
    };

    public string Mensaje => Codigo switch
    {
        404 => "La página que busca no existe o fue movida.",
        403 => "No tiene permisos para acceder a este recurso.",
        429 => "Ha realizado demasiadas solicitudes en poco tiempo. Espere un minuto e intente de nuevo.",
        _ => "El error fue registrado y nuestro equipo lo revisará. Si contacta a soporte, indique el código de referencia."
    };
}

/// <summary>Modelo genérico de listado con filtros (DRY): el resultado paginado y los filtros aplicados.</summary>
public record ListadoVm<T>(Paginado<T> Datos, IDictionary<string, string?> Filtros);
