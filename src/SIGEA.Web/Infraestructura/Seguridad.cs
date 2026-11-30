using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using SIGEA.Business.Dtos;
using SIGEA.Domain.Contracts;
using SIGEA.Domain.Enums;

namespace SIGEA.Web.Infraestructura;

/// <summary>Nombres de los claims propios de SIGEA.</summary>
public static class SigeaClaims
{
    public const string Modulo = "sigea:modulo";
    public const string ParticipanteId = "sigea:participante";
    public const string DebeCambiar = "sigea:debe_cambiar";
    public const string Validado = "sigea:validado";
    public const string PoliticaParticipante = "Participante";
    public const string PoliticaPersonal = "Personal";

    public static string Politica(Modulo m) => $"Modulo.{m}";

    public static List<Claim> Crear(UsuarioSesion s)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, s.Id.ToString()),
            new(ClaimTypes.Name, s.Nombre),
            new(ClaimTypes.Email, s.Correo),
            new(ClaimTypes.Role, s.Rol),
            new(Validado, DateTime.UtcNow.Ticks.ToString())
        };
        claims.AddRange(s.Modulos.Select(m => new Claim(Modulo, m.ToString())));
        if (s.ParticipanteId.HasValue) claims.Add(new Claim(ParticipanteId, s.ParticipanteId.Value.ToString()));
        if (s.DebeCambiarPassword) claims.Add(new Claim(DebeCambiar, "1"));
        return claims;
    }
}

public static class ClaimsPrincipalExtensions
{
    public static int Id(this ClaimsPrincipal u) => int.TryParse(u.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    public static int? ParticipanteId(this ClaimsPrincipal u) => int.TryParse(u.FindFirstValue(SigeaClaims.ParticipanteId), out var id) ? id : null;
    public static bool EsParticipante(this ClaimsPrincipal u) => u.HasClaim(c => c.Type == SigeaClaims.ParticipanteId);
    public static bool Puede(this ClaimsPrincipal u, Modulo m) => u.HasClaim(SigeaClaims.Modulo, m.ToString());
    public static bool EsPersonal(this ClaimsPrincipal u) => u.Identity?.IsAuthenticated == true && u.HasClaim(c => c.Type == SigeaClaims.Modulo);
}

/// <summary>Restringe un controlador/acción a los roles que tengan permiso sobre el módulo indicado.</summary>
public sealed class PermisoAttribute(Modulo modulo) : AuthorizeAttribute(SigeaClaims.Politica(modulo));

/// <summary>Implementación web de <see cref="IUsuarioActual"/> (la capa de datos la usa para la auditoría).</summary>
public class UsuarioActualHttp(IHttpContextAccessor http) : IUsuarioActual
{
    public int? Id => http.HttpContext?.User.Identity?.IsAuthenticated == true ? http.HttpContext.User.Id() : null;
    public string? Nombre => http.HttpContext?.User.Identity?.IsAuthenticated == true ? http.HttpContext.User.Identity!.Name : null;
    public string? Ip => http.HttpContext?.Connection.RemoteIpAddress?.ToString();
}
