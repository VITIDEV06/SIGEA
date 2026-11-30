using Microsoft.EntityFrameworkCore;
using SIGEA.Business.Dtos;
using SIGEA.Business.Infraestructura;
using SIGEA.Business.Validacion;
using SIGEA.Data;
using SIGEA.Data.Repositorios;
using SIGEA.Domain.Common;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Servicios;

public record ArchivoSubido(Stream Contenido, string Nombre, long Tamano);

public interface IEventoService
{
    Task<Paginado<Evento>> ListarAsync(string? buscar, int? categoriaId, EstadoEvento? estado, int pagina);
    /// <summary>Eventos publicados o en curso cuyo rango de fechas incluye el día indicado (panel de check-in).</summary>
    Task<List<Evento>> ListarDelDiaAsync(DateTime dia);
    Task<Paginado<Evento>> ListarPublicosAsync(string? buscar, int? categoriaId, int pagina, int tamano = 9);
    Task<Evento?> ObtenerDetalleAsync(int id);
    Task<EventoDto?> ObtenerParaEditarAsync(int id);
    Task<Resultado<int>> GuardarAsync(EventoDto dto, IReadOnlyList<ArchivoSubido> imagenesNuevas);
    Task<Resultado> EliminarImagenAsync(int imagenId);
    Task<Resultado> MarcarPrincipalAsync(int imagenId);
    Task<Resultado> CambiarEstadoAsync(int id, EstadoEvento nuevo, string? motivo);
    Task<int> CuposDisponiblesAsync(int eventoId);
    IReadOnlyList<EstadoEvento> TransicionesPermitidas(EstadoEvento actual);
}

/// <summary>Gestión de eventos, galería de imágenes y su máquina de estados.</summary>
public class EventoService(SigeaDbContext db, IImagenService imagenes) : IEventoService
{
    public const int MinimoImagenesParaPublicar = 2;

    /// <summary>Máquina de estados del evento (ver Diagrama de Estados en la documentación).</summary>
    private static readonly Dictionary<EstadoEvento, EstadoEvento[]> Transiciones = new()
    {
        [EstadoEvento.Borrador] = [EstadoEvento.Publicado, EstadoEvento.Cancelado],
        [EstadoEvento.Publicado] = [EstadoEvento.EnCurso, EstadoEvento.Borrador, EstadoEvento.Cancelado],
        [EstadoEvento.EnCurso] = [EstadoEvento.Finalizado, EstadoEvento.Cancelado],
        [EstadoEvento.Finalizado] = [],
        [EstadoEvento.Cancelado] = [],
    };

    public IReadOnlyList<EstadoEvento> TransicionesPermitidas(EstadoEvento actual) => Transiciones[actual];

    public Task<Paginado<Evento>> ListarAsync(string? buscar, int? categoriaId, EstadoEvento? estado, int pagina)
    {
        var q = db.Eventos.AsNoTracking().Include(e => e.Categoria).Include(e => e.Imagenes).Include(e => e.Inscripciones).AsQueryable();
        buscar = Sanitizador.Busqueda(buscar);
        if (buscar is not null) q = q.Where(e => e.Titulo.Contains(buscar) || e.Codigo.Contains(buscar) || e.Lugar!.Contains(buscar));
        if (categoriaId > 0) q = q.Where(e => e.CategoriaId == categoriaId);
        if (estado.HasValue) q = q.Where(e => e.Estado == estado);
        return q.AsSplitQuery().OrderByDescending(e => e.FechaInicio).PaginarAsync(pagina, 10);
    }

    public Task<List<Evento>> ListarDelDiaAsync(DateTime dia)
    {
        var inicioDia = dia.Date;
        var finDia = inicioDia.AddDays(1);
        return db.Eventos.AsNoTracking().Include(e => e.Categoria)
            .Where(e => (e.Estado == EstadoEvento.Publicado || e.Estado == EstadoEvento.EnCurso)
                        && e.FechaInicio < finDia && e.FechaFin >= inicioDia)
            .OrderBy(e => e.FechaInicio)
            .ToListAsync();
    }

    public Task<Paginado<Evento>> ListarPublicosAsync(string? buscar, int? categoriaId, int pagina, int tamano = 9)
    {
        var q = db.Eventos.AsNoTracking().Include(e => e.Categoria).Include(e => e.Imagenes).Include(e => e.Inscripciones)
            .Where(e => (e.Estado == EstadoEvento.Publicado || e.Estado == EstadoEvento.EnCurso) && e.FechaFin >= DateTime.Now);
        buscar = Sanitizador.Busqueda(buscar);
        if (buscar is not null) q = q.Where(e => e.Titulo.Contains(buscar) || e.Descripcion.Contains(buscar));
        if (categoriaId > 0) q = q.Where(e => e.CategoriaId == categoriaId);
        return q.AsSplitQuery().OrderBy(e => e.FechaInicio).PaginarAsync(pagina, tamano);
    }

    public Task<Evento?> ObtenerDetalleAsync(int id) =>
        db.Eventos.AsNoTracking()
            .Include(e => e.Categoria)
            .Include(e => e.Imagenes)
            .Include(e => e.Ponentes).ThenInclude(p => p.Ponente)
            .Include(e => e.Inscripciones)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id);

    public async Task<EventoDto?> ObtenerParaEditarAsync(int id)
    {
        var e = await db.Eventos.AsNoTracking().Include(x => x.Ponentes).FirstOrDefaultAsync(x => x.Id == id);
        return e is null ? null : new EventoDto
        {
            Id = e.Id, Codigo = e.Codigo, Titulo = e.Titulo, Descripcion = e.Descripcion, CategoriaId = e.CategoriaId,
            Modalidad = e.Modalidad, Lugar = e.Lugar, EnlaceVirtual = e.EnlaceVirtual, FechaInicio = e.FechaInicio,
            FechaFin = e.FechaFin, HorasAcademicas = e.HorasAcademicas, Cupo = e.Cupo, Estado = e.Estado,
            PonenteIds = e.Ponentes.Select(p => p.PonenteId).ToList()
        };
    }

    public async Task<Resultado<int>> GuardarAsync(EventoDto dto, IReadOnlyList<ArchivoSubido> imagenesNuevas)
    {
        var errores = Validador.ValidarModelo(dto);
        if (dto.FechaFin <= dto.FechaInicio) errores.Add("La fecha de fin debe ser posterior a la de inicio.");
        if (dto.Modalidad != Modalidad.Virtual && string.IsNullOrWhiteSpace(dto.Lugar)) errores.Add("Indique el lugar del evento presencial/híbrido.");
        if (dto.Modalidad != Modalidad.Presencial && string.IsNullOrWhiteSpace(dto.EnlaceVirtual)) errores.Add("Indique el enlace del evento virtual/híbrido.");
        if (!string.IsNullOrWhiteSpace(dto.EnlaceVirtual) && !dto.EnlaceVirtual.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            errores.Add("El enlace virtual debe usar https://");
        if (!await db.Categorias.AnyAsync(c => c.Id == dto.CategoriaId && c.Activo)) errores.Add("La categoría seleccionada no es válida.");
        if (imagenesNuevas.Count > 10) errores.Add("Puede subir como máximo 10 imágenes a la vez.");

        Evento? ev = null;
        if (dto.Id != 0)
        {
            ev = await db.Eventos.Include(e => e.Ponentes).Include(e => e.Imagenes).Include(e => e.Inscripciones).FirstOrDefaultAsync(e => e.Id == dto.Id);
            if (ev is null) return Resultado<int>.Falla("Evento no encontrado.");
            if (ev.Estado is EstadoEvento.Finalizado or EstadoEvento.Cancelado) errores.Add("No se puede modificar un evento finalizado o cancelado.");
            var ocupados = ev.Inscripciones.Count(i => i.Estado is EstadoInscripcion.Confirmada or EstadoInscripcion.Asistio);
            if (dto.Cupo < ocupados) errores.Add($"El cupo no puede ser menor a los {ocupados} inscritos confirmados.");
        }
        else if (dto.FechaInicio < DateTime.Now.AddHours(-1))
        {
            errores.Add("La fecha de inicio no puede estar en el pasado.");
        }
        if (errores.Count > 0) return Resultado<int>.Falla(errores.Distinct().ToArray());

        if (ev is null)
        {
            ev = new Evento { Codigo = await GenerarCodigoAsync(), Estado = EstadoEvento.Borrador };
            db.Eventos.Add(ev);
        }

        ev.Titulo = Sanitizador.Texto(dto.Titulo, 150);
        ev.Descripcion = Sanitizador.Multilinea(dto.Descripcion, 4000);
        ev.CategoriaId = dto.CategoriaId;
        ev.Modalidad = dto.Modalidad;
        ev.Lugar = dto.Modalidad == Modalidad.Virtual ? null : Sanitizador.TextoOpcional(dto.Lugar, 150);
        ev.EnlaceVirtual = dto.Modalidad == Modalidad.Presencial ? null : Sanitizador.TextoOpcional(dto.EnlaceVirtual, 300);
        ev.FechaInicio = dto.FechaInicio;
        ev.FechaFin = dto.FechaFin;
        ev.HorasAcademicas = dto.HorasAcademicas;
        ev.Cupo = dto.Cupo;

        // Sincroniza ponentes (muchos a muchos).
        var validos = await db.Ponentes.Where(p => dto.PonenteIds.Contains(p.Id) && p.Activo).Select(p => p.Id).ToListAsync();
        foreach (var quitar in ev.Ponentes.Where(p => !validos.Contains(p.PonenteId)).ToList()) ev.Ponentes.Remove(quitar);
        foreach (var id in validos.Where(id => ev.Ponentes.All(p => p.PonenteId != id))) ev.Ponentes.Add(new EventoPonente { PonenteId = id });

        // Galería: imagen grande + miniatura uniforme.
        var orden = ev.Imagenes.Count == 0 ? 0 : ev.Imagenes.Max(i => i.Orden) + 1;
        foreach (var archivo in imagenesNuevas)
        {
            var img = await imagenes.GuardarAsync(archivo.Contenido, archivo.Nombre, archivo.Tamano, "eventos", ImagenService.EventoGrande, ImagenService.EventoThumb);
            if (!img.Exito) return Resultado<int>.Falla($"{Sanitizador.NombreArchivo(archivo.Nombre)}: {img.Mensaje}");
            ev.Imagenes.Add(new EventoImagen { Ruta = img.Valor!.Ruta, ThumbRuta = img.Valor.ThumbRuta, Orden = orden++, EsPrincipal = ev.Imagenes.Count == 0 });
        }

        await db.SaveChangesAsync();
        await PromoverListaEsperaAsync(ev.Id);
        return Resultado<int>.Ok(ev.Id, "Evento guardado correctamente.");
    }

    public async Task<Resultado> EliminarImagenAsync(int imagenId)
    {
        var img = await db.EventoImagenes.Include(i => i.Evento).ThenInclude(e => e!.Imagenes).FirstOrDefaultAsync(i => i.Id == imagenId);
        if (img is null) return Resultado.Falla("Imagen no encontrada.");
        var ev = img.Evento!;
        if (ev.Estado is EstadoEvento.Publicado or EstadoEvento.EnCurso && ev.Imagenes.Count <= MinimoImagenesParaPublicar)
            return Resultado.Falla($"Un evento publicado debe conservar al menos {MinimoImagenesParaPublicar} imágenes.");
        db.EventoImagenes.Remove(img);
        if (img.EsPrincipal && ev.Imagenes.FirstOrDefault(i => i.Id != img.Id) is { } otra) otra.EsPrincipal = true;
        await db.SaveChangesAsync();
        imagenes.Eliminar(img.Ruta, img.ThumbRuta);
        return Resultado.Ok("Imagen eliminada.");
    }

    public async Task<Resultado> MarcarPrincipalAsync(int imagenId)
    {
        var img = await db.EventoImagenes.FirstOrDefaultAsync(i => i.Id == imagenId);
        if (img is null) return Resultado.Falla("Imagen no encontrada.");
        await db.EventoImagenes.Where(i => i.EventoId == img.EventoId).ForEachAsync(i => i.EsPrincipal = i.Id == imagenId);
        await db.SaveChangesAsync();
        return Resultado.Ok("Imagen principal actualizada.");
    }

    public async Task<Resultado> CambiarEstadoAsync(int id, EstadoEvento nuevo, string? motivo)
    {
        var ev = await db.Eventos.Include(e => e.Imagenes).Include(e => e.Inscripciones).FirstOrDefaultAsync(e => e.Id == id);
        if (ev is null) return Resultado.Falla("Evento no encontrado.");
        if (!Transiciones[ev.Estado].Contains(nuevo))
            return Resultado.Falla($"Transición no permitida: {ev.Estado} → {nuevo}.");

        switch (nuevo)
        {
            case EstadoEvento.Publicado when ev.Imagenes.Count < MinimoImagenesParaPublicar:
                return Resultado.Falla($"Para publicar, el evento debe tener al menos {MinimoImagenesParaPublicar} imágenes en su galería.");
            case EstadoEvento.Borrador when ev.Inscripciones.Any(i => i.Estado != EstadoInscripcion.Cancelada):
                return Resultado.Falla("No puede regresar a borrador un evento que ya tiene inscritos.");
            case EstadoEvento.Cancelado when string.IsNullOrWhiteSpace(motivo):
                return Resultado.Falla("Indique el motivo de la cancelación.");
            case EstadoEvento.Cancelado:
                ev.MotivoCancelacion = Sanitizador.Texto(motivo, 500);
                foreach (var i in ev.Inscripciones.Where(i => i.Estado is EstadoInscripcion.Confirmada or EstadoInscripcion.ListaEspera))
                {
                    i.Estado = EstadoInscripcion.Cancelada;
                    i.FechaCancelacion = DateTime.Now;
                }
                break;
            case EstadoEvento.Finalizado:
                // Quien no hizo check-in queda como Ausente; la lista de espera se cierra.
                foreach (var i in ev.Inscripciones)
                {
                    if (i.Estado == EstadoInscripcion.Confirmada) i.Estado = EstadoInscripcion.Ausente;
                    if (i.Estado == EstadoInscripcion.ListaEspera) { i.Estado = EstadoInscripcion.Cancelada; i.FechaCancelacion = DateTime.Now; }
                }
                break;
        }

        ev.Estado = nuevo;
        await db.SaveChangesAsync();
        return Resultado.Ok($"El evento ahora está en estado: {nuevo}.");
    }

    public async Task<int> CuposDisponiblesAsync(int eventoId)
    {
        var ev = await db.Eventos.AsNoTracking().Where(e => e.Id == eventoId)
            .Select(e => new { e.Cupo, Ocupados = e.Inscripciones.Count(i => i.Estado == EstadoInscripcion.Confirmada || i.Estado == EstadoInscripcion.Asistio) })
            .FirstOrDefaultAsync();
        return ev is null ? 0 : Math.Max(0, ev.Cupo - ev.Ocupados);
    }

    /// <summary>Si se liberan cupos (aumento de cupo), se promueve a los primeros de la lista de espera (FIFO).</summary>
    internal async Task PromoverListaEsperaAsync(int eventoId)
    {
        var libres = await CuposDisponiblesAsync(eventoId);
        if (libres <= 0) return;
        var enEspera = await db.Inscripciones.Where(i => i.EventoId == eventoId && i.Estado == EstadoInscripcion.ListaEspera)
            .OrderBy(i => i.FechaCreacion).Take(libres).ToListAsync();
        if (enEspera.Count == 0) return;
        enEspera.ForEach(i => i.Estado = EstadoInscripcion.Confirmada);
        await db.SaveChangesAsync();
    }

    private async Task<string> GenerarCodigoAsync()
    {
        var anio = DateTime.Now.Year;
        var prefijo = $"EVT-{anio}-";
        var ultimo = await db.Eventos.Where(e => e.Codigo.StartsWith(prefijo)).OrderByDescending(e => e.Codigo).Select(e => e.Codigo).FirstOrDefaultAsync();
        var n = ultimo is null ? 1 : int.Parse(ultimo[prefijo.Length..]) + 1;
        return $"{prefijo}{n:0000}";
    }
}
