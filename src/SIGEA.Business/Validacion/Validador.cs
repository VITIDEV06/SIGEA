using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace SIGEA.Business.Validacion;

/// <summary>
/// CLASE DE VALIDACIÓN. Reglas de validación del lado del servidor (nunca se confía
/// solo en la validación del navegador). Usada por todos los servicios (DRY).
/// </summary>
public static partial class Validador
{
    // Cédula panameña: 8-123-456, PE-12-345, E-8-12345, N-12-345, 1AV-12-345, o pasaporte alfanumérico.
    [GeneratedRegex(@"^(([1-9]|1[0-3])(AV|PI)?|PE|E|N)-\d{1,4}-\d{1,6}$|^[A-Z0-9]{6,15}$")]
    private static partial Regex CedulaRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[a-z]{2,}$", RegexOptions.IgnoreCase)]
    private static partial Regex CorreoRegex();

    [GeneratedRegex(@"^\+?[\d\s-]{7,20}$")]
    private static partial Regex TelefonoRegex();

    [GeneratedRegex(@"^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorRegex();

    public static bool EsCedulaValida(string? cedula) => !string.IsNullOrWhiteSpace(cedula) && CedulaRegex().IsMatch(cedula);
    public static bool EsCorreoValido(string? correo) => !string.IsNullOrWhiteSpace(correo) && correo.Length <= 150 && CorreoRegex().IsMatch(correo);
    public static bool EsTelefonoValido(string? tel) => string.IsNullOrWhiteSpace(tel) || TelefonoRegex().IsMatch(tel);
    public static bool EsColorValido(string? color) => !string.IsNullOrWhiteSpace(color) && ColorRegex().IsMatch(color);

    /// <summary>
    /// Política de contraseñas (OWASP ASVS 2.1): mínimo 8 caracteres, mayúscula, minúscula,
    /// número y símbolo; no puede contener el correo del usuario.
    /// </summary>
    public static List<string> ValidarPassword(string? password, string? correo = null)
    {
        var errores = new List<string>();
        if (string.IsNullOrEmpty(password) || password.Length < 8) errores.Add("La contraseña debe tener al menos 8 caracteres.");
        if (password is { Length: > 128 }) errores.Add("La contraseña no puede superar 128 caracteres.");
        if (password is null) return errores;
        if (!password.Any(char.IsUpper)) errores.Add("La contraseña debe incluir al menos una letra mayúscula.");
        if (!password.Any(char.IsLower)) errores.Add("La contraseña debe incluir al menos una letra minúscula.");
        if (!password.Any(char.IsDigit)) errores.Add("La contraseña debe incluir al menos un número.");
        if (password.All(char.IsLetterOrDigit)) errores.Add("La contraseña debe incluir al menos un símbolo (!@#$%...).");
        var usuario = correo?.Split('@')[0];
        if (!string.IsNullOrWhiteSpace(usuario) && usuario.Length >= 3 && password.Contains(usuario, StringComparison.OrdinalIgnoreCase))
            errores.Add("La contraseña no debe contener su usuario de correo.");
        return errores;
    }

    /// <summary>Ejecuta las validaciones DataAnnotations de cualquier objeto (DTO) en el servidor.</summary>
    public static List<string> ValidarModelo(object modelo)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(modelo, new ValidationContext(modelo), resultados, validateAllProperties: true);
        return resultados.Select(r => r.ErrorMessage ?? "Dato inválido").ToList();
    }

    /// <summary>Firmas binarias ("magic numbers") de las imágenes permitidas.</summary>
    private static readonly Dictionary<string, byte[][]> FirmasImagen = new()
    {
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".png"] = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
        [".webp"] = [[0x52, 0x49, 0x46, 0x46]],
    };

    public const long TamanoMaximoImagen = 4 * 1024 * 1024; // 4 MB

    /// <summary>
    /// Valida una imagen subida (OWASP: File Upload Cheat Sheet): extensión en lista blanca,
    /// tamaño máximo y firma binaria real del archivo (no basta con la extensión).
    /// </summary>
    public static string? ValidarImagen(string nombreArchivo, long tamano, Stream contenido)
    {
        var ext = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        if (!FirmasImagen.TryGetValue(ext, out var firmas)) return "Formato no permitido. Use JPG, PNG o WEBP.";
        if (tamano <= 0) return "El archivo está vacío.";
        if (tamano > TamanoMaximoImagen) return "La imagen supera el tamaño máximo de 4 MB.";

        var cabecera = new byte[8];
        var leidos = contenido.Read(cabecera, 0, cabecera.Length);
        if (contenido.CanSeek) contenido.Position = 0;
        return firmas.Any(f => leidos >= f.Length && cabecera.Take(f.Length).SequenceEqual(f))
            ? null
            : "El contenido del archivo no corresponde a una imagen válida.";
    }
}
