using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SIGEA.Data.Auditoria;
using SIGEA.Data.Repositorios;

namespace SIGEA.Data;

public static class DependencyInjection
{
    /// <summary>Registra la capa de datos: clase de conexión, contexto, auditoría y repositorios.</summary>
    public static IServiceCollection AddCapaDatos(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<ConexionBD>();
        services.AddSingleton<RegistradorAuditoria>();
        services.AddScoped<AuditoriaInterceptor>();

        services.AddDbContext<SigeaDbContext>((sp, options) =>
        {
            var conexion = sp.GetRequiredService<ConexionBD>();
            options.UseSqlServer(conexion.Cadena)
                   .AddInterceptors(sp.GetRequiredService<AuditoriaInterceptor>());
        });

        services.AddScoped(typeof(IRepositorio<>), typeof(Repositorio<>));
        return services;
    }
}
