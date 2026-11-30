using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SIGEA.Data;
using SIGEA.Data.Repositorios;
using SIGEA.Domain.Common;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Servicios;

public record SerieGrafico(IReadOnlyList<string> Etiquetas, IReadOnlyList<double> Valores, IReadOnlyList<string>? Colores = null);

public record ResumenDashboard(
    int TotalEventos, int EventosActivos, int TotalParticipantes, int InscripcionesActivas,
    double TasaAsistencia, int CertificadosEmitidos, double SatisfaccionPromedio, int EncuestasRespondidas,
    IReadOnlyList<Evento> ProximosEventos,
    SerieGrafico InscripcionesPorCategoria, SerieGrafico InscripcionesPorMes, SerieGrafico ParticipantesPorTipo,
    SerieGrafico Satisfaccion, SerieGrafico TopEventos, SerieGrafico ParticipantesPorSexo,
    SerieGrafico ParticipantesPorEdad);

/// <summary>Fila del reporte de participación por evento (pantalla paginada + Excel).</summary>
public record FilaParticipacion(int EventoId, string Codigo, string Titulo, string Categoria, DateTime Fecha, EstadoEvento Estado,
    int Cupo, int Inscritos, int ListaEspera, int Asistentes, int Ausentes, int Certificados, double? Satisfaccion)
{
    public double PorcentajeAsistencia => Asistentes + Ausentes == 0 ? 0 : Math.Round(Asistentes * 100.0 / (Asistentes + Ausentes), 1);
    public double PorcentajeOcupacion => Cupo == 0 ? 0 : Math.Round(Inscritos * 100.0 / Cupo, 1);
}

public interface IDashboardService
{
    Task<ResumenDashboard> ResumenAsync();
    Task<Paginado<FilaParticipacion>> ParticipacionAsync(DateTime? desde, DateTime? hasta, int? categoriaId, EstadoEvento? estado, int pagina, int tamano = 10);
}

public class DashboardService(SigeaDbContext db) : IDashboardService
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-PA");

    public async Task<ResumenDashboard> ResumenAsync()
    {
        var activos = new[] { EstadoInscripcion.Confirmada, EstadoInscripcion.Asistio, EstadoInscripcion.Ausente };
        var ins = db.Inscripciones.AsNoTracking();

        var totalEventos = await db.Eventos.CountAsync();
        var eventosActivos = await db.Eventos.CountAsync(e => e.Estado == EstadoEvento.Publicado || e.Estado == EstadoEvento.EnCurso);
        var totalParticipantes = await db.Participantes.CountAsync();
        var inscripcionesActivas = await ins.CountAsync(i => i.Estado == EstadoInscripcion.Confirmada);
        var asistio = await ins.CountAsync(i => i.Estado == EstadoInscripcion.Asistio);
        var ausente = await ins.CountAsync(i => i.Estado == EstadoInscripcion.Ausente);
        var certificados = await db.Certificados.CountAsync(c => !c.Revocado);
        var encuestas = await db.Encuestas.AsNoTracking().ToListAsync();

        var proximos = await db.Eventos.AsNoTracking().Include(e => e.Categoria).Include(e => e.Inscripciones)
            .Where(e => (e.Estado == EstadoEvento.Publicado || e.Estado == EstadoEvento.EnCurso) && e.FechaFin >= DateTime.Now)
            .OrderBy(e => e.FechaInicio).Take(5).AsSplitQuery().ToListAsync();

        var porCategoria = await db.Categorias.AsNoTracking()
            .Select(c => new { c.Nombre, c.Color, N = c.Eventos.SelectMany(e => e.Inscripciones).Count(i => activos.Contains(i.Estado)) })
            .OrderByDescending(x => x.N).ToListAsync();

        var desde = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-11);
        var porMesRaw = await ins.Where(i => i.FechaCreacion >= desde)
            .GroupBy(i => new { i.FechaCreacion.Year, i.FechaCreacion.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, N = g.Count() }).ToListAsync();
        var meses = Enumerable.Range(0, 12).Select(desde.AddMonths).ToList();

        var porTipo = await db.Participantes.AsNoTracking().GroupBy(p => p.Tipo).Select(g => new { g.Key, N = g.Count() }).ToListAsync();
        var porSexo = await db.Participantes.AsNoTracking().GroupBy(p => p.Sexo).Select(g => new { g.Key, N = g.Count() }).ToListAsync();
        var nacimientos = await db.Participantes.AsNoTracking().Select(p => p.FechaNacimiento).ToListAsync();
        var hoy = DateTime.Today;
        var porEdad = RangosEdad.Select(r => (double)nacimientos.Count(n => RangoEdad(n, hoy) == r)).ToList();

        var top = await db.Eventos.AsNoTracking()
            .Select(e => new { e.Titulo, N = e.Inscripciones.Count(i => activos.Contains(i.Estado)) })
            .OrderByDescending(x => x.N).Take(5).ToListAsync();

        var niveles = Enum.GetValues<NivelSatisfaccion>().OrderByDescending(n => (int)n).ToList();

        return new ResumenDashboard(
            totalEventos, eventosActivos, totalParticipantes, inscripcionesActivas,
            asistio + ausente == 0 ? 0 : Math.Round(asistio * 100.0 / (asistio + ausente), 1),
            certificados,
            encuestas.Count == 0 ? 0 : Math.Round(encuestas.Average(e => e.Promedio), 2),
            encuestas.Count,
            proximos,
            new SerieGrafico(porCategoria.Select(x => x.Nombre).ToList(), porCategoria.Select(x => (double)x.N).ToList(), porCategoria.Select(x => x.Color).ToList()),
            new SerieGrafico(meses.Select(m => Es.TextInfo.ToTitleCase(m.ToString("MMM yy", Es))).ToList(),
                meses.Select(m => (double)(porMesRaw.FirstOrDefault(r => r.Year == m.Year && r.Month == m.Month)?.N ?? 0)).ToList()),
            new SerieGrafico(porTipo.Select(x => x.Key.Nombre()).ToList(), porTipo.Select(x => (double)x.N).ToList()),
            new SerieGrafico(niveles.Select(n => n.Nombre()).ToList(), niveles.Select(n => (double)encuestas.Count(e => e.Satisfaccion == n)).ToList(),
                ["#198754", "#20C997", "#FFC107", "#FD7E14", "#DC3545"]),
            new SerieGrafico(top.Select(x => x.Titulo.Length > 32 ? x.Titulo[..32] + "…" : x.Titulo).ToList(), top.Select(x => (double)x.N).ToList()),
            new SerieGrafico(porSexo.Select(x => x.Key.Nombre()).ToList(), porSexo.Select(x => (double)x.N).ToList()),
            new SerieGrafico(RangosEdad, porEdad));
    }

    /// <summary>Rangos de edad del gráfico «Participantes por edad» (en orden de presentación).</summary>
    public static readonly IReadOnlyList<string> RangosEdad = ["Menos de 18", "18 a 24", "25 a 34", "35 a 44", "45 a 59", "60 o más", "Sin dato"];

    /// <summary>Rango de edad cumplida a la fecha <paramref name="hoy"/>; «Sin dato» si no hay fecha de nacimiento válida.</summary>
    public static string RangoEdad(DateTime? nacimiento, DateTime hoy)
    {
        if (nacimiento is null || nacimiento.Value.Date > hoy.Date) return "Sin dato";
        var edad = hoy.Year - nacimiento.Value.Year;
        if (nacimiento.Value.Date > hoy.Date.AddYears(-edad)) edad--;
        return edad switch
        {
            < 18 => "Menos de 18",
            < 25 => "18 a 24",
            < 35 => "25 a 34",
            < 45 => "35 a 44",
            < 60 => "45 a 59",
            _ => "60 o más"
        };
    }

    public async Task<Paginado<FilaParticipacion>> ParticipacionAsync(DateTime? desde, DateTime? hasta, int? categoriaId, EstadoEvento? estado, int pagina, int tamano = 10)
    {
        var q = db.Eventos.AsNoTracking().AsQueryable();
        if (desde.HasValue) q = q.Where(e => e.FechaInicio >= desde.Value.Date);
        if (hasta.HasValue) q = q.Where(e => e.FechaInicio < hasta.Value.Date.AddDays(1));
        if (categoriaId > 0) q = q.Where(e => e.CategoriaId == categoriaId);
        if (estado.HasValue) q = q.Where(e => e.Estado == estado);

        var proyectado = q.OrderByDescending(e => e.FechaInicio).Select(e => new FilaParticipacion(
            e.Id, e.Codigo, e.Titulo, e.Categoria!.Nombre, e.FechaInicio, e.Estado, e.Cupo,
            e.Inscripciones.Count(i => i.Estado == EstadoInscripcion.Confirmada || i.Estado == EstadoInscripcion.Asistio || i.Estado == EstadoInscripcion.Ausente),
            e.Inscripciones.Count(i => i.Estado == EstadoInscripcion.ListaEspera),
            e.Inscripciones.Count(i => i.Estado == EstadoInscripcion.Asistio),
            e.Inscripciones.Count(i => i.Estado == EstadoInscripcion.Ausente),
            e.Inscripciones.Count(i => i.Certificado != null && !i.Certificado.Revocado),
            e.Inscripciones.Where(i => i.Encuesta != null)
                .Average(i => (double?)((i.Encuesta!.CalificacionContenido + i.Encuesta.CalificacionPonentes + i.Encuesta.CalificacionOrganizacion) / 3.0))));

        if (tamano >= 10000)
        {
            var todos = await proyectado.ToListAsync();
            return new Paginado<FilaParticipacion> { Items = todos, Pagina = 1, TamanoPagina = Math.Max(1, todos.Count), TotalRegistros = todos.Count };
        }
        return await proyectado.PaginarAsync(pagina, tamano);
    }

}
