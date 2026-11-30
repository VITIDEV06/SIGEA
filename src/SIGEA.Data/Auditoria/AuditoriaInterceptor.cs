using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SIGEA.Domain.Common;
using SIGEA.Domain.Contracts;
using SIGEA.Domain.Entities;

namespace SIGEA.Data.Auditoria;

/// <summary>
/// Interceptor de Entity Framework que registra AUTOMÁTICAMENTE en la bitácora cada
/// INSERT / UPDATE / DELETE, con el estado anterior y posterior del registro.
/// Ningún servicio tiene que acordarse de auditar (DRY + Responsabilidad Única).
/// </summary>
public class AuditoriaInterceptor(IUsuarioActual usuario, RegistradorAuditoria registrador) : SaveChangesInterceptor
{
    private static readonly HashSet<string> CamposSensibles = new(StringComparer.OrdinalIgnoreCase) { nameof(Usuario.PasswordHash) };
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    private readonly List<(EntityEntry Entry, string Accion, Dictionary<string, object?>? Antes)> _pendientes = [];
    private bool _escribiendo;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (!_escribiendo && eventData.Context is not null)
            Capturar(eventData.Context);
        return base.SavingChangesAsync(eventData, result, ct);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (!_escribiendo && eventData.Context is not null)
            Capturar(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default)
    {
        if (!_escribiendo && _pendientes.Count > 0 && eventData.Context is SigeaDbContext db)
        {
            var logs = _pendientes.Select(p => new AuditLog
            {
                Tabla = p.Entry.Metadata.GetTableName() ?? p.Entry.Metadata.ClrType.Name,
                RegistroId = ClavePrimaria(p.Entry),
                Accion = p.Accion,
                UsuarioId = usuario.Id,
                UsuarioNombre = usuario.Nombre ?? "sistema",
                Ip = usuario.Ip,
                Fecha = DateTime.Now,
                ValoresAnteriores = p.Antes is null ? null : JsonSerializer.Serialize(p.Antes, Json),
                ValoresNuevos = p.Accion == "DELETE" ? null : JsonSerializer.Serialize(Valores(p.Entry, actuales: true), Json)
            }).ToList();
            _pendientes.Clear();

            _escribiendo = true;
            try { await registrador.RegistrarAsync(db, logs, ct); }
            finally { _escribiendo = false; }
        }
        return await base.SavedChangesAsync(eventData, result, ct);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        _pendientes.Clear();
        base.SaveChangesFailed(eventData);
    }

    private void Capturar(DbContext ctx)
    {
        _pendientes.Clear();
        foreach (var e in ctx.ChangeTracker.Entries())
        {
            if (e.Entity is AuditLog or ErrorLog) continue;

            // Trazabilidad básica en la propia entidad (quién creó / modificó).
            if (e.Entity is EntidadBase b)
            {
                if (e.State == EntityState.Added) { b.CreadoPorId ??= usuario.Id; b.FechaCreacion = b.FechaCreacion == default ? DateTime.Now : b.FechaCreacion; }
                if (e.State == EntityState.Modified) { b.ModificadoPorId = usuario.Id; b.FechaModificacion = DateTime.Now; }
            }

            switch (e.State)
            {
                case EntityState.Added: _pendientes.Add((e, "INSERT", null)); break;
                case EntityState.Modified:
                    if (e.Properties.Any(p => p.IsModified && p.Metadata.Name is not nameof(EntidadBase.FechaModificacion) and not nameof(EntidadBase.ModificadoPorId)))
                        _pendientes.Add((e, "UPDATE", Valores(e, actuales: false)));
                    break;
                case EntityState.Deleted: _pendientes.Add((e, "DELETE", Valores(e, actuales: false))); break;
            }
        }
    }

    private static Dictionary<string, object?> Valores(EntityEntry e, bool actuales) =>
        e.Properties.ToDictionary(
            p => p.Metadata.Name,
            p => CamposSensibles.Contains(p.Metadata.Name) ? "***" : (actuales ? p.CurrentValue : p.OriginalValue));

    private static string? ClavePrimaria(EntityEntry e)
    {
        var pk = e.Metadata.FindPrimaryKey();
        return pk is null ? null : string.Join("-", pk.Properties.Select(p => e.Property(p.Name).CurrentValue?.ToString()));
    }
}
