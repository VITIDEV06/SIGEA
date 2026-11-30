using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SIGEA.Business.Servicios;
using SIGEA.Web.Infraestructura;

namespace SIGEA.Web.Controllers;

/// <summary>Verificación PÚBLICA de certificados (se llega escaneando el QR del PDF).</summary>
[Route("verificar"), EnableRateLimiting("publico")]
public class VerificarController(ICertificadoService certificados) : BaseController
{
    [HttpGet("")]
    public IActionResult Index(string? folio) =>
        string.IsNullOrWhiteSpace(folio) ? View() : RedirectToAction(nameof(Folio), new { folio = folio.Trim() });

    [HttpGet("{folio}")]
    public async Task<IActionResult> Folio(string folio) => View("Resultado", await certificados.VerificarAsync(folio));
}
