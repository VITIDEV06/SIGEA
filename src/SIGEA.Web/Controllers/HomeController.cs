using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SIGEA.Business.Servicios;
using SIGEA.Domain.Enums;
using SIGEA.Web.Infraestructura;
using SIGEA.Web.Models;

namespace SIGEA.Web.Controllers;

/// <summary>Página pública: presentación del sistema, catálogo de eventos y detalle.</summary>
public class HomeController(IEventoService eventos, ICategoriaService categorias, IDashboardService dashboard, IInscripcionService inscripciones) : BaseController
{
    public async Task<IActionResult> Index()
    {
        var proximos = await eventos.ListarPublicosAsync(null, null, 1, 6);
        var resumen = await dashboard.ResumenAsync();
        return View(new InicioVm(proximos.Items, await categorias.ListarAsync(soloActivas: true), resumen));
    }

    [HttpGet("eventos")]
    public async Task<IActionResult> Eventos(string? buscar, int? categoria, int pagina = 1)
    {
        ViewBag.Categorias = await categorias.ListarAsync(soloActivas: true);
        ViewBag.Buscar = buscar;
        ViewBag.Categoria = categoria;
        return View(await eventos.ListarPublicosAsync(buscar, categoria, pagina));
    }

    [HttpGet("eventos/{id:int}")]
    public async Task<IActionResult> Evento(int id)
    {
        var ev = await eventos.ObtenerDetalleAsync(id);
        // Los borradores no son visibles al público (solo al personal con permiso).
        if (ev is null || (ev.Estado == EstadoEvento.Borrador && !User.Puede(Modulo.Eventos))) return NotFound();
        var miInscripcion = ParticipanteId is { } pid ? await inscripciones.ObtenerPorEventoYParticipanteAsync(id, pid) : null;
        return View(new EventoPublicoVm(ev, await eventos.CuposDisponiblesAsync(id), miInscripcion));
    }

    [HttpGet("acerca")]
    public IActionResult Acerca() => View();

    // Route (no HttpGet): la re-ejecución de StatusCodePages conserva el método original (p. ej. POST sin token = 400).
    [Route("error/{codigo:int}"), IgnoreAntiforgeryToken]
    [EnableRateLimiting("publico")]
    public IActionResult Error([FromRoute] int codigo, [FromQuery] string? @ref)
    {
        if (codigo is < 400 or > 599) codigo = 500;
        Response.StatusCode = codigo;
        return View("Error", new ErrorVm(codigo, @ref));
    }
}
