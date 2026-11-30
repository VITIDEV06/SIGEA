using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Infraestructura;

public interface IPdfService
{
    byte[] Certificado(Certificado certificado, string urlVerificacion);
    byte[] Entrada(Inscripcion inscripcion);
}

/// <summary>Genera documentos PDF (certificado firmado y entrada con QR) con QuestPDF.</summary>
public class PdfService(IQrService qr, RutasSistema rutas) : IPdfService
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-PA");
    private const string Primario = "#156082";
    private const string Oscuro = "#15253A";
    private const string Dorado = "#B8892B";

    static PdfService() => QuestPDF.Settings.License = LicenseType.Community;

    public byte[] Certificado(Certificado c, string urlVerificacion)
    {
        var ins = c.Inscripcion!;
        var ev = ins.Evento!;
        var p = ins.Participante!;
        var qrPng = qr.GenerarPng(urlVerificacion, 8);
        var fechas = ev.FechaInicio.Date == ev.FechaFin.Date
            ? $"el {ev.FechaInicio.ToString("d 'de' MMMM 'de' yyyy", Es)}"
            : $"del {ev.FechaInicio.ToString("d 'de' MMMM", Es)} al {ev.FechaFin.ToString("d 'de' MMMM 'de' yyyy", Es)}";

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(22);
            page.DefaultTextStyle(t => t.FontFamily("Lato").FontSize(11).FontColor(Oscuro));

            page.Content().Border(3).BorderColor(Primario).Padding(6).Border(1).BorderColor(Dorado).Padding(28).Column(col =>
            {
                col.Item().Row(r =>
                {
                    r.RelativeItem().Column(cc =>
                    {
                        cc.Item().Text(rutas.NombreInstitucion.ToUpperInvariant()).Bold().FontSize(13).FontColor(Primario);
                        cc.Item().Text(rutas.NombreUnidad).FontSize(10);
                    });
                    r.ConstantItem(170).AlignRight().Text("SIGEA").FontSize(26).ExtraBold().FontColor(Primario).LetterSpacing(0.15f);
                });

                col.Item().PaddingTop(26).AlignCenter().Text("CERTIFICADO DE PARTICIPACIÓN").FontSize(30).Bold().FontColor(Oscuro).LetterSpacing(0.08f);
                col.Item().PaddingTop(4).AlignCenter().Width(160).LineHorizontal(2).LineColor(Dorado);
                col.Item().PaddingTop(18).AlignCenter().Text("Se otorga el presente certificado a").FontSize(13).Italic();
                col.Item().PaddingTop(8).AlignCenter().Text(p.NombreCompleto.ToUpperInvariant()).FontSize(30).Bold().FontColor(Primario);
                col.Item().AlignCenter().Text($"Cédula / Documento: {p.Cedula}").FontSize(10).FontColor(Colors.Grey.Darken1);

                col.Item().PaddingTop(14).PaddingHorizontal(60).AlignCenter().Text(t =>
                {
                    t.AlignCenter();
                    t.Span($"por su asistencia y participación en {Articulo(ev.Categoria?.Nombre)} ").FontSize(13);
                    t.Span($"«{ev.Titulo}»").FontSize(13).Bold();
                    t.Span($", que tuvo lugar {fechas}, con una duración de ").FontSize(13);
                    t.Span($"{ev.HorasAcademicas} horas académicas").FontSize(13).Bold();
                    t.Span($", modalidad {ev.Modalidad.ToString().ToLowerInvariant().Replace("hibrido", "híbrida")}.").FontSize(13);
                });

                col.Item().PaddingTop(30).Row(r =>
                {
                    r.RelativeItem().Column(f =>
                    {
                        f.Item().PaddingHorizontal(30).LineHorizontal(1).LineColor(Oscuro);
                        f.Item().AlignCenter().Text(c.EmitidoPor?.NombreCompleto ?? "Coordinación de Eventos").Bold();
                        f.Item().AlignCenter().Text("Coordinación de Eventos Académicos").FontSize(9);
                    });
                    r.ConstantItem(130).AlignCenter().AlignMiddle().Image(qrPng);
                    r.RelativeItem().Column(f =>
                    {
                        f.Item().PaddingHorizontal(30).LineHorizontal(1).LineColor(Oscuro);
                        f.Item().AlignCenter().Text($"Panamá, {c.FechaEmision.ToString("d 'de' MMMM 'de' yyyy", Es)}").Bold();
                        f.Item().AlignCenter().Text("Fecha de emisión").FontSize(9);
                    });
                });

                col.Item().ExtendVertical().AlignBottom().Background(Colors.Grey.Lighten4).Padding(8).Column(f =>
                {
                    f.Item().Text(t =>
                    {
                        t.Span("Folio: ").Bold().FontSize(8);
                        t.Span(c.Folio).FontSize(8);
                        t.Span("    Firma digital: ").Bold().FontSize(8);
                        t.Span(c.AlgoritmoFirma).FontSize(8);
                        t.Span("    Huella SHA-256: ").Bold().FontSize(8);
                        t.Span(c.Huella).FontSize(7).LetterSpacing(0.02f);
                    });
                    f.Item().Text($"Documento firmado digitalmente. Escanee el código QR o visite {urlVerificacion} para comprobar su autenticidad e integridad.")
                        .FontSize(8).FontColor(Colors.Grey.Darken2);
                });
            });
        })).GeneratePdf();
    }

    public byte[] Entrada(Inscripcion ins)
    {
        var ev = ins.Evento!;
        var p = ins.Participante!;
        var qrPng = qr.GenerarPng(ins.CodigoQR, 10);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A5);
            page.Margin(24);
            page.DefaultTextStyle(t => t.FontFamily("Lato").FontSize(11).FontColor(Oscuro));
            page.Content().Column(col =>
            {
                col.Item().Background(Primario).Padding(14).Column(h =>
                {
                    h.Item().Text("SIGEA · ENTRADA DIGITAL").FontColor(Colors.White).Bold().FontSize(10).LetterSpacing(0.1f);
                    h.Item().PaddingTop(4).Text(ev.Titulo).FontColor(Colors.White).Bold().FontSize(16);
                    h.Item().Text(ev.Categoria?.Nombre ?? string.Empty).FontColor(Colors.White).FontSize(10);
                });
                col.Item().PaddingVertical(16).AlignCenter().Width(210).Image(qrPng);
                col.Item().AlignCenter().Text("Presente este código en la recepción del evento").FontSize(9).FontColor(Colors.Grey.Darken1);
                col.Item().PaddingTop(14).Table(t =>
                {
                    t.ColumnsDefinition(c => { c.ConstantColumn(95); c.RelativeColumn(); });
                    void Fila(string k, string v) { t.Cell().PaddingVertical(3).Text(k).Bold().FontSize(10); t.Cell().PaddingVertical(3).Text(v).FontSize(10); }
                    Fila("Participante", p.NombreCompleto);
                    Fila("Documento", p.Cedula);
                    Fila("Fecha", $"{ev.FechaInicio.ToString("dddd d 'de' MMMM yyyy, h:mm tt", Es)}");
                    Fila("Modalidad", ev.Modalidad == Modalidad.Virtual ? "Virtual" : $"{ev.Modalidad} · {ev.Lugar}");
                    Fila("Estado", ins.Estado == EstadoInscripcion.ListaEspera ? "LISTA DE ESPERA" : ins.Estado.ToString().ToUpperInvariant());
                    Fila("Código", ins.CodigoQR[..12].ToUpperInvariant());
                });
            });
            page.Footer().AlignCenter().Text($"Generado el {DateTime.Now.ToString("dd/MM/yyyy h:mm tt", Es)} · Entrada personal e intransferible").FontSize(8).FontColor(Colors.Grey.Darken1);
        })).GeneratePdf();
    }

    private static string Articulo(string? categoria) => categoria switch
    {
        null or "" => "el evento",
        _ when categoria.EndsWith('a') || categoria.EndsWith("ón") => $"la {categoria.ToLowerInvariant()}",
        _ => $"el {categoria.ToLowerInvariant()}"
    };
}
