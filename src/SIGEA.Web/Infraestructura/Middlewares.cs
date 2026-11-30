using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SIGEA.Business.Servicios;

namespace SIGEA.Web.Infraestructura;

/// <summary>
/// CONTROL GLOBAL DE ERRORES. Cualquier excepción no controlada se registra como evidencia
/// (tabla ErrorLogs + log) y el usuario ve una página amigable con un código de referencia,
/// SIN detalles técnicos (OWASP A05 / A09).
/// </summary>
public class ManejadorErroresMiddleware(RequestDelegate next, ILogger<ManejadorErroresMiddleware> log)
{
    public async Task InvokeAsync(HttpContext ctx, IErrorLogService errores)
    {
        try
        {
            await next(ctx);
        }
        catch (Exception ex) when (!ctx.Response.HasStarted && ex is not OperationCanceledException)
        {
            var referencia = await errores.RegistrarAsync(ex, ctx.Request.Path + ctx.Request.QueryString, ctx.Request.Method,
                ctx.User.Identity?.Name, ctx.Connection.RemoteIpAddress?.ToString());
            log.LogError(ex, "Error no controlado. Referencia {Referencia}", referencia);

            ctx.Response.Clear();
            ctx.Response.Redirect($"/error/500?ref={referencia}");
        }
    }
}

/// <summary>Cabeceras de seguridad HTTP (OWASP Secure Headers Project).</summary>
public class CabecerasSeguridadMiddleware(RequestDelegate next)
{
    private const string Csp =
        "default-src 'self'; img-src 'self' data: blob:; script-src 'self'; style-src 'self' 'unsafe-inline'; " +
        "font-src 'self'; media-src 'self' blob:; connect-src 'self'; frame-ancestors 'none'; form-action 'self'; base-uri 'self'; object-src 'none'";

    public Task InvokeAsync(HttpContext ctx)
    {
        var h = ctx.Response.Headers;
        h["Content-Security-Policy"] = Csp;
        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "strict-origin-when-cross-origin";
        h["Permissions-Policy"] = "camera=(self), microphone=(), geolocation=(), payment=()";
        h["Cross-Origin-Opener-Policy"] = "same-origin";
        h.Remove("Server");
        h.Remove("X-Powered-By");
        return next(ctx);
    }
}

/// <summary>Obliga a cambiar la contraseña temporal antes de usar el sistema.</summary>
public class CambioPasswordObligatorioFilter : IAsyncActionFilter
{
    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        var controlador = context.RouteData.Values["controller"]?.ToString();
        var accion = context.RouteData.Values["action"]?.ToString();
        if (user.HasClaim(SigeaClaims.DebeCambiar, "1") && controlador != "Cuenta" && accion != "Error")
        {
            context.Result = new RedirectToActionResult("CambiarPassword", "Cuenta", new { area = "" });
            return Task.CompletedTask;
        }
        return next();
    }
}
