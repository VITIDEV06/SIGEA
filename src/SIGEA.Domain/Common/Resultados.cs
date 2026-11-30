namespace SIGEA.Domain.Common;

/// <summary>Resultado de una operación de negocio (evita usar excepciones para flujos esperados).</summary>
public class Resultado
{
    public bool Exito { get; protected init; }
    public string Mensaje { get; protected init; } = string.Empty;
    public IReadOnlyList<string> Errores { get; protected init; } = Array.Empty<string>();

    public static Resultado Ok(string mensaje = "Operación realizada correctamente.") => new() { Exito = true, Mensaje = mensaje };
    public static Resultado Falla(params string[] errores) => new() { Exito = false, Mensaje = errores.FirstOrDefault() ?? "Error", Errores = errores };
}

public class Resultado<T> : Resultado
{
    public T? Valor { get; private init; }

    public static Resultado<T> Ok(T valor, string mensaje = "Operación realizada correctamente.") => new() { Exito = true, Valor = valor, Mensaje = mensaje };
    public static new Resultado<T> Falla(params string[] errores) => new() { Exito = false, Mensaje = errores.FirstOrDefault() ?? "Error", Errores = errores };
}

/// <summary>Datos de paginación sin el tipo de elemento (los usa la vista parcial _Paginacion).</summary>
public interface IPaginacion
{
    int Pagina { get; }
    int TamanoPagina { get; }
    int TotalRegistros { get; }
    int TotalPaginas { get; }
}

/// <summary>Resultado paginado reutilizable por todos los listados y reportes (DRY).</summary>
public class Paginado<T> : IPaginacion
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Pagina { get; init; }
    public int TamanoPagina { get; init; }
    public int TotalRegistros { get; init; }
    public int TotalPaginas => TamanoPagina == 0 ? 0 : (int)Math.Ceiling(TotalRegistros / (double)TamanoPagina);
    public bool TieneAnterior => Pagina > 1;
    public bool TieneSiguiente => Pagina < TotalPaginas;
}
