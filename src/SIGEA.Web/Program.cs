using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SIGEA.Business;
using SIGEA.Business.Infraestructura;
using SIGEA.Business.Servicios;
using SIGEA.Data;
using SIGEA.Domain.Contracts;
using SIGEA.Domain.Enums;
using SIGEA.Web.Infraestructura;

// =====================================================================
//  SIGEA - Sistema de Gestión de Eventos Académicos y Certificación Digital
//  Capa de PRESENTACIÓN (ASP.NET Core MVC). Punto de arranque y configuración.
// =====================================================================

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ---------- Capas (Inyección de dependencias: cada capa registra sus servicios) ----------
var rutas = new RutasSistema
{
    WebRoot = builder.Environment.WebRootPath,
    // Carpeta privada (llaves RSA, llaves de Data Protection, respaldos). En Docker se monta como volumen.
    DatosPrivados = config["Sigea:CarpetaDatos"] is { Length: > 0 } carpeta
        ? Path.GetFullPath(carpeta)
        : Path.Combine(builder.Environment.ContentRootPath, "App_Data"),
    CarpetaRespaldos = config["Sigea:CarpetaRespaldos"] ?? string.Empty,
    UrlBase = config["Sigea:UrlBase"] ?? "https://localhost:7271",
    NombreInstitucion = config["Sigea:NombreInstitucion"] ?? "Universidad Nexo",
    NombreUnidad = config["Sigea:NombreUnidad"] ?? "Coordinación de Eventos Académicos"
};
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActualHttp>();
builder.Services.AddCapaDatos(config);
builder.Services.AddCapaNegocio(rutas);

// ---------- Llaves de Data Protection persistentes (cookies de sesión y CSRF válidas tras reiniciar o redesplegar) ----------
var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("SIGEA")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(rutas.DatosPrivados, "dataprotection")));
if (OperatingSystem.IsWindows()) dataProtection.ProtectKeysWithDpapi();   // en Linux/Docker: volumen privado

// ---------- Health checks (/health): proceso vivo y conexión con SQL Server ----------
builder.Services.AddHealthChecks().AddCheck<BaseDatosHealthCheck>("sqlserver", tags: ["db"]);

// ---------- Autenticación por cookie segura ----------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/cuenta/login";
        o.LogoutPath = "/cuenta/logout";
        o.AccessDeniedPath = "/cuenta/acceso-denegado";
        o.Cookie.Name = "SIGEA.Auth";
        o.Cookie.HttpOnly = true;                              // no accesible desde JavaScript (XSS)
        o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        o.Cookie.SameSite = SameSiteMode.Lax;                  // mitiga CSRF
        o.ExpireTimeSpan = TimeSpan.FromHours(2);
        o.SlidingExpiration = true;
        o.Events.OnValidatePrincipal = RevalidarSesionAsync;   // expulsa a usuarios desactivados
    });

// ---------- Autorización por módulo (Roles → Permisos → Alcance) ----------
builder.Services.AddAuthorization(o =>
{
    foreach (var m in Enum.GetValues<Modulo>())
        o.AddPolicy(SigeaClaims.Politica(m), p => p.RequireClaim(SigeaClaims.Modulo, m.ToString()));
    o.AddPolicy(SigeaClaims.PoliticaParticipante, p => p.RequireClaim(SigeaClaims.ParticipanteId));
    o.AddPolicy(SigeaClaims.PoliticaPersonal, p => p.RequireClaim(SigeaClaims.Modulo));
});

// ---------- Limitación de peticiones (fuerza bruta en login / verificación) ----------
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "anon",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("publico", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "anon",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 40, Window = TimeSpan.FromMinutes(1) }));
});

// ---------- MVC con anti-falsificación (CSRF) en TODOS los formularios ----------
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.Filters.Add<CambioPasswordObligatorioFilter>();
});
builder.Services.AddAntiforgery(o => { o.Cookie.Name = "SIGEA.Csrf"; o.Cookie.HttpOnly = true; });
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = 45 * 1024 * 1024);
builder.Services.AddHsts(o => { o.MaxAge = TimeSpan.FromDays(365); o.IncludeSubDomains = true; });

var app = builder.Build();

// ---------- Utilidad: exportar el script SQL de la base de datos ----------
//   dotnet run -- --exportar-sql ../../database/SIGEA_Esquema.sql
if (args.Length >= 2 && args[0] == "--exportar-sql")
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<SigeaDbContext>();
    await File.WriteAllTextAsync(args[1], db.Database.GenerateCreateScript());
    Console.WriteLine($"Script generado en {Path.GetFullPath(args[1])}");
    return;
}

// ---------- Creación de la base de datos y datos iniciales ----------
using (var scope = app.Services.CreateScope())
{
    var init = scope.ServiceProvider.GetRequiredService<DbInicializador>();
    await init.InicializarAsync(config.GetValue("Sigea:CargarDatosDemo", true), config["Sigea:AdminPasswordInicial"]);
}

// ---------- Pipeline HTTP ----------
var es = new CultureInfo("es-PA");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(es),
    SupportedCultures = [es],
    SupportedUICultures = [es]
});

app.UseMiddleware<CabecerasSeguridadMiddleware>();
app.UseMiddleware<ManejadorErroresMiddleware>();
if (!app.Environment.IsDevelopment()) app.UseHsts();
// Detrás de un proxy inverso que termina TLS (Nginx, Caddy, Azure…) se desactiva con Sigea:RedirigirHttps=false.
// Las cabeceras X-Forwarded-* se aceptan con la variable ASPNETCORE_FORWARDEDHEADERS_ENABLED=true.
if (config.GetValue("Sigea:RedirigirHttps", true)) app.UseHttpsRedirection();
app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new() { Predicate = _ => false });   // solo el proceso
app.MapHealthChecks("/health");                                          // proceso + base de datos
app.MapControllerRoute("areas", "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Revalida cada 5 minutos que el usuario siga activo y refresca sus permisos.
static async Task RevalidarSesionAsync(CookieValidatePrincipalContext ctx)
{
    var marca = ctx.Principal?.FindFirst(SigeaClaims.Validado)?.Value;
    if (long.TryParse(marca, out var ticks) && DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc) < TimeSpan.FromMinutes(5)) return;

    var auth = ctx.HttpContext.RequestServices.GetRequiredService<IAuthService>();
    var sesion = await auth.ObtenerSesionAsync(ctx.Principal!.Id());
    if (sesion is null)
    {
        ctx.RejectPrincipal();
        await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return;
    }
    ctx.ReplacePrincipal(new ClaimsPrincipal(new ClaimsIdentity(SigeaClaims.Crear(sesion), CookieAuthenticationDefaults.AuthenticationScheme)));
    ctx.ShouldRenew = true;
}
