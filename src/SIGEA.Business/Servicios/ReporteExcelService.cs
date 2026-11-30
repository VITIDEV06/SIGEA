using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SIGEA.Business.Validacion;
using SIGEA.Data;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Servicios;

public interface IReporteExcelService
{
    Task<byte[]> ParticipacionAsync(DateTime? desde, DateTime? hasta, int? categoriaId, EstadoEvento? estado);
    Task<byte[]> InscritosAsync(int eventoId);
    Task<byte[]> ParticipantesAsync(string? buscar, TipoParticipante? tipo, Sexo? sexo);
    Task<byte[]> EstadisticasAsync();
    Task<byte[]> EncuestasAsync(int? eventoId);
    Task<byte[]> AuditoriaAsync(DateTime? desde, DateTime? hasta);
}

/// <summary>
/// Reportes en Excel REAL (.xlsx) con ClosedXML: una columna por campo, encabezados con
/// estilo, filtros automáticos, paneles inmovilizados, formatos numéricos y totales.
/// </summary>
public class ReporteExcelService(SigeaDbContext db, IDashboardService dashboard, IAuditoriaService auditoria) : IReporteExcelService
{
    private static readonly XLColor Primario = XLColor.FromHtml("#156082");

    public async Task<byte[]> ParticipacionAsync(DateTime? desde, DateTime? hasta, int? categoriaId, EstadoEvento? estado)
    {
        var filas = (await dashboard.ParticipacionAsync(desde, hasta, categoriaId, estado, 1, 10000)).Items;
        using var wb = new XLWorkbook();
        var ws = Hoja(wb, "Participación por evento", "Reporte de participación por evento",
            ["Código", "Evento", "Categoría", "Fecha", "Estado", "Cupo", "Inscritos", "Lista espera", "Asistentes", "Ausentes", "% Asistencia", "% Ocupación", "Certificados", "Satisfacción (1-5)"]);
        var r = 4;
        foreach (var f in filas)
        {
            ws.Cell(r, 1).Value = f.Codigo; ws.Cell(r, 2).Value = f.Titulo; ws.Cell(r, 3).Value = f.Categoria;
            ws.Cell(r, 4).Value = f.Fecha; ws.Cell(r, 5).Value = f.Estado.ToString(); ws.Cell(r, 6).Value = f.Cupo;
            ws.Cell(r, 7).Value = f.Inscritos; ws.Cell(r, 8).Value = f.ListaEspera; ws.Cell(r, 9).Value = f.Asistentes;
            ws.Cell(r, 10).Value = f.Ausentes; ws.Cell(r, 11).Value = f.PorcentajeAsistencia / 100; ws.Cell(r, 12).Value = f.PorcentajeOcupacion / 100;
            ws.Cell(r, 13).Value = f.Certificados;
            if (f.Satisfaccion.HasValue) ws.Cell(r, 14).Value = Math.Round(f.Satisfaccion.Value, 2);
            r++;
        }
        ws.Column(4).Style.DateFormat.Format = "dd/mm/yyyy hh:mm";
        ws.Columns(11, 12).Style.NumberFormat.Format = "0.0%";
        Totales(ws, r, 6, 10, 13);
        return await Finalizar(wb, ws, r, "Participación");
    }

    public async Task<byte[]> InscritosAsync(int eventoId)
    {
        var ev = await db.Eventos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventoId) ?? throw new KeyNotFoundException("Evento no encontrado");
        var datos = await db.Inscripciones.AsNoTracking().Include(i => i.Participante).ThenInclude(p => p!.Usuario).Include(i => i.Certificado)
            .Where(i => i.EventoId == eventoId).OrderBy(i => i.Participante!.Apellido).ToListAsync();

        using var wb = new XLWorkbook();
        var ws = Hoja(wb, "Inscritos", $"Inscritos · {ev.Codigo} · {ev.Titulo}",
            ["#", "Cédula", "Nombre", "Apellido", "Correo", "Tipo", "Institución", "Fecha inscripción", "Estado", "Check-in", "Certificado"]);
        var r = 4;
        foreach (var i in datos)
        {
            var p = i.Participante!;
            ws.Cell(r, 1).Value = r - 3; ws.Cell(r, 2).Value = p.Cedula; ws.Cell(r, 3).Value = p.Nombre; ws.Cell(r, 4).Value = p.Apellido;
            ws.Cell(r, 5).Value = p.Usuario?.Correo; ws.Cell(r, 6).Value = p.Tipo.ToString(); ws.Cell(r, 7).Value = p.Institucion;
            ws.Cell(r, 8).Value = i.FechaCreacion; ws.Cell(r, 9).Value = i.Estado.ToString();
            if (i.FechaCheckIn.HasValue) ws.Cell(r, 10).Value = i.FechaCheckIn.Value;
            ws.Cell(r, 11).Value = i.Certificado?.Folio;
            r++;
        }
        ws.Columns(8, 10).Style.DateFormat.Format = "dd/mm/yyyy hh:mm";
        return await Finalizar(wb, ws, r, $"Inscritos {ev.Codigo}");
    }

    public async Task<byte[]> ParticipantesAsync(string? buscar, TipoParticipante? tipo, Sexo? sexo)
    {
        var q = db.Participantes.AsNoTracking().Include(p => p.Usuario).AsQueryable();
        buscar = Sanitizador.Busqueda(buscar);
        if (buscar is not null) q = q.Where(p => p.Nombre.Contains(buscar) || p.Apellido.Contains(buscar) || p.Cedula.Contains(buscar) || p.Institucion!.Contains(buscar));
        if (tipo.HasValue) q = q.Where(p => p.Tipo == tipo);
        if (sexo.HasValue) q = q.Where(p => p.Sexo == sexo);
        var datos = await q.OrderBy(p => p.Apellido)
            .Select(p => new { p, Ins = p.Inscripciones.Count, Asis = p.Inscripciones.Count(i => i.Estado == EstadoInscripcion.Asistio), Cert = p.Inscripciones.Count(i => i.Certificado != null) })
            .ToListAsync();

        using var wb = new XLWorkbook();
        var ws = Hoja(wb, "Participantes", "Directorio de participantes",
            ["Cédula", "Nombre", "Apellido", "Sexo", "Edad", "Tipo", "Institución", "Correo", "Teléfono", "Inscripciones", "Asistencias", "Certificados"]);
        var r = 4;
        foreach (var d in datos)
        {
            var p = d.p;
            ws.Cell(r, 1).Value = p.Cedula; ws.Cell(r, 2).Value = p.Nombre; ws.Cell(r, 3).Value = p.Apellido; ws.Cell(r, 4).Value = p.Sexo.ToString();
            if (p.FechaNacimiento.HasValue) ws.Cell(r, 5).Value = Edad(p.FechaNacimiento.Value);
            ws.Cell(r, 6).Value = p.Tipo.ToString(); ws.Cell(r, 7).Value = p.Institucion; ws.Cell(r, 8).Value = p.Usuario?.Correo; ws.Cell(r, 9).Value = p.Telefono;
            ws.Cell(r, 10).Value = d.Ins; ws.Cell(r, 11).Value = d.Asis; ws.Cell(r, 12).Value = d.Cert;
            r++;
        }
        Totales(ws, r, 10, 12);
        return await Finalizar(wb, ws, r, "Participantes");
    }

    public async Task<byte[]> EstadisticasAsync()
    {
        var res = await dashboard.ResumenAsync();
        using var wb = new XLWorkbook();

        var ws = Hoja(wb, "Resumen", "Indicadores generales de SIGEA", ["Indicador", "Valor"]);
        (string, object)[] kpis =
        [
            ("Eventos registrados", res.TotalEventos), ("Eventos activos (publicados / en curso)", res.EventosActivos),
            ("Participantes registrados", res.TotalParticipantes), ("Inscripciones confirmadas vigentes", res.InscripcionesActivas),
            ("Tasa de asistencia", res.TasaAsistencia / 100), ("Certificados emitidos vigentes", res.CertificadosEmitidos),
            ("Satisfacción promedio (1-5)", res.SatisfaccionPromedio), ("Encuestas respondidas", res.EncuestasRespondidas)
        ];
        var r = 4;
        foreach (var (k, v) in kpis) { ws.Cell(r, 1).Value = k; ws.Cell(r, 2).Value = XLCellValue.FromObject(v); r++; }
        ws.Cell(8, 2).Style.NumberFormat.Format = "0.0%";
        await Finalizar(wb, ws, r, null);

        void Serie(string nombre, string titulo, SerieGrafico s, string columna)
        {
            var h = Hoja(wb, nombre, titulo, [columna, "Cantidad", "% del total"]);
            var total = s.Valores.Sum();
            for (var i = 0; i < s.Etiquetas.Count; i++)
            {
                h.Cell(4 + i, 1).Value = s.Etiquetas[i];
                h.Cell(4 + i, 2).Value = s.Valores[i];
                h.Cell(4 + i, 3).Value = total == 0 ? 0 : s.Valores[i] / total;
            }
            h.Column(3).Style.NumberFormat.Format = "0.0%";
            var fin = 4 + s.Etiquetas.Count;
            Totales(h, fin, 2, 2);
            h.Columns().AdjustToContents();
            if (fin > 4) h.Range(3, 1, fin - 1, 3).SetAutoFilter();
        }

        Serie("Por categoría", "Inscripciones por categoría de evento", res.InscripcionesPorCategoria, "Categoría");
        Serie("Por mes", "Inscripciones por mes (últimos 12 meses)", res.InscripcionesPorMes, "Mes");
        Serie("Por tipo", "Participantes por tipo", res.ParticipantesPorTipo, "Tipo de participante");
        Serie("Por sexo", "Participantes por sexo", res.ParticipantesPorSexo, "Sexo");
        Serie("Por edad", "Participantes por rango de edad", res.ParticipantesPorEdad, "Rango de edad");
        Serie("Satisfacción", "Distribución de satisfacción (encuestas)", res.Satisfaccion, "Nivel");
        Serie("Top eventos", "Eventos con más inscripciones", res.TopEventos, "Evento");

        await auditoria.RegistrarAsync(AccionAuditoria.EXPORTAR, "Reportes", null, new { reporte = "Estadísticas" });
        return Guardar(wb);
    }

    public async Task<byte[]> EncuestasAsync(int? eventoId)
    {
        var q = db.Encuestas.AsNoTracking().Include(e => e.Inscripcion).ThenInclude(i => i!.Evento).AsQueryable();
        if (eventoId > 0) q = q.Where(e => e.Inscripcion!.EventoId == eventoId);
        var datos = await q.OrderByDescending(e => e.Fecha).ToListAsync();

        using var wb = new XLWorkbook();
        var ws = Hoja(wb, "Encuestas", "Encuestas de satisfacción (anónimas)",
            ["Evento", "Fecha", "Contenido", "Ponentes", "Organización", "Promedio", "Satisfacción", "¿Recomendaría?", "Comentario", "Tema sugerido"]);
        var r = 4;
        foreach (var e in datos)
        {
            ws.Cell(r, 1).Value = e.Inscripcion!.Evento!.Titulo; ws.Cell(r, 2).Value = e.Fecha;
            ws.Cell(r, 3).Value = e.CalificacionContenido; ws.Cell(r, 4).Value = e.CalificacionPonentes; ws.Cell(r, 5).Value = e.CalificacionOrganizacion;
            ws.Cell(r, 6).Value = e.Promedio; ws.Cell(r, 7).Value = e.Satisfaccion.ToString(); ws.Cell(r, 8).Value = e.Recomendaria ? "Sí" : "No";
            ws.Cell(r, 9).Value = e.Comentario; ws.Cell(r, 10).Value = e.TemaSugerido;
            r++;
        }
        ws.Column(2).Style.DateFormat.Format = "dd/mm/yyyy";
        if (r > 4)
        {
            ws.Cell(r, 2).Value = "PROMEDIO"; ws.Cell(r, 2).Style.Font.Bold = true;
            foreach (var c in new[] { 3, 4, 5, 6 })
            {
                ws.Cell(r, c).FormulaA1 = $"AVERAGE({ws.Cell(4, c).Address}:{ws.Cell(r - 1, c).Address})";
                ws.Cell(r, c).Style.Font.Bold = true; ws.Cell(r, c).Style.NumberFormat.Format = "0.00";
            }
        }
        return await Finalizar(wb, ws, r, "Encuestas");
    }

    public async Task<byte[]> AuditoriaAsync(DateTime? desde, DateTime? hasta)
    {
        var q = db.AuditLogs.AsNoTracking().AsQueryable();
        if (desde.HasValue) q = q.Where(a => a.Fecha >= desde.Value.Date);
        if (hasta.HasValue) q = q.Where(a => a.Fecha < hasta.Value.Date.AddDays(1));
        var datos = await q.OrderByDescending(a => a.Id).Take(20000).ToListAsync();

        using var wb = new XLWorkbook();
        var ws = Hoja(wb, "Bitácora", "Bitácora de auditoría (Audit Trail)", ["Id", "Fecha", "Usuario", "IP", "Acción", "Tabla", "Registro", "Valores anteriores", "Valores nuevos", "Hash"]);
        var r = 4;
        foreach (var a in datos)
        {
            ws.Cell(r, 1).Value = a.Id; ws.Cell(r, 2).Value = a.Fecha; ws.Cell(r, 3).Value = a.UsuarioNombre; ws.Cell(r, 4).Value = a.Ip;
            ws.Cell(r, 5).Value = a.Accion; ws.Cell(r, 6).Value = a.Tabla; ws.Cell(r, 7).Value = a.RegistroId;
            ws.Cell(r, 8).Value = Corto(a.ValoresAnteriores); ws.Cell(r, 9).Value = Corto(a.ValoresNuevos); ws.Cell(r, 10).Value = a.Hash;
            r++;
        }
        ws.Column(2).Style.DateFormat.Format = "dd/mm/yyyy hh:mm:ss";
        return await Finalizar(wb, ws, r, "Auditoría", ajustar: false);
    }

    // ------------------------------------------------------------ utilidades (DRY)

    private static IXLWorksheet Hoja(XLWorkbook wb, string nombre, string titulo, string[] encabezados)
    {
        var ws = wb.Worksheets.Add(nombre.Length > 31 ? nombre[..31] : nombre);
        ws.Cell(1, 1).Value = titulo;
        ws.Range(1, 1, 1, encabezados.Length).Merge().Style
            .Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Primario);
        ws.Cell(2, 1).Value = $"SIGEA · Generado el {DateTime.Now:dd/MM/yyyy HH:mm}";
        ws.Cell(2, 1).Style.Font.SetItalic().Font.SetFontColor(XLColor.Gray);
        for (var i = 0; i < encabezados.Length; i++) ws.Cell(3, i + 1).Value = encabezados[i];
        ws.Range(3, 1, 3, encabezados.Length).Style
            .Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(Primario)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center).Alignment.SetWrapText();
        ws.SheetView.FreezeRows(3);
        return ws;
    }

    private static void Totales(IXLWorksheet ws, int fila, int desdeCol, int hastaCol, params int[] extra)
    {
        if (fila <= 4) return;
        ws.Cell(fila, 1).Value = "TOTAL";
        ws.Cell(fila, 1).Style.Font.Bold = true;
        foreach (var c in Enumerable.Range(desdeCol, hastaCol - desdeCol + 1).Concat(extra))
        {
            ws.Cell(fila, c).FormulaA1 = $"SUM({ws.Cell(4, c).Address}:{ws.Cell(fila - 1, c).Address})";
            ws.Cell(fila, c).Style.Font.Bold = true;
        }
        ws.Row(fila).Style.Border.TopBorder = XLBorderStyleValues.Double;
    }

    private async Task<byte[]> Finalizar(XLWorkbook wb, IXLWorksheet ws, int filaFin, string? nombreReporte, bool ajustar = true)
    {
        var ultimaCol = ws.LastColumnUsed()?.ColumnNumber() ?? 1;
        if (filaFin > 4) ws.Range(3, 1, filaFin - 1, ultimaCol).SetAutoFilter();
        if (ajustar) ws.Columns().AdjustToContents(3, Math.Max(3, filaFin), 8, 60);
        else ws.Columns().Width = 18;
        if (nombreReporte is null) return [];
        await auditoria.RegistrarAsync(AccionAuditoria.EXPORTAR, "Reportes", null, new { reporte = nombreReporte, filas = filaFin - 4 });
        return Guardar(wb);
    }

    private static byte[] Guardar(XLWorkbook wb)
    {
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static int Edad(DateTime nacimiento)
    {
        var hoy = DateTime.Today;
        var edad = hoy.Year - nacimiento.Year;
        return nacimiento.Date > hoy.AddYears(-edad) ? edad - 1 : edad;
    }

    private static string? Corto(string? s) => s is { Length: > 2000 } ? s[..2000] + "…" : s;
}
