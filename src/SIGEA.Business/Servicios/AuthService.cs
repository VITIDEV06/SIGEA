using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIGEA.Business.Dtos;
using SIGEA.Business.Validacion;
using SIGEA.Data;
using SIGEA.Domain.Common;
using SIGEA.Domain.Contracts;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Servicios;

public interface IAuthService
{
    Task<Resultado<UsuarioSesion>> LoginAsync(LoginDto dto);
    Task<Resultado<UsuarioSesion>> RegistrarParticipanteAsync(RegistroParticipanteDto dto, string? ip);
    Task<Resultado> CambiarPasswordAsync(int usuarioId, CambiarPasswordDto dto);
    Task<UsuarioSesion?> ObtenerSesionAsync(int usuarioId);
}

/// <summary>
/// Autenticación. Controles OWASP A07 (Identification and Authentication Failures):
/// mensajes genéricos, bloqueo tras 5 intentos fallidos, hash PBKDF2, tiempo constante.
/// </summary>
public class AuthService(
    SigeaDbContext db,
    [FromKeyedServices(CryptoKeys.Password)] ICryptoService passwords,
    IAuditoriaService auditoria) : IAuthService
{
    public const int MaxIntentos = 5;
    public static readonly TimeSpan TiempoBloqueo = TimeSpan.FromMinutes(15);
    private const string MensajeGenerico = "Correo o contraseña incorrectos.";

    // Hash ficticio para igualar el tiempo de respuesta cuando el correo no existe (evita enumerar usuarios).
    private static string? _hashFicticio;

    public async Task<Resultado<UsuarioSesion>> LoginAsync(LoginDto dto)
    {
        var correo = Sanitizador.Correo(dto.Correo);
        if (!Validador.EsCorreoValido(correo) || string.IsNullOrEmpty(dto.Password))
            return Resultado<UsuarioSesion>.Falla(MensajeGenerico);

        var usuario = await db.Usuarios.Include(u => u.Rol).ThenInclude(r => r!.Permisos)
            .Include(u => u.Participante)
            .FirstOrDefaultAsync(u => u.Correo == correo);

        if (usuario is null)
        {
            _hashFicticio ??= passwords.Transformar("contraseña-ficticia");
            passwords.Verificar(dto.Password, _hashFicticio);
            await auditoria.RegistrarAsync(AccionAuditoria.LOGIN_FALLIDO, "Usuarios", null, new { correo, motivo = "correo no registrado" });
            return Resultado<UsuarioSesion>.Falla(MensajeGenerico);
        }

        if (usuario.BloqueadoHasta > DateTime.Now)
        {
            var minutos = Math.Ceiling((usuario.BloqueadoHasta.Value - DateTime.Now).TotalMinutes);
            return Resultado<UsuarioSesion>.Falla($"Cuenta bloqueada temporalmente por intentos fallidos. Intente de nuevo en {minutos} minuto(s).");
        }

        if (!passwords.Verificar(dto.Password, usuario.PasswordHash))
        {
            usuario.IntentosFallidos++;
            var bloqueado = usuario.IntentosFallidos >= MaxIntentos;
            if (bloqueado)
            {
                usuario.BloqueadoHasta = DateTime.Now.Add(TiempoBloqueo);
                usuario.IntentosFallidos = 0;
            }
            await db.SaveChangesAsync();
            await auditoria.RegistrarAsync(AccionAuditoria.LOGIN_FALLIDO, "Usuarios", usuario.Id.ToString(),
                new { correo, bloqueado }, usuario.Id, usuario.NombreCompleto);
            return Resultado<UsuarioSesion>.Falla(bloqueado
                ? $"Demasiados intentos fallidos. La cuenta se bloqueó por {TiempoBloqueo.TotalMinutes} minutos."
                : MensajeGenerico);
        }

        if (!usuario.Activo || usuario.Rol is not { Activo: true })
            return Resultado<UsuarioSesion>.Falla("Su cuenta está desactivada. Contacte al administrador.");

        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        usuario.UltimoAcceso = DateTime.Now;
        await db.SaveChangesAsync();
        await auditoria.RegistrarAsync(AccionAuditoria.LOGIN, "Usuarios", usuario.Id.ToString(), null, usuario.Id, usuario.NombreCompleto);

        return Resultado<UsuarioSesion>.Ok(CrearSesion(usuario), $"Bienvenido(a), {usuario.NombreCompleto}.");
    }

    public async Task<Resultado<UsuarioSesion>> RegistrarParticipanteAsync(RegistroParticipanteDto dto, string? ip)
    {
        var errores = Validador.ValidarModelo(dto);
        var correo = Sanitizador.Correo(dto.Correo);
        var cedula = Sanitizador.Cedula(dto.Cedula);

        if (!dto.AceptaTerminos) errores.Add("Debe autorizar el tratamiento de sus datos personales.");
        if (!Validador.EsCorreoValido(correo)) errores.Add("El correo no es válido.");
        if (!Validador.EsCedulaValida(cedula)) errores.Add("La cédula no tiene un formato válido (ej. 8-123-4567 o pasaporte).");
        if (!Validador.EsTelefonoValido(dto.Telefono)) errores.Add("El teléfono no es válido.");
        if (dto.FechaNacimiento is { } fn && (fn > DateTime.Today.AddYears(-12) || fn < DateTime.Today.AddYears(-100)))
            errores.Add("La fecha de nacimiento no es válida.");
        errores.AddRange(Validador.ValidarPassword(dto.Password, correo));
        if (errores.Count > 0) return Resultado<UsuarioSesion>.Falla(errores.Distinct().ToArray());

        if (await db.Usuarios.AnyAsync(u => u.Correo == correo))
            return Resultado<UsuarioSesion>.Falla("Ya existe una cuenta con ese correo.");
        if (await db.Participantes.AnyAsync(p => p.Cedula == cedula))
            return Resultado<UsuarioSesion>.Falla("Ya existe un participante registrado con esa cédula.");

        var rol = await db.Roles.Include(r => r.Permisos).FirstOrDefaultAsync(r => r.EsParticipante && r.Activo)
                  ?? throw new InvalidOperationException("No existe el rol Participante.");

        var nombre = Sanitizador.Nombre(dto.Nombre);
        var apellido = Sanitizador.Nombre(dto.Apellido);
        var usuario = new Usuario
        {
            NombreCompleto = $"{nombre} {apellido}",
            Correo = correo,
            PasswordHash = passwords.Transformar(dto.Password),
            RolId = rol.Id,
            Rol = rol,
            Participante = new Participante
            {
                Cedula = cedula,
                Nombre = nombre,
                Apellido = apellido,
                Sexo = dto.Sexo,
                FechaNacimiento = dto.FechaNacimiento?.Date,
                Telefono = Sanitizador.Telefono(dto.Telefono),
                Institucion = Sanitizador.TextoOpcional(dto.Institucion, 120),
                Tipo = dto.Tipo
            }
        };
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        return Resultado<UsuarioSesion>.Ok(CrearSesion(usuario), "¡Registro exitoso! Ya puede inscribirse en los eventos.");
    }

    public async Task<Resultado> CambiarPasswordAsync(int usuarioId, CambiarPasswordDto dto)
    {
        var usuario = await db.Usuarios.FindAsync(usuarioId);
        if (usuario is null) return Resultado.Falla("Usuario no encontrado.");
        if (!passwords.Verificar(dto.Actual, usuario.PasswordHash)) return Resultado.Falla("La contraseña actual no es correcta.");
        if (dto.Nueva != dto.Confirmar) return Resultado.Falla("Las contraseñas no coinciden.");
        if (dto.Nueva == dto.Actual) return Resultado.Falla("La nueva contraseña debe ser diferente a la actual.");
        var errores = Validador.ValidarPassword(dto.Nueva, usuario.Correo);
        if (errores.Count > 0) return Resultado.Falla(errores.ToArray());

        usuario.PasswordHash = passwords.Transformar(dto.Nueva);
        usuario.DebeCambiarPassword = false;
        await db.SaveChangesAsync();
        return Resultado.Ok("Contraseña actualizada correctamente.");
    }

    public async Task<UsuarioSesion?> ObtenerSesionAsync(int usuarioId)
    {
        var u = await db.Usuarios.AsNoTracking().Include(x => x.Rol).ThenInclude(r => r!.Permisos).Include(x => x.Participante)
            .FirstOrDefaultAsync(x => x.Id == usuarioId);
        return u is { Activo: true } ? CrearSesion(u) : null;
    }

    private static UsuarioSesion CrearSesion(Usuario u) => new(
        u.Id, u.NombreCompleto, u.Correo, u.Rol!.Nombre, u.Rol.EsParticipante,
        u.Rol.Permisos.Select(p => p.Modulo).Distinct().ToList(), u.Participante?.Id, u.DebeCambiarPassword);
}
