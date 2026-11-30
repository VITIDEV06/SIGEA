using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGEA.Business.Dtos;
using SIGEA.Business.Infraestructura;
using SIGEA.Business.Servicios;
using SIGEA.Web.Infraestructura;

namespace SIGEA.Web.Controllers;

/// <summary>Portal del participante: mis eventos, entradas QR, certificados, encuestas y perfil.</summary>
[Authorize(Policy = SigeaClaims.PoliticaParticipante), Route("portal")]
public class PortalController(
    IInscripcionService inscripciones,
    ICertificadoService certificados,
    IParticipanteService participantes,
    IPdfService pdf,
    IQrService qr) : BaseController
{
    private int Pid => ParticipanteId!.Value;

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await inscripciones.MisInscripcionesAsync(Pid));

    [HttpPost("inscribirse/{eventoId:int}")]
    public async Task<IActionResult> Inscribirse(int eventoId)
    {
        var r = await inscripciones.InscribirAsync(eventoId, Pid, Ip);
        Mostrar(r);
        return r.Exito ? RedirectToAction(nameof(Entrada), new { id = r.Valor!.Id }) : RedirectToAction("Evento", "Home", new { id = eventoId });
    }

    [HttpPost("cancelar/{id:int}")]
    public async Task<IActionResult> Cancelar(int id)
    {
        Mostrar(await inscripciones.CancelarAsync(id, Pid));
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("entrada/{id:int}")]
    public async Task<IActionResult> Entrada(int id)
    {
        var ins = await inscripciones.ObtenerAsync(id, Pid);
        if (ins is null) return NotFound();
        ViewBag.Qr = qr.GenerarDataUri(ins.CodigoQR, 8);
        return View(ins);
    }

    [HttpGet("entrada/{id:int}/pdf")]
    public async Task<IActionResult> EntradaPdf(int id)
    {
        var ins = await inscripciones.ObtenerAsync(id, Pid);
        if (ins is null) return NotFound();
        return File(pdf.Entrada(ins), "application/pdf", $"Entrada_{ins.Evento!.Codigo}.pdf");
    }

    [HttpGet("certificado/{folio}")]
    public async Task<IActionResult> Certificado(string folio)
    {
        var bytes = await certificados.GenerarPdfAsync(folio, Pid);
        return bytes is null ? NotFound() : File(bytes, "application/pdf", $"Certificado_{folio}.pdf");
    }

    [HttpGet("encuesta/{id:int}")]
    public async Task<IActionResult> Encuesta(int id)
    {
        var ins = await inscripciones.ObtenerAsync(id, Pid);
        if (ins is null) return NotFound();
        if (ins.Encuesta is not null) { Exito("Ya respondió esta encuesta. ¡Gracias!"); return RedirectToAction(nameof(Index)); }
        ViewBag.Inscripcion = ins;
        return View(new EncuestaDto { InscripcionId = id });
    }

    [HttpPost("encuesta/{id:int}")]
    public async Task<IActionResult> Encuesta(int id, EncuestaDto dto)
    {
        dto.InscripcionId = id;
        var r = ModelState.IsValid ? await inscripciones.ResponderEncuestaAsync(dto, Pid) : SIGEA.Domain.Common.Resultado.Falla("Revise las calificaciones.");
        if (r.Exito) { Exito(r.Mensaje); return RedirectToAction(nameof(Index)); }
        AgregarErrores(r);
        ViewBag.Inscripcion = await inscripciones.ObtenerAsync(id, Pid);
        return View(dto);
    }

    [HttpGet("perfil")]
    public async Task<IActionResult> Perfil()
    {
        ViewBag.Participante = await participantes.ObtenerAsync(Pid);
        return View(await participantes.ObtenerPerfilAsync(Pid));
    }

    [HttpPost("perfil")]
    public async Task<IActionResult> Perfil(PerfilDto dto)
    {
        var r = ModelState.IsValid ? await participantes.ActualizarPerfilAsync(Pid, dto) : SIGEA.Domain.Common.Resultado.Falla("Revise los datos.");
        if (r.Exito) { Exito(r.Mensaje); return RedirectToAction(nameof(Perfil)); }
        AgregarErrores(r);
        ViewBag.Participante = await participantes.ObtenerAsync(Pid);
        return View(dto);
    }
}
