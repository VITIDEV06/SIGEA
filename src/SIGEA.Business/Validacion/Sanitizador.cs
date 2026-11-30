using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace SIGEA.Business.Validacion;

/// <summary>
/// CLASE DE SANITIZACIÓN. Limpia toda entrada de texto antes de guardarla:
/// elimina etiquetas HTML/scripts, caracteres de control y espacios duplicados.
/// Complementa la codificación de salida de Razor (defensa en profundidad contra XSS - OWASP A03).
/// </summary>
public static partial class Sanitizador
{
    [GeneratedRegex(@"<\s*(script|style|iframe|object|embed)[^>]*>.*?<\s*/\s*\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex BloquesPeligrosos();

    [GeneratedRegex(@"<[^>]*>")]
    private static partial Regex Etiquetas();

    [GeneratedRegex(@"[ \t]{2,}")]
    private static partial Regex EspaciosMultiples();

    [GeneratedRegex(@"(javascript|vbscript|data)\s*:", RegexOptions.IgnoreCase)]
    private static partial Regex ProtocolosPeligrosos();

    /// <summary>Texto de una línea: sin HTML, sin caracteres de control, recortado.</summary>
    public static string Texto(string? valor, int maxLongitud = 500)
    {
        if (string.IsNullOrWhiteSpace(valor)) return string.Empty;
        var s = WebUtility.HtmlDecode(valor);
        s = BloquesPeligrosos().Replace(s, string.Empty);
        s = Etiquetas().Replace(s, string.Empty);
        s = ProtocolosPeligrosos().Replace(s, string.Empty);
        s = new string(s.Where(c => !char.IsControl(c)).ToArray());
        s = EspaciosMultiples().Replace(s, " ").Trim();
        return s.Length > maxLongitud ? s[..maxLongitud] : s;
    }

    public static string? TextoOpcional(string? valor, int maxLongitud = 500)
    {
        var s = Texto(valor, maxLongitud);
        return s.Length == 0 ? null : s;
    }

    /// <summary>Texto multilínea (descripciones, comentarios): conserva saltos de línea.</summary>
    public static string Multilinea(string? valor, int maxLongitud = 4000)
    {
        if (string.IsNullOrWhiteSpace(valor)) return string.Empty;
        var lineas = valor.Replace("\r\n", "\n").Split('\n').Select(l => Texto(l, maxLongitud));
        var s = string.Join("\n", lineas).Trim();
        return s.Length > maxLongitud ? s[..maxLongitud] : s;
    }

    /// <summary>Nombres propios: sin HTML y con formato Título ("ana MARÍA" → "Ana María").</summary>
    public static string Nombre(string? valor, int maxLongitud = 60)
    {
        var s = Texto(valor, maxLongitud);
        return CultureInfo.GetCultureInfo("es-PA").TextInfo.ToTitleCase(s.ToLowerInvariant());
    }

    /// <summary>Correo en minúsculas y sin espacios.</summary>
    public static string Correo(string? valor) => Texto(valor, 150).Replace(" ", string.Empty).ToLowerInvariant();

    /// <summary>Cédula / documento: solo letras, dígitos y guiones, en mayúsculas.</summary>
    public static string Cedula(string? valor) =>
        new string(Texto(valor, 20).Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray()).ToUpperInvariant();

    /// <summary>Teléfono: solo dígitos, +, guiones y espacios.</summary>
    public static string? Telefono(string? valor)
    {
        var s = new string(Texto(valor, 20).Where(c => char.IsDigit(c) || c is '+' or '-' or ' ').ToArray()).Trim();
        return s.Length == 0 ? null : s;
    }

    /// <summary>Nombre de archivo seguro (evita path traversal: "../../web.config").</summary>
    public static string NombreArchivo(string? valor)
    {
        var nombre = Path.GetFileName(valor ?? string.Empty);
        var sb = new StringBuilder();
        foreach (var c in nombre.Normalize(NormalizationForm.FormD))
            if (char.IsLetterOrDigit(c) || c is '.' or '-' or '_') sb.Append(c);
        return sb.Length == 0 ? "archivo" : sb.ToString();
    }

    /// <summary>Término de búsqueda: texto limpio y corto.</summary>
    public static string? Busqueda(string? valor) => TextoOpcional(valor, 80);
}
