using SIGEA.Business.Validacion;
using SIGEA.Domain.Common;
using SkiaSharp;

namespace SIGEA.Business.Infraestructura;

public record ImagenGuardada(string Ruta, string ThumbRuta);

public interface IImagenService
{
    /// <summary>Valida, re-codifica (elimina metadatos EXIF) y guarda la imagen y su miniatura de tamaño uniforme.</summary>
    Task<Resultado<ImagenGuardada>> GuardarAsync(Stream contenido, string nombre, long tamano, string carpeta,
        SKSizeI maximo, SKSizeI miniatura, CancellationToken ct = default);

    /// <summary>Genera una imagen decorativa (degradado del color de la categoría) para los datos de ejemplo.</summary>
    Task<ImagenGuardada> GenerarIlustracionAsync(string carpeta, string colorHex, int variante, CancellationToken ct = default);

    void Eliminar(params string?[] rutas);
}

/// <summary>Procesamiento de imágenes con SkiaSharp (licencia MIT).</summary>
public class ImagenService(RutasSistema rutas) : IImagenService
{
    public static readonly SKSizeI EventoGrande = new(1600, 900);
    public static readonly SKSizeI EventoThumb = new(480, 270);
    public static readonly SKSizeI FotoGrande = new(800, 800);
    public static readonly SKSizeI FotoThumb = new(240, 240);
    private const int Calidad = 85;
    private static readonly SKSamplingOptions Muestreo = new(SKCubicResampler.Mitchell);

    public async Task<Resultado<ImagenGuardada>> GuardarAsync(Stream contenido, string nombre, long tamano, string carpeta,
        SKSizeI maximo, SKSizeI miniatura, CancellationToken ct = default)
    {
        // 1) Validación de extensión, tamaño y firma binaria real (OWASP File Upload).
        var error = Validador.ValidarImagen(nombre, tamano, contenido);
        if (error is not null) return Resultado<ImagenGuardada>.Falla(error);

        using var ms = new MemoryStream();
        await contenido.CopyToAsync(ms, ct);
        ms.Position = 0;

        // 2) Decodificación: si no es una imagen real, falla aquí.
        using var codec = SKCodec.Create(ms);
        if (codec is null) return Resultado<ImagenGuardada>.Falla("El archivo no es una imagen válida o está dañado.");
        using var decodificada = SKBitmap.Decode(codec);
        if (decodificada is null) return Resultado<ImagenGuardada>.Falla("No se pudo leer la imagen.");
        using var original = Orientar(decodificada, codec.EncodedOrigin);

        var (dir, urlDir) = Carpeta(carpeta);
        var baseNombre = $"{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}"[..30];

        // 3) Imagen grande: se reduce si excede el máximo (mantiene la proporción).
        var escala = Math.Min(1f, Math.Min(maximo.Width / (float)original.Width, maximo.Height / (float)original.Height));
        var tamGrande = new SKSizeI(Math.Max(1, (int)(original.Width * escala)), Math.Max(1, (int)(original.Height * escala)));
        using (var grande = Dibujar(original, tamGrande, new SKRect(0, 0, original.Width, original.Height)))
            await GuardarJpegAsync(grande, Path.Combine(dir, baseNombre + ".jpg"), ct);

        // 4) Miniatura: recorte centrado para que TODAS tengan exactamente el mismo tamaño.
        using (var thumb = Dibujar(original, miniatura, RecorteCentrado(original.Width, original.Height, miniatura)))
            await GuardarJpegAsync(thumb, Path.Combine(dir, baseNombre + "_thumb.jpg"), ct);

        return Resultado<ImagenGuardada>.Ok(new ImagenGuardada($"{urlDir}/{baseNombre}.jpg", $"{urlDir}/{baseNombre}_thumb.jpg"));
    }

    public async Task<ImagenGuardada> GenerarIlustracionAsync(string carpeta, string colorHex, int variante, CancellationToken ct = default)
    {
        var w = EventoGrande.Width; var h = EventoGrande.Height;
        var color = SKColor.Parse(colorHex);
        color.ToHsl(out var hue, out var sat, out var lum);
        var claro = SKColor.FromHsl(hue, sat, Math.Min(lum + 18, 80));
        var oscuro = SKColor.FromHsl((hue + 25) % 360, sat, Math.Max(lum - 22, 12));

        using var bmp = new SKBitmap(w, h);
        using (var canvas = new SKCanvas(bmp))
        {
            using var fondo = new SKPaint { IsAntialias = true };
            fondo.Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(w, h), [claro, color, oscuro], [0f, 0.55f, 1f], SKShaderTileMode.Clamp);
            canvas.DrawRect(0, 0, w, h, fondo);

            var rnd = new Random(variante * 7919 + hue.GetHashCode());
            using var circulo = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };
            for (var i = 0; i < 9; i++)
            {
                circulo.StrokeWidth = rnd.Next(2, 14);
                circulo.Color = SKColors.White.WithAlpha((byte)rnd.Next(18, 60));
                canvas.DrawCircle(rnd.Next(w), rnd.Next(h), rnd.Next(60, 420), circulo);
            }
            using var puntos = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha(40) };
            for (var x = 60; x < w; x += 48)
                for (var y = 60; y < h; y += 48)
                    if ((x + y + variante * 48) % 192 == 0) canvas.DrawCircle(x, y, 3, puntos);
        }

        var (dir, urlDir) = Carpeta(carpeta);
        var nombre = $"demo_{Guid.NewGuid():N}"[..17];
        await GuardarJpegAsync(bmp, Path.Combine(dir, nombre + ".jpg"), ct);
        using (var thumb = Dibujar(bmp, EventoThumb, RecorteCentrado(w, h, EventoThumb)))
            await GuardarJpegAsync(thumb, Path.Combine(dir, nombre + "_thumb.jpg"), ct);
        return new ImagenGuardada($"{urlDir}/{nombre}.jpg", $"{urlDir}/{nombre}_thumb.jpg");
    }

    public void Eliminar(params string?[] rutasRelativas)
    {
        var permitido = Path.GetFullPath(Path.Combine(rutas.WebRoot, "uploads"));
        foreach (var r in rutasRelativas.Where(r => !string.IsNullOrWhiteSpace(r) && r!.StartsWith("/uploads/")))
        {
            // Se verifica que la ruta resuelta siga dentro de wwwroot/uploads (anti path traversal).
            var fisica = Path.GetFullPath(Path.Combine(rutas.WebRoot, r!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
            if (fisica.StartsWith(permitido, StringComparison.OrdinalIgnoreCase) && File.Exists(fisica))
                File.Delete(fisica);
        }
    }

    // ------------------------------------------------------------------ utilidades

    private static SKBitmap Dibujar(SKBitmap origen, SKSizeI destino, SKRect fuente)
    {
        var bmp = new SKBitmap(destino.Width, destino.Height);
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.White);
        using var img = SKImage.FromBitmap(origen);
        canvas.DrawImage(img, fuente, new SKRect(0, 0, destino.Width, destino.Height), Muestreo);
        return bmp;
    }

    private static SKRect RecorteCentrado(int w, int h, SKSizeI destino)
    {
        var proporcion = destino.Width / (float)destino.Height;
        if (w / (float)h > proporcion)
        {
            var nuevoAncho = h * proporcion;
            var x = (w - nuevoAncho) / 2;
            return new SKRect(x, 0, x + nuevoAncho, h);
        }
        var nuevoAlto = w / proporcion;
        var y = (h - nuevoAlto) / 2;
        return new SKRect(0, y, w, y + nuevoAlto);
    }

    /// <summary>Corrige la rotación de fotos tomadas con el celular (orientación EXIF).</summary>
    private static SKBitmap Orientar(SKBitmap bmp, SKEncodedOrigin origen)
    {
        var grados = origen switch
        {
            SKEncodedOrigin.BottomRight => 180,
            SKEncodedOrigin.RightTop => 90,
            SKEncodedOrigin.LeftBottom => 270,
            _ => 0
        };
        var (w, h) = grados is 90 or 270 ? (bmp.Height, bmp.Width) : (bmp.Width, bmp.Height);
        var rotada = new SKBitmap(w, h);
        using var canvas = new SKCanvas(rotada);
        canvas.Translate(w / 2f, h / 2f);
        canvas.RotateDegrees(grados);
        canvas.Translate(-bmp.Width / 2f, -bmp.Height / 2f);
        using var imagen = SKImage.FromBitmap(bmp);
        canvas.DrawImage(imagen, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));
        return rotada;
    }

    private static async Task GuardarJpegAsync(SKBitmap bmp, string ruta, CancellationToken ct)
    {
        // Re-codificar a JPEG elimina cualquier metadato (GPS, cámara) o contenido oculto del archivo original.
        using var img = SKImage.FromBitmap(bmp);
        using var datos = img.Encode(SKEncodedImageFormat.Jpeg, Calidad);
        await using var fs = File.Create(ruta);
        datos.SaveTo(fs);
        await fs.FlushAsync(ct);
    }

    private (string Fisica, string Url) Carpeta(string carpeta)
    {
        var limpia = Sanitizador.NombreArchivo(carpeta);
        var dir = Path.Combine(rutas.WebRoot, "uploads", limpia);
        Directory.CreateDirectory(dir);
        return (dir, $"/uploads/{limpia}");
    }
}
