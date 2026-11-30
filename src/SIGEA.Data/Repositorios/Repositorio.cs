using Microsoft.EntityFrameworkCore;
using SIGEA.Domain.Common;

namespace SIGEA.Data.Repositorios;

/// <summary>Contrato del repositorio genérico (un único código de acceso a datos para todas las entidades - DRY).</summary>
public interface IRepositorio<T> where T : class
{
    /// <summary>Consulta con seguimiento de cambios (para editar).</summary>
    IQueryable<T> Query();

    /// <summary>Consulta de solo lectura (más eficiente para listados y reportes).</summary>
    IQueryable<T> Consultar();

    Task<T?> ObtenerAsync(object id, CancellationToken ct = default);
    void Agregar(T entidad);
    void Eliminar(T entidad);
    Task<int> GuardarAsync(CancellationToken ct = default);
}

public class Repositorio<T>(SigeaDbContext db) : IRepositorio<T> where T : class
{
    protected readonly SigeaDbContext Db = db;

    public IQueryable<T> Query() => Db.Set<T>();
    public IQueryable<T> Consultar() => Db.Set<T>().AsNoTracking();
    public async Task<T?> ObtenerAsync(object id, CancellationToken ct = default) => await Db.Set<T>().FindAsync([id], ct);
    public void Agregar(T entidad) => Db.Set<T>().Add(entidad);
    public void Eliminar(T entidad) => Db.Set<T>().Remove(entidad);
    public Task<int> GuardarAsync(CancellationToken ct = default) => Db.SaveChangesAsync(ct);
}

public static class PaginacionExtensions
{
    /// <summary>Pagina cualquier consulta en el servidor de base de datos (OFFSET / FETCH).</summary>
    public static async Task<Paginado<T>> PaginarAsync<T>(this IQueryable<T> query, int pagina, int tamano, CancellationToken ct = default)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 5, 100);
        var total = await query.CountAsync(ct);
        var items = await query.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(ct);
        return new Paginado<T> { Items = items, Pagina = pagina, TamanoPagina = tamano, TotalRegistros = total };
    }
}
