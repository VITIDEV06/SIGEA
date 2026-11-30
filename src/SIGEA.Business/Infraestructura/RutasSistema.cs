namespace SIGEA.Business.Infraestructura;

/// <summary>Rutas físicas y URL base que la capa de presentación entrega a la capa de negocio.</summary>
public class RutasSistema
{
    /// <summary>Carpeta wwwroot (archivos públicos: imágenes).</summary>
    public string WebRoot { get; set; } = string.Empty;

    /// <summary>Carpeta privada (llaves RSA). NUNCA dentro de wwwroot.</summary>
    public string DatosPrivados { get; set; } = string.Empty;

    /// <summary>
    /// Carpeta donde SQL Server escribe los .bak. BACKUP DATABASE se ejecuta en el servidor SQL, por lo que,
    /// si SQL Server corre en otra máquina o contenedor, esta carpeta debe estar compartida con la aplicación.
    /// </summary>
    public string CarpetaRespaldos { get; set; } = string.Empty;

    /// <summary>URL pública del sitio (para el QR de verificación de certificados).</summary>
    public string UrlBase { get; set; } = "https://localhost:5001";

    /// <summary>Institución emisora que aparece en los certificados (configurable: Sigea:NombreInstitucion).</summary>
    public string NombreInstitucion { get; set; } = "Universidad Nexo";
    public string NombreUnidad { get; set; } = "Coordinación de Eventos Académicos";
}
