using Microsoft.EntityFrameworkCore;
using SIGEA.Business.Dtos;
using SIGEA.Business.Validacion;
using SIGEA.Data;
using SIGEA.Data.Repositorios;
using SIGEA.Domain.Common;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Servicios;

public interface IParticipanteService
{
    Task<Paginado<Participante>> ListarAsync(string? buscar, TipoParticipante? tipo, Sexo? sexo, int pagina);
    Task<Participante?> ObtenerAsync(int id);
    Task<PerfilDto?> ObtenerPerfilAsync(int participanteId);
    Task<Resultado> ActualizarPerfilAsync(int participanteId, PerfilDto dto);
}

public class ParticipanteService(SigeaDbContext db) : IParticipanteService
{
    public Task<Paginado<Participante>> ListarAsync(string? buscar, TipoParticipante? tipo, Sexo? sexo, int pagina)
    {
        var q = db.Participantes.AsNoTracking().Include(p => p.Usuario).Include(p => p.Inscripciones).AsQueryable();
        buscar = Sanitizador.Busqueda(buscar);
        if (buscar is not null) q = q.Where(p => p.Nombre.Contains(buscar) || p.Apellido.Contains(buscar) || p.Cedula.Contains(buscar) || p.Institucion!.Contains(buscar) || p.Usuario!.Correo.Contains(buscar));
        if (tipo.HasValue) q = q.Where(p => p.Tipo == tipo);
        if (sexo.HasValue) q = q.Where(p => p.Sexo == sexo);
        return q.AsSplitQuery().OrderBy(p => p.Apellido).ThenBy(p => p.Nombre).PaginarAsync(pagina, 15);
    }

    public Task<Participante?> ObtenerAsync(int id) =>
        db.Participantes.AsNoTracking().Include(p => p.Usuario)
            .Include(p => p.Inscripciones).ThenInclude(i => i.Evento)
            .Include(p => p.Inscripciones).ThenInclude(i => i.Certificado)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<PerfilDto?> ObtenerPerfilAsync(int participanteId)
    {
        var p = await db.Participantes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == participanteId);
        return p is null ? null : new PerfilDto { Telefono = p.Telefono, Institucion = p.Institucion, Tipo = p.Tipo, Sexo = p.Sexo, FechaNacimiento = p.FechaNacimiento };
    }

    /// <summary>
    /// El participante solo puede editar datos de contacto. Nombre y cédula quedan fijos porque
    /// forman parte del contenido firmado de sus certificados.
    /// </summary>
    public async Task<Resultado> ActualizarPerfilAsync(int participanteId, PerfilDto dto)
    {
        var errores = Validador.ValidarModelo(dto);
        if (!Validador.EsTelefonoValido(dto.Telefono)) errores.Add("Teléfono inválido.");
        if (dto.FechaNacimiento is { } fn && (fn > DateTime.Today.AddYears(-12) || fn < DateTime.Today.AddYears(-100))) errores.Add("Fecha de nacimiento inválida.");
        if (errores.Count > 0) return Resultado.Falla(errores.ToArray());

        var p = await db.Participantes.FindAsync(participanteId);
        if (p is null) return Resultado.Falla("Participante no encontrado.");
        p.Telefono = Sanitizador.Telefono(dto.Telefono);
        p.Institucion = Sanitizador.TextoOpcional(dto.Institucion, 120);
        p.Tipo = dto.Tipo;
        p.Sexo = dto.Sexo;
        p.FechaNacimiento = dto.FechaNacimiento?.Date;
        await db.SaveChangesAsync();
        return Resultado.Ok("Perfil actualizado.");
    }
}
