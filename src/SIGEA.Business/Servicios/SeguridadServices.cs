using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIGEA.Business.Dtos;
using SIGEA.Business.Validacion;
using SIGEA.Data.Repositorios;
using SIGEA.Domain.Common;
using SIGEA.Domain.Contracts;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Servicios;

public interface IUsuarioService
{
    Task<Paginado<Usuario>> ListarAsync(string? buscar, int? rolId, bool? activo, int pagina, bool incluirParticipantes = false);
    Task<UsuarioDto?> ObtenerAsync(int id);
    Task<Resultado<int>> CrearAsync(UsuarioDto dto);
    Task<Resultado> ActualizarAsync(UsuarioDto dto, int usuarioActualId);
    Task<Resultado> CambiarEstadoAsync(int id, bool activo, int usuarioActualId);
    Task<Resultado<string>> RestablecerPasswordAsync(int id);
}

/// <summary>
/// Módulo de Registro de Usuarios administrativos/operativos.
/// Los usuarios NUNCA se eliminan: se dan de baja con Activo = 0.
/// </summary>
public class UsuarioService(
    IRepositorio<Usuario> usuarios,
    IRepositorio<Rol> roles,
    [FromKeyedServices(CryptoKeys.Password)] ICryptoService passwords) : IUsuarioService
{
    public Task<Paginado<Usuario>> ListarAsync(string? buscar, int? rolId, bool? activo, int pagina, bool incluirParticipantes = false)
    {
        var q = usuarios.Consultar().Include(u => u.Rol).AsQueryable();
        if (!incluirParticipantes) q = q.Where(u => !u.Rol!.EsParticipante);
        buscar = Sanitizador.Busqueda(buscar);
        if (buscar is not null) q = q.Where(u => u.NombreCompleto.Contains(buscar) || u.Correo.Contains(buscar));
        if (rolId > 0) q = q.Where(u => u.RolId == rolId);
        if (activo.HasValue) q = q.Where(u => u.Activo == activo);
        return q.OrderBy(u => u.NombreCompleto).PaginarAsync(pagina, 10);
    }

    public async Task<UsuarioDto?> ObtenerAsync(int id)
    {
        var u = await usuarios.Consultar().FirstOrDefaultAsync(x => x.Id == id);
        return u is null ? null : new UsuarioDto { Id = u.Id, NombreCompleto = u.NombreCompleto, Correo = u.Correo, RolId = u.RolId, Activo = u.Activo };
    }

    public async Task<Resultado<int>> CrearAsync(UsuarioDto dto)
    {
        var (errores, correo, nombre) = await ValidarAsync(dto);
        errores.AddRange(Validador.ValidarPassword(dto.Password, correo));
        if (errores.Count > 0) return Resultado<int>.Falla(errores.ToArray());

        var u = new Usuario
        {
            NombreCompleto = nombre,
            Correo = correo,
            RolId = dto.RolId,
            PasswordHash = passwords.Transformar(dto.Password!),
            DebeCambiarPassword = true,
            Activo = true
        };
        usuarios.Agregar(u);
        await usuarios.GuardarAsync();
        return Resultado<int>.Ok(u.Id, "Usuario registrado. Deberá cambiar su contraseña en el primer ingreso.");
    }

    public async Task<Resultado> ActualizarAsync(UsuarioDto dto, int usuarioActualId)
    {
        var u = await usuarios.Query().FirstOrDefaultAsync(x => x.Id == dto.Id);
        if (u is null) return Resultado.Falla("Usuario no encontrado.");
        var (errores, correo, nombre) = await ValidarAsync(dto);
        if (u.Id == usuarioActualId && u.RolId != dto.RolId) errores.Add("No puede cambiar su propio rol.");
        if (errores.Count > 0) return Resultado.Falla(errores.ToArray());

        u.NombreCompleto = nombre;
        u.Correo = correo;
        u.RolId = dto.RolId;
        await usuarios.GuardarAsync();
        return Resultado.Ok("Usuario actualizado.");
    }

    public async Task<Resultado> CambiarEstadoAsync(int id, bool activo, int usuarioActualId)
    {
        if (id == usuarioActualId && !activo) return Resultado.Falla("No puede desactivar su propia cuenta.");
        var u = await usuarios.ObtenerAsync(id);
        if (u is null) return Resultado.Falla("Usuario no encontrado.");
        u.Activo = activo;
        if (activo) { u.IntentosFallidos = 0; u.BloqueadoHasta = null; }
        await usuarios.GuardarAsync();
        return Resultado.Ok(activo ? "Usuario reactivado." : "Usuario dado de baja (Activo = 0). Su historial se conserva.");
    }

    public async Task<Resultado<string>> RestablecerPasswordAsync(int id)
    {
        var u = await usuarios.ObtenerAsync(id);
        if (u is null) return Resultado<string>.Falla("Usuario no encontrado.");
        var temporal = GenerarTemporal();
        u.PasswordHash = passwords.Transformar(temporal);
        u.DebeCambiarPassword = true;
        u.IntentosFallidos = 0;
        u.BloqueadoHasta = null;
        await usuarios.GuardarAsync();
        return Resultado<string>.Ok(temporal, "Contraseña temporal generada. Compártala de forma segura; se pedirá cambiarla al ingresar.");
    }

    private async Task<(List<string> Errores, string Correo, string Nombre)> ValidarAsync(UsuarioDto dto)
    {
        var errores = Validador.ValidarModelo(dto);
        var correo = Sanitizador.Correo(dto.Correo);
        var nombre = Sanitizador.Nombre(dto.NombreCompleto, 120);
        if (!Validador.EsCorreoValido(correo)) errores.Add("El correo no es válido.");
        if (nombre.Length < 3) errores.Add("El nombre es demasiado corto.");
        if (await usuarios.Consultar().AnyAsync(u => u.Correo == correo && u.Id != dto.Id)) errores.Add("Ya existe un usuario con ese correo.");
        var rol = await roles.Consultar().FirstOrDefaultAsync(r => r.Id == dto.RolId);
        if (rol is null || !rol.Activo) errores.Add("El rol seleccionado no es válido.");
        else if (rol.EsParticipante) errores.Add("Los participantes se registran desde el portal público.");
        return (errores, correo, nombre);
    }

    private static string GenerarTemporal()
    {
        const string letras = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz";
        const string digitos = "23456789";
        var chars = Enumerable.Range(0, 8).Select(_ => letras[RandomNumberGenerator.GetInt32(letras.Length)])
            .Concat(Enumerable.Range(0, 3).Select(_ => digitos[RandomNumberGenerator.GetInt32(digitos.Length)]))
            .Append('#').ToArray();
        RandomNumberGenerator.Shuffle(chars.AsSpan());
        return "S" + new string(chars) + "a";
    }
}

public interface IRolService
{
    Task<List<Rol>> ListarAsync(bool soloActivos = false);
    Task<RolDto?> ObtenerAsync(int id);
    Task<Resultado> GuardarAsync(RolDto dto);
    Task<Resultado> CambiarEstadoAsync(int id, bool activo);
}

/// <summary>Roles y su alcance (módulos permitidos).</summary>
public class RolService(IRepositorio<Rol> roles) : IRolService
{
    public Task<List<Rol>> ListarAsync(bool soloActivos = false) =>
        roles.Consultar().Include(r => r.Permisos).Include(r => r.Usuarios)
            .Where(r => !soloActivos || r.Activo).OrderBy(r => r.Id).ToListAsync();

    public async Task<RolDto?> ObtenerAsync(int id)
    {
        var r = await roles.Consultar().Include(x => x.Permisos).FirstOrDefaultAsync(x => x.Id == id);
        return r is null ? null : new RolDto { Id = r.Id, Nombre = r.Nombre, Descripcion = r.Descripcion, EsSistema = r.EsSistema, Modulos = r.Permisos.Select(p => p.Modulo).ToList() };
    }

    public async Task<Resultado> GuardarAsync(RolDto dto)
    {
        var errores = Validador.ValidarModelo(dto);
        var nombre = Sanitizador.Texto(dto.Nombre, 50);
        if (await roles.Consultar().AnyAsync(r => r.Nombre == nombre && r.Id != dto.Id)) errores.Add("Ya existe un rol con ese nombre.");
        var modulos = dto.Modulos.Where(m => Enum.IsDefined(m)).Distinct().ToList();
        if (errores.Count > 0) return Resultado.Falla(errores.ToArray());

        Rol rol;
        if (dto.Id == 0)
        {
            if (modulos.Count == 0) return Resultado.Falla("Seleccione al menos un módulo.");
            rol = new Rol { Nombre = nombre };
            roles.Agregar(rol);
        }
        else
        {
            rol = await roles.Query().Include(r => r.Permisos).FirstOrDefaultAsync(r => r.Id == dto.Id) ?? throw new KeyNotFoundException();
            if (rol.EsSistema)
            {
                // Los roles del sistema mantienen su nombre y alcance para no dejar el sistema sin administrador.
                rol.Descripcion = Sanitizador.TextoOpcional(dto.Descripcion, 250);
                await roles.GuardarAsync();
                return Resultado.Ok("Descripción actualizada. El alcance de los roles del sistema es fijo.");
            }
            if (modulos.Count == 0) return Resultado.Falla("Seleccione al menos un módulo.");
            rol.Nombre = nombre;
            rol.Permisos.Clear();
        }
        rol.Descripcion = Sanitizador.TextoOpcional(dto.Descripcion, 250);
        foreach (var m in modulos) rol.Permisos.Add(new RolPermiso { Modulo = m });
        await roles.GuardarAsync();
        return Resultado.Ok("Rol guardado. Los cambios de permisos aplican en el próximo inicio de sesión de sus usuarios.");
    }

    public async Task<Resultado> CambiarEstadoAsync(int id, bool activo)
    {
        var rol = await roles.ObtenerAsync(id);
        if (rol is null) return Resultado.Falla("Rol no encontrado.");
        if (rol.EsSistema) return Resultado.Falla("Los roles del sistema no se pueden desactivar.");
        rol.Activo = activo;
        await roles.GuardarAsync();
        return Resultado.Ok(activo ? "Rol activado." : "Rol desactivado: sus usuarios no podrán iniciar sesión.");
    }
}
