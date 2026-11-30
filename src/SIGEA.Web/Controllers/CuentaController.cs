using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SIGEA.Business.Dtos;
using SIGEA.Business.Servicios;
using SIGEA.Domain.Enums;
using SIGEA.Web.Infraestructura;

namespace SIGEA.Web.Controllers;

[Route("cuenta")]
public class CuentaController(IAuthService auth, IAuditoriaService auditoria, ILogger<CuentaController> log) : BaseController
{
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirigirSegunRol(returnUrl);
        return View(new LoginDto { ReturnUrl = returnUrl });
    }

    [HttpPost("login"), EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
        try
        {
            var r = await auth.LoginAsync(dto);
            if (!r.Exito)
            {
                ModelState.AddModelError(string.Empty, r.Mensaje);
                dto.Password = string.Empty;
                return View(dto);
            }
            await IniciarSesionAsync(r.Valor!, dto.Recordarme);
            Exito(r.Mensaje);
            return r.Valor!.DebeCambiarPassword ? RedirectToAction(nameof(CambiarPassword)) : RedirigirSegunRol(dto.ReturnUrl, r.Valor);
        }
        catch (Exception ex)
        {
            // Control de errores específico del login: nunca se revela el detalle técnico.
            log.LogError(ex, "Error en el inicio de sesión de {Correo}", dto.Correo);
            ModelState.AddModelError(string.Empty, "No fue posible iniciar sesión en este momento. Intente más tarde.");
            return View(dto);
        }
    }

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout()
    {
        await auditoria.RegistrarAsync(AccionAuditoria.LOGOUT, "Usuarios", UsuarioId.ToString());
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        Exito("Sesión cerrada correctamente.");
        return RedirectToAction("Index", "Home");
    }

    [HttpGet("registro")]
    public IActionResult Registro() => User.Identity?.IsAuthenticated == true ? RedirigirSegunRol(null) : View(new RegistroParticipanteDto());

    [HttpPost("registro"), EnableRateLimiting("login")]
    public async Task<IActionResult> Registro(RegistroParticipanteDto dto, string? returnUrl)
    {
        if (!ModelState.IsValid) return View(dto);
        var r = await auth.RegistrarParticipanteAsync(dto, Ip);
        if (!r.Exito)
        {
            AgregarErrores(r);
            dto.Password = dto.ConfirmarPassword = string.Empty;
            return View(dto);
        }
        await IniciarSesionAsync(r.Valor!, false);
        Exito(r.Mensaje);
        return VolverA(returnUrl ?? Url.Action("Eventos", "Home"));
    }

    [HttpGet("cambiar-password"), Authorize]
    public IActionResult CambiarPassword() => View(new CambiarPasswordDto());

    [HttpPost("cambiar-password"), Authorize]
    public async Task<IActionResult> CambiarPassword(CambiarPasswordDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
        var r = await auth.CambiarPasswordAsync(UsuarioId, dto);
        if (!r.Exito) { AgregarErrores(r); return View(new CambiarPasswordDto()); }

        // Se renueva la cookie (ya no debe cambiar la contraseña).
        var sesion = await auth.ObtenerSesionAsync(UsuarioId);
        if (sesion is not null) await IniciarSesionAsync(sesion, false);
        Exito(r.Mensaje);
        return RedirigirSegunRol(null, sesion);
    }

    [HttpGet("acceso-denegado")]
    public IActionResult AccesoDenegado()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;   // código HTTP correcto para clientes y monitoreo
        return View();
    }

    private async Task IniciarSesionAsync(UsuarioSesion sesion, bool persistente)
    {
        var identidad = new ClaimsIdentity(SigeaClaims.Crear(sesion), CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad),
            new AuthenticationProperties { IsPersistent = persistente });
    }

    private IActionResult RedirigirSegunRol(string? returnUrl, UsuarioSesion? sesion = null)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        var esParticipante = sesion?.EsParticipante ?? User.EsParticipante();
        return esParticipante ? RedirectToAction("Index", "Portal") : RedirectToAction("Index", "Dashboard", new { area = "Admin" });
    }
}
