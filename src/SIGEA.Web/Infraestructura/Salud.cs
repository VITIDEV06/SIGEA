using Microsoft.Extensions.Diagnostics.HealthChecks;
using SIGEA.Data;

namespace SIGEA.Web.Infraestructura;

/// <summary>Health check de la base de datos: usa la clase de conexión del sistema (ConexionBD).</summary>
public sealed class BaseDatosHealthCheck(ConexionBD conexion) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var (ok, _) = await conexion.ProbarAsync(cancellationToken);
        // El detalle del error no se expone: /health es público.
        return ok ? HealthCheckResult.Healthy("SQL Server disponible.") : HealthCheckResult.Unhealthy("Sin conexión con SQL Server.");
    }
}
