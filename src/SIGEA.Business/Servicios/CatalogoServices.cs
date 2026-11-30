using Microsoft.EntityFrameworkCore;
using SIGEA.Business.Dtos;
using SIGEA.Business.Infraestructura;
using SIGEA.Business.Validacion;
using SIGEA.Data.Repositorios;
using SIGEA.Domain.Common;
using SIGEA.Domain.Entities;

namespace SIGEA.Business.Servicios;

public interface ICategoriaService
{
    Task<List<Categoria>> ListarAsync(bool soloActivas = false);
    Task<List<(Categoria Categoria, int Eventos)>> ListarConConteoAsync();
    Task<CategoriaDto?> ObtenerAsync(int id);
    Task<Resultado> GuardarAsync(CategoriaDto dto);
    Task<Resultado> CambiarEstadoAsync(int id, bool activo);
}

public class CategoriaService(IRepositorio<Categoria> categorias) : ICategoriaService
{
    public Task<List<Categoria>> ListarAsync(bool soloActivas = false) =>
        categorias.Consultar().Where(c => !soloActivas || c.Activo).OrderBy(c => c.Nombre).ToListAsync();

    public async Task<List<(Categoria, int)>> ListarConConteoAsync()
    {
        var datos = await categorias.Consultar().OrderBy(c => c.Nombre)
            .Select(c => new { c, n = c.Eventos.Count }).ToListAsync();
        return datos.Select(d => (d.c, d.n)).ToList();
    }

    public async Task<CategoriaDto?> ObtenerAsync(int id)
    {
        var c = await categorias.ObtenerAsync(id);
        return c is null ? null : new CategoriaDto { Id = c.Id, Nombre = c.Nombre, Descripcion = c.Descripcion, Color = c.Color, Icono = c.Icono, Activo = c.Activo };
    }

    public async Task<Resultado> GuardarAsync(CategoriaDto dto)
    {
        var errores = Validador.ValidarModelo(dto);
        var nombre = Sanitizador.Nombre(dto.Nombre);
        if (!Validador.EsColorValido(dto.Color)) errores.Add("Color inválido.");
        if (await categorias.Consultar().AnyAsync(c => c.Nombre == nombre && c.Id != dto.Id)) errores.Add("Ya existe una categoría con ese nombre.");
        if (errores.Count > 0) return Resultado.Falla(errores.ToArray());

        var cat = dto.Id == 0 ? new Categoria() : await categorias.ObtenerAsync(dto.Id);
        if (cat is null) return Resultado.Falla("Categoría no encontrada.");
        cat.Nombre = nombre;
        cat.Descripcion = Sanitizador.TextoOpcional(dto.Descripcion, 250);
        cat.Color = dto.Color.ToUpperInvariant();
        cat.Icono = Sanitizador.Texto(dto.Icono, 40);
        if (dto.Id == 0) categorias.Agregar(cat);
        await categorias.GuardarAsync();
        return Resultado.Ok("Categoría guardada.");
    }

    public async Task<Resultado> CambiarEstadoAsync(int id, bool activo)
    {
        var cat = await categorias.ObtenerAsync(id);
        if (cat is null) return Resultado.Falla("Categoría no encontrada.");
        cat.Activo = activo;
        await categorias.GuardarAsync();
        return Resultado.Ok(activo ? "Categoría activada." : "Categoría desactivada (no se podrá usar en nuevos eventos).");
    }
}

public interface IPonenteService
{
    Task<Paginado<Ponente>> ListarAsync(string? buscar, bool? activo, int pagina);
    Task<List<Ponente>> ListarActivosAsync();
    Task<Ponente?> ObtenerAsync(int id);
    Task<Resultado<int>> GuardarAsync(PonenteDto dto, Stream? foto, string? nombreFoto, long tamanoFoto);
    Task<Resultado> CambiarEstadoAsync(int id, bool activo);
}

public class PonenteService(IRepositorio<Ponente> ponentes, IImagenService imagenes) : IPonenteService
{
    public Task<Paginado<Ponente>> ListarAsync(string? buscar, bool? activo, int pagina)
    {
        var q = ponentes.Consultar();
        buscar = Sanitizador.Busqueda(buscar);
        if (buscar is not null) q = q.Where(p => p.Nombre.Contains(buscar) || p.Apellido.Contains(buscar) || p.Especialidad!.Contains(buscar) || p.Institucion!.Contains(buscar));
        if (activo.HasValue) q = q.Where(p => p.Activo == activo);
        return q.OrderBy(p => p.Apellido).ThenBy(p => p.Nombre).PaginarAsync(pagina, 12);
    }

    public Task<List<Ponente>> ListarActivosAsync() =>
        ponentes.Consultar().Where(p => p.Activo).OrderBy(p => p.Apellido).ToListAsync();

    public Task<Ponente?> ObtenerAsync(int id) =>
        ponentes.Consultar().Include(p => p.Eventos).ThenInclude(e => e.Evento).FirstOrDefaultAsync(p => p.Id == id);

    public async Task<Resultado<int>> GuardarAsync(PonenteDto dto, Stream? foto, string? nombreFoto, long tamanoFoto)
    {
        var errores = Validador.ValidarModelo(dto);
        var correo = string.IsNullOrWhiteSpace(dto.Correo) ? null : Sanitizador.Correo(dto.Correo);
        if (correo is not null && !Validador.EsCorreoValido(correo)) errores.Add("Correo inválido.");
        if (errores.Count > 0) return Resultado<int>.Falla(errores.ToArray());

        var p = dto.Id == 0 ? new Ponente() : await ponentes.ObtenerAsync(dto.Id);
        if (p is null) return Resultado<int>.Falla("Ponente no encontrado.");

        if (foto is not null && tamanoFoto > 0)
        {
            var img = await imagenes.GuardarAsync(foto, nombreFoto ?? "foto.jpg", tamanoFoto, "ponentes", ImagenService.FotoGrande, ImagenService.FotoThumb);
            if (!img.Exito) return Resultado<int>.Falla(img.Errores.ToArray());
            imagenes.Eliminar(p.FotoRuta, p.FotoThumbRuta);
            p.FotoRuta = img.Valor!.Ruta;
            p.FotoThumbRuta = img.Valor.ThumbRuta;
        }

        p.Nombre = Sanitizador.Nombre(dto.Nombre);
        p.Apellido = Sanitizador.Nombre(dto.Apellido);
        p.Correo = correo;
        p.Especialidad = Sanitizador.TextoOpcional(dto.Especialidad, 100);
        p.Institucion = Sanitizador.TextoOpcional(dto.Institucion, 120);
        p.Biografia = Sanitizador.Multilinea(dto.Biografia, 1500);
        if (dto.Id == 0) ponentes.Agregar(p);
        await ponentes.GuardarAsync();
        return Resultado<int>.Ok(p.Id, "Ponente guardado.");
    }

    public async Task<Resultado> CambiarEstadoAsync(int id, bool activo)
    {
        var p = await ponentes.ObtenerAsync(id);
        if (p is null) return Resultado.Falla("Ponente no encontrado.");
        p.Activo = activo;
        await ponentes.GuardarAsync();
        return Resultado.Ok(activo ? "Ponente activado." : "Ponente desactivado.");
    }
}
