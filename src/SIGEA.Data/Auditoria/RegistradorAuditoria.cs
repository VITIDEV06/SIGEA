using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIGEA.Domain.Contracts;
using SIGEA.Domain.Entities;

namespace SIGEA.Data.Auditoria;

/// <summary>
/// Escribe registros en la bitácora encadenándolos por hash (cadena tipo blockchain).
/// Usa el contrato <see cref="ICryptoService"/> con la implementación de integridad (SHA-256).
/// </summary>
public class RegistradorAuditoria([FromKeyedServices(CryptoKeys.Integridad)] ICryptoService hasher)
{
    // Evita que dos escrituras simultáneas tomen el mismo "hash anterior".
    private static readonly SemaphoreSlim Candado = new(1, 1);

    public static string Canonico(AuditLog l) =>
        string.Join('|', l.HashAnterior, l.Tabla, l.RegistroId, l.Accion, l.UsuarioId, l.UsuarioNombre,
            l.Fecha.ToString("O"), l.Ip, l.ValoresAnteriores, l.ValoresNuevos);

    public async Task RegistrarAsync(SigeaDbContext db, IReadOnlyCollection<AuditLog> registros, CancellationToken ct = default)
    {
        if (registros.Count == 0) return;
        await Candado.WaitAsync(ct);
        try
        {
            var anterior = await db.AuditLogs.AsNoTracking().OrderByDescending(a => a.Id)
                               .Select(a => a.Hash).FirstOrDefaultAsync(ct) ?? string.Empty;
            foreach (var log in registros)
            {
                log.HashAnterior = anterior;
                log.Hash = hasher.Transformar(Canonico(log));
                anterior = log.Hash;
                db.AuditLogs.Add(log);
            }
            await db.SaveChangesAsync(ct);
        }
        finally
        {
            Candado.Release();
        }
    }

    /// <summary>Recorre la bitácora completa y verifica que ningún registro haya sido alterado o eliminado.</summary>
    public async Task<(bool Integra, long? PrimerRegistroAlterado, int Revisados)> VerificarCadenaAsync(SigeaDbContext db, CancellationToken ct = default)
    {
        var anterior = string.Empty;
        var revisados = 0;
        await foreach (var log in db.AuditLogs.AsNoTracking().OrderBy(a => a.Id).AsAsyncEnumerable().WithCancellation(ct))
        {
            revisados++;
            if (log.HashAnterior != anterior || !hasher.Verificar(Canonico(log), log.Hash))
                return (false, log.Id, revisados);
            anterior = log.Hash;
        }
        return (true, null, revisados);
    }
}
