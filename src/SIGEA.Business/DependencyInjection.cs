using Microsoft.Extensions.DependencyInjection;
using SIGEA.Business.Infraestructura;
using SIGEA.Business.Seguridad;
using SIGEA.Business.Servicios;
using SIGEA.Domain.Contracts;

namespace SIGEA.Business;

public static class DependencyInjection
{
    /// <summary>Registra la capa de negocio. Las tres implementaciones criptográficas se registran bajo el MISMO contrato.</summary>
    public static IServiceCollection AddCapaNegocio(this IServiceCollection services, RutasSistema rutas)
    {
        services.AddSingleton(rutas);

        // Contrato único ICryptoService, tres comportamientos intercambiables (Patrón Estrategia + DIP).
        services.AddKeyedSingleton<ICryptoService, Pbkdf2PasswordService>(CryptoKeys.Password);
        services.AddKeyedSingleton<ICryptoService>(CryptoKeys.Firma, (_, _) => new RsaFirmaDigitalService(Path.Combine(rutas.DatosPrivados, "llaves")));
        services.AddKeyedSingleton<ICryptoService, Sha256IntegridadService>(CryptoKeys.Integridad);

        services.AddSingleton<IQrService, QrService>();
        services.AddSingleton<IPdfService, PdfService>();
        services.AddSingleton<IImagenService, ImagenService>();
        services.AddSingleton<IErrorLogService, ErrorLogService>();

        services.AddScoped<IAuditoriaService, AuditoriaService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IRolService, RolService>();
        services.AddScoped<ICategoriaService, CategoriaService>();
        services.AddScoped<IPonenteService, PonenteService>();
        services.AddScoped<IEventoService, EventoService>();
        services.AddScoped<IInscripcionService, InscripcionService>();
        services.AddScoped<ICertificadoService, CertificadoService>();
        services.AddScoped<IParticipanteService, ParticipanteService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReporteExcelService, ReporteExcelService>();
        services.AddScoped<DbInicializador>();
        return services;
    }
}
