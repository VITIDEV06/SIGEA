using Microsoft.AspNetCore.Mvc;
using SIGEA.Domain.Common;

namespace SIGEA.Web.Infraestructura;

/// <summary>Controlador base: utilidades comunes para mensajes y datos del usuario (DRY).</summary>
public abstract class BaseController : Controller
{
    protected int UsuarioId => User.Id();
    protected int? ParticipanteId => User.ParticipanteId();
    protected string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    protected void Exito(string mensaje) => TempData["Exito"] = mensaje;
    protected void Error(string mensaje) => TempData["Error"] = mensaje;

    /// <summary>Muestra el mensaje del resultado como alerta (verde o roja).</summary>
    protected void Mostrar(Resultado r)
    {
        if (r.Exito) Exito(r.Mensaje);
        else Error(string.Join("\n", r.Errores.Count > 0 ? r.Errores : [r.Mensaje]));
    }

    /// <summary>Copia los errores de negocio al ModelState para mostrarlos junto al formulario.</summary>
    protected void AgregarErrores(Resultado r)
    {
        foreach (var e in r.Errores) ModelState.AddModelError(string.Empty, e);
    }

    protected IActionResult Excel(byte[] contenido, string nombre) =>
        File(contenido, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{nombre}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");

    protected IActionResult VolverA(string? returnUrl, string accion = "Index") =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(accion);
}
