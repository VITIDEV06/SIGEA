using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIGEA.Data;
using SIGEA.Data.Auditoria;
using SIGEA.Data.Repositorios;
using SIGEA.Domain.Common;
using SIGEA.Domain.Contracts;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Servicios;

public interface IAuditoriaService
{
    /// <summary>Registra un evento de negocio que no es un INSERT/UPDATE (login, check-in, emisión...).</summary>
    Task RegistrarAsync(AccionAuditoria accion, string tabla, string? registroId, object? detalle = null, int? usuarioId = null, string? usuarioNombre = null);
    Task<Paginado<AuditLog>> ListarAsync(string? tabla, string? accion, string? buscar, DateTime? desde, DateTime? hasta, int pagina);
    Task<(bool Integra, long? PrimerRegistroAlterado, int Revisados)> VerificarCadenaAsync();
    Task<List<string>> TablasAsync();
}

public class AuditoriaService(SigeaDbContext db, RegistradorAuditoria registrador, IUsuarioActual usuario) : IAuditoriaService
{
    public Task RegistrarAsync(AccionAuditoria accion, string tabla, string? registroId, object? detalle = null, int? usuarioId = null, string? usuarioNombre = null)
    {
        var log = new AuditLog
        {
            Accion = accion.ToString(),
            Tabla = tabla,
            RegistroId = registroId,
            UsuarioId = usuarioId ?? usuario.Id,
            UsuarioNombre = usuarioNombre ?? usuario.Nombre ?? "anónimo",
            Ip = usuario.Ip,
            Fecha = DateTime.Now,
            ValoresNuevos = detalle is null ? null : System.Text.Json.JsonSerializer.Serialize(detalle)
        };
        return registrador.RegistrarAsync(db, [log]);
    }

    public Task<Paginado<AuditLog>> ListarAsync(string? tabla, string? accion, string? buscar, DateTime? desde, DateTime? hasta, int pagina)
    {
        var q = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tabla)) q = q.Where(a => a.Tabla == tabla);
        if (!string.IsNullOrWhiteSpace(accion)) q = q.Where(a => a.Accion == accion);
        if (!string.IsNullOrWhiteSpace(buscar)) q = q.Where(a => a.UsuarioNombre!.Contains(buscar) || a.RegistroId == buscar || a.Ip == buscar);
        if (desde.HasValue) q = q.Where(a => a.Fecha >= desde.Value.Date);
        if (hasta.HasValue) q = q.Where(a => a.Fecha < hasta.Value.Date.AddDays(1));
        return q.OrderByDescending(a => a.Id).PaginarAsync(pagina, 20);
    }

    public Task<(bool Integra, long? PrimerRegistroAlterado, int Revisados)> VerificarCadenaAsync() => registrador.VerificarCadenaAsync(db);

    public Task<List<string>> TablasAsync() => db.AuditLogs.AsNoTracking().Select(a => a.Tabla).Distinct().OrderBy(t => t).ToListAsync();
}

public interface IErrorLogService
{
    /// <summary>Guarda la evidencia del error y devuelve el código de referencia para el usuario.</summary>
    Task<string> RegistrarAsync(Exception ex, string? ruta, string? metodo, string? usuario, string? ip);
    Task<Paginado<ErrorLog>> ListarAsync(string? buscar, int pagina);
    Task<ErrorLog?> ObtenerAsync(long id);
}

public class ErrorLogService(IServiceScopeFactory scopes) : IErrorLogService
{
    public async Task<string> RegistrarAsync(Exception ex, string? ruta, string? metodo, string? usuario, string? ip)
    {
        var referencia = Convert.ToHexString(Guid.NewGuid().ToByteArray())[..8];
        try
        {
            // Se usa un contexto NUEVO: el contexto original puede haber quedado en estado inválido por el error.
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SigeaDbContext>();
            var raiz = ex.GetBaseException();
            db.ErrorLogs.Add(new ErrorLog
            {
                Referencia = referencia,
                Fecha = DateTime.Now,
                Tipo = Recortar(raiz.GetType().FullName, 200)!,
                Mensaje = Recortar(raiz.Message, 2000)!,
                StackTrace = ex.ToString(),
                Ruta = Recortar(ruta, 400),
                Metodo = Recortar(metodo, 10),
                Usuario = Recortar(usuario, 150),
                Ip = Recortar(ip, 45)
            });
            await db.SaveChangesAsync();
        }
        catch
        {
            // Si la base de datos no está disponible, el error queda en el log de archivo/consola (ILogger).
        }
        return referencia;
    }

    public async Task<Paginado<ErrorLog>> ListarAsync(string? buscar, int pagina)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SigeaDbContext>();
        var q = db.ErrorLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(buscar)) q = q.Where(e => e.Referencia == buscar || e.Mensaje.Contains(buscar) || e.Ruta!.Contains(buscar));
        return await q.OrderByDescending(e => e.Id).PaginarAsync(pagina, 15);
    }

    public async Task<ErrorLog?> ObtenerAsync(long id)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SigeaDbContext>();
        return await db.ErrorLogs.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
    }

    private static string? Recortar(string? s, int max) => s is null ? null : (s.Length > max ? s[..max] : s);
}
