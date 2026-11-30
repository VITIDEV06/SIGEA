using System.Globalization;
using SIGEA.Domain.Enums;

namespace SIGEA.Web.Infraestructura;

/// <summary>Ayudas de presentación reutilizadas por todas las vistas (colores de estados, fechas, íconos).</summary>
public static class UI
{
    public static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-PA");

    public static string Badge(EstadoEvento e) => e switch
    {
        EstadoEvento.Borrador => "text-bg-secondary",
        EstadoEvento.Publicado => "text-bg-primary",
        EstadoEvento.EnCurso => "text-bg-success",
        EstadoEvento.Finalizado => "text-bg-dark",
        EstadoEvento.Cancelado => "text-bg-danger",
        _ => "text-bg-light"
    };

    public static string Badge(EstadoInscripcion e) => e switch
    {
        EstadoInscripcion.Confirmada => "text-bg-primary",
        EstadoInscripcion.ListaEspera => "text-bg-warning",
        EstadoInscripcion.Cancelada => "text-bg-secondary",
        EstadoInscripcion.Asistio => "text-bg-success",
        EstadoInscripcion.Ausente => "text-bg-danger",
        _ => "text-bg-light"
    };

    public static string Icono(EstadoEvento e) => e switch
    {
        EstadoEvento.Borrador => "bi-pencil-square",
        EstadoEvento.Publicado => "bi-megaphone",
        EstadoEvento.EnCurso => "bi-broadcast",
        EstadoEvento.Finalizado => "bi-flag",
        EstadoEvento.Cancelado => "bi-x-octagon",
        _ => "bi-circle"
    };

    public static string Icono(Modalidad m) => m switch
    {
        Modalidad.Presencial => "bi-geo-alt",
        Modalidad.Virtual => "bi-laptop",
        _ => "bi-shuffle"
    };

    public static string Icono(Modulo m) => m switch
    {
        Modulo.Dashboard => "bi-speedometer2",
        Modulo.Usuarios => "bi-person-gear",
        Modulo.Roles => "bi-shield-lock",
        Modulo.Categorias => "bi-tags",
        Modulo.Ponentes => "bi-person-video3",
        Modulo.Eventos => "bi-calendar-event",
        Modulo.Inscripciones => "bi-card-checklist",
        Modulo.Asistencia => "bi-qr-code-scan",
        Modulo.Certificados => "bi-patch-check",
        Modulo.Reportes => "bi-bar-chart-line",
        Modulo.Auditoria => "bi-journal-text",
        Modulo.Participantes => "bi-people",
        _ => "bi-circle"
    };

    public static string Fecha(DateTime d) => d.ToString("dd/MM/yyyy", Es);
    public static string FechaHora(DateTime d) => d.ToString("dd/MM/yyyy h:mm tt", Es);
    public static string FechaLarga(DateTime d) => Es.TextInfo.ToTitleCase(d.ToString("dddd d 'de' MMMM, yyyy", Es));
    public static string Hora(DateTime d) => d.ToString("h:mm tt", Es);
    public static string Mes(DateTime d) => d.ToString("MMM", Es).TrimEnd('.').ToUpperInvariant();

    public static string Rango(DateTime inicio, DateTime fin) =>
        inicio.Date == fin.Date
            ? $"{FechaLarga(inicio)} · {Hora(inicio)} – {Hora(fin)}"
            : $"{inicio.ToString("d MMM", Es)} – {fin.ToString("d MMM yyyy", Es)}";

    public static string Iniciales(string nombre) =>
        string.Concat(nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));

    public static string Recortar(string? texto, int max) =>
        string.IsNullOrEmpty(texto) ? string.Empty : texto.Length <= max ? texto : texto[..max].TrimEnd() + "…";
}
