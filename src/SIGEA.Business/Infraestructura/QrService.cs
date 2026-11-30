using QRCoder;

namespace SIGEA.Business.Infraestructura;

public interface IQrService
{
    byte[] GenerarPng(string contenido, int pixelesPorModulo = 10);
    string GenerarDataUri(string contenido, int pixelesPorModulo = 8);
}

/// <summary>Genera códigos QR (entradas de inscripción y verificación de certificados).</summary>
public class QrService : IQrService
{
    public byte[] GenerarPng(string contenido, int pixelesPorModulo = 10)
    {
        using var generador = new QRCodeGenerator();
        using var datos = generador.CreateQrCode(contenido, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(datos).GetGraphic(pixelesPorModulo, [21, 37, 54], [255, 255, 255]);
    }

    public string GenerarDataUri(string contenido, int pixelesPorModulo = 8) =>
        "data:image/png;base64," + Convert.ToBase64String(GenerarPng(contenido, pixelesPorModulo));
}
