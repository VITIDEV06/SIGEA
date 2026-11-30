using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIGEA.Business.Dtos;
using SIGEA.Business.Infraestructura;
using SIGEA.Business.Servicios;
using SIGEA.Data;
using SIGEA.Domain.Common;
using SIGEA.Domain.Enums;
using SIGEA.Web.Infraestructura;

namespace SIGEA.Web.Areas.Admin.Controllers;

/// <summary>Base del panel administrativo: solo personal (no participantes).</summary>
[Area("Admin"), Authorize(Policy = SigeaClaims.PoliticaPersonal)]
public abstract class AdminController : BaseController;

// ============================================================== DASHBOARD
[Permiso(Modulo.Dashboard)]
public class DashboardController(IDashboardService dashboard) : AdminController
{
    public async Task<IActionResult> Index() => View(await dashboard.ResumenAsync());
}

// ============================================================== USUARIOS
[Permiso(Modulo.Usuarios)]
public class UsuariosController(IUsuarioService usuarios, IRolService roles) : AdminController
{
    public async Task<IActionResult> Index(string? buscar, int? rolId, bool? activo, int pagina = 1)
    {
        ViewBag.Roles = await roles.ListarAsync();
        ViewBag.Buscar = buscar; ViewBag.RolId = rolId; ViewBag.Activo = activo;
        return View(await usuarios.ListarAsync(buscar, rolId, activo, pagina));
    }

    public async Task<IActionResult> Crear()
    {
        await CargarRolesAsync();
        return View("Form", new UsuarioDto());
    }

    [HttpPost]
    public async Task<IActionResult> Crear(UsuarioDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Password)) ModelState.AddModelError(nameof(dto.Password), "La contraseña inicial es obligatoria.");
        if (ModelState.IsValid)
        {
            var r = await usuarios.CrearAsync(dto);
            if (r.Exito) { Exito(r.Mensaje); return RedirectToAction(nameof(Index)); }
            AgregarErrores(r);
        }
        dto.Password = null;
        await CargarRolesAsync();
        return View("Form", dto);
    }

    public async Task<IActionResult> Editar(int id)
    {
        var dto = await usuarios.ObtenerAsync(id);
        if (dto is null) return NotFound();
        await CargarRolesAsync();
        return View("Form", dto);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, UsuarioDto dto)
    {
        dto.Id = id;
        ModelState.Remove(nameof(dto.Password));
        if (ModelState.IsValid)
        {
            var r = await usuarios.ActualizarAsync(dto, UsuarioId);
            if (r.Exito) { Exito(r.Mensaje); return RedirectToAction(nameof(Index)); }
            AgregarErrores(r);
        }
        await CargarRolesAsync();
        return View("Form", dto);
    }

    [HttpPost]
    public async Task<IActionResult> Estado(int id, bool activo)
    {
        Mostrar(await usuarios.CambiarEstadoAsync(id, activo, UsuarioId));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Restablecer(int id)
    {
        var r = await usuarios.RestablecerPasswordAsync(id);
        if (r.Exito) TempData["PasswordTemporal"] = r.Valor;
        Mostrar(r);
        return RedirectToAction(nameof(Index));
    }

    private async Task CargarRolesAsync() =>
        ViewBag.Roles = new SelectList((await roles.ListarAsync(soloActivos: true)).Where(r => !r.EsParticipante), "Id", "Nombre");
}

// ============================================================== ROLES
[Permiso(Modulo.Roles)]
public class RolesController(IRolService roles) : AdminController
{
    public async Task<IActionResult> Index() => View(await roles.ListarAsync());

    public IActionResult Crear() => View("Form", new RolDto());

    public async Task<IActionResult> Editar(int id)
    {
        var dto = await roles.ObtenerAsync(id);
        return dto is null ? NotFound() : View("Form", dto);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar(RolDto dto)
    {
        if (ModelState.IsValid)
        {
            var r = await roles.GuardarAsync(dto);
            if (r.Exito) { Exito(r.Mensaje); return RedirectToAction(nameof(Index)); }
            AgregarErrores(r);
        }
        return View("Form", dto);
    }

    [HttpPost]
    public async Task<IActionResult> Estado(int id, bool activo)
    {
        Mostrar(await roles.CambiarEstadoAsync(id, activo));
        return RedirectToAction(nameof(Index));
    }
}

// ============================================================== CATEGORÍAS
[Permiso(Modulo.Categorias)]
public class CategoriasController(ICategoriaService categorias) : AdminController
{
    public async Task<IActionResult> Index() => View(await categorias.ListarConConteoAsync());

    public IActionResult Crear() => View("Form", new CategoriaDto());

    public async Task<IActionResult> Editar(int id)
    {
        var dto = await categorias.ObtenerAsync(id);
        return dto is null ? NotFound() : View("Form", dto);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar(CategoriaDto dto)
    {
        if (ModelState.IsValid)
        {
            var r = await categorias.GuardarAsync(dto);
            if (r.Exito) { Exito(r.Mensaje); return RedirectToAction(nameof(Index)); }
            AgregarErrores(r);
        }
        return View("Form", dto);
    }

    [HttpPost]
    public async Task<IActionResult> Estado(int id, bool activo)
    {
        Mostrar(await categorias.CambiarEstadoAsync(id, activo));
        return RedirectToAction(nameof(Index));
    }
}

// ============================================================== PONENTES
[Permiso(Modulo.Ponentes)]
public class PonentesController(IPonenteService ponentes) : AdminController
{
    public async Task<IActionResult> Index(string? buscar, bool? activo, int pagina = 1)
    {
        ViewBag.Buscar = buscar; ViewBag.Activo = activo;
        return View(await ponentes.ListarAsync(buscar, activo, pagina));
    }

    public IActionResult Crear() => View("Form", new PonenteDto());

    public async Task<IActionResult> Editar(int id)
    {
        var p = await ponentes.ObtenerAsync(id);
        if (p is null) return NotFound();
        return View("Form", new PonenteDto
        {
            Id = p.Id, Nombre = p.Nombre, Apellido = p.Apellido, Correo = p.Correo, Especialidad = p.Especialidad,
            Institucion = p.Institucion, Biografia = p.Biografia, FotoThumbRuta = p.FotoThumbRuta, Activo = p.Activo
        });
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var p = await ponentes.ObtenerAsync(id);
        return p is null ? NotFound() : View(p);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar(PonenteDto dto, IFormFile? foto)
    {
        if (ModelState.IsValid)
        {
            await using var stream = foto?.OpenReadStream();
            var r = await ponentes.GuardarAsync(dto, stream, foto?.FileName, foto?.Length ?? 0);
            if (r.Exito) { Exito(r.Mensaje); return RedirectToAction(nameof(Detalle), new { id = r.Valor }); }
            AgregarErrores(r);
        }
        return View("Form", dto);
    }

    [HttpPost]
    public async Task<IActionResult> Estado(int id, bool activo)
    {
        Mostrar(await ponentes.CambiarEstadoAsync(id, activo));
        return RedirectToAction(nameof(Index));
    }
}

// ============================================================== EVENTOS
[Permiso(Modulo.Eventos)]
public class EventosController(IEventoService eventos, ICategoriaService categorias, IPonenteService ponentes, ICertificadoService certificados) : AdminController
{
    public async Task<IActionResult> Index(string? buscar, int? categoriaId, EstadoEvento? estado, int pagina = 1)
    {
        ViewBag.Categorias = await categorias.ListarAsync();
        ViewBag.Buscar = buscar; ViewBag.CategoriaId = categoriaId; ViewBag.Estado = estado;
        return View(await eventos.ListarAsync(buscar, categoriaId, estado, pagina));
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var ev = await eventos.ObtenerDetalleAsync(id);
        if (ev is null) return NotFound();
        ViewBag.Transiciones = eventos.TransicionesPermitidas(ev.Estado);
        ViewBag.Disponibles = await eventos.CuposDisponiblesAsync(id);
        return View(ev);
    }

    public async Task<IActionResult> Crear()
    {
        await CargarListasAsync();
        return View("Form", new EventoDto());
    }

    public async Task<IActionResult> Editar(int id)
    {
        var dto = await eventos.ObtenerParaEditarAsync(id);
        if (dto is null) return NotFound();
        await CargarListasAsync();
        return View("Form", dto);
    }

    [HttpPost, RequestSizeLimit(45 * 1024 * 1024)]
    public async Task<IActionResult> Guardar(EventoDto dto, List<IFormFile>? imagenes)
    {
        if (ModelState.IsValid)
        {
            var archivos = (imagenes ?? []).Where(f => f.Length > 0).Select(f => new ArchivoSubido(f.OpenReadStream(), f.FileName, f.Length)).ToList();
            try
            {
                var r = await eventos.GuardarAsync(dto, archivos);
                if (r.Exito) { Exito(r.Mensaje); return RedirectToAction(nameof(Detalle), new { id = r.Valor }); }
                AgregarErrores(r);
            }
            finally
            {
                foreach (var a in archivos) await a.Contenido.DisposeAsync();
            }
        }
        await CargarListasAsync();
        return View("Form", dto);
    }

    [HttpPost]
    public async Task<IActionResult> Estado(int id, EstadoEvento estado, string? motivo)
    {
        Mostrar(await eventos.CambiarEstadoAsync(id, estado, motivo));
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> EliminarImagen(int id, int eventoId)
    {
        Mostrar(await eventos.EliminarImagenAsync(id));
        return RedirectToAction(nameof(Detalle), new { id = eventoId });
    }

    [HttpPost]
    public async Task<IActionResult> Principal(int id, int eventoId)
    {
        Mostrar(await eventos.MarcarPrincipalAsync(id));
        return RedirectToAction(nameof(Detalle), new { id = eventoId });
    }

    [HttpPost, Permiso(Modulo.Certificados)]
    public async Task<IActionResult> EmitirCertificados(int id)
    {
        Mostrar(await certificados.EmitirMasivoAsync(id, UsuarioId));
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task CargarListasAsync()
    {
        ViewBag.Categorias = new SelectList(await categorias.ListarAsync(soloActivas: true), "Id", "Nombre");
        ViewBag.Ponentes = await ponentes.ListarActivosAsync();
    }
}

// ============================================================== INSCRIPCIONES
[Permiso(Modulo.Inscripciones)]
public class InscripcionesController(IInscripcionService inscripciones, IEventoService eventos, IReporteExcelService excel) : AdminController
{
    public async Task<IActionResult> Index(int eventoId, string? buscar, EstadoInscripcion? estado, int pagina = 1)
    {
        var ev = await eventos.ObtenerDetalleAsync(eventoId);
        if (ev is null) return NotFound();
        ViewBag.Evento = ev;
        ViewBag.Buscar = buscar; ViewBag.EstadoFiltro = estado;
        return View(await inscripciones.ListarPorEventoAsync(eventoId, buscar, estado, pagina));
    }

    [HttpPost]
    public async Task<IActionResult> Cancelar(int id, int eventoId)
    {
        Mostrar(await inscripciones.CancelarAsync(id, null));
        return RedirectToAction(nameof(Index), new { eventoId });
    }

    public async Task<IActionResult> Excel(int eventoId) => Excel(await excel.InscritosAsync(eventoId), "Inscritos");
}

// ============================================================== CHECK-IN / ASISTENCIA
[Permiso(Modulo.Asistencia)]
public class AsistenciaController(IInscripcionService inscripciones, IEventoService eventos) : AdminController
{
    public async Task<IActionResult> Index()
    {
        // Consulta dedicada: antes solo se revisaba la primera página del listado (10 eventos).
        ViewBag.EventosHoy = await eventos.ListarDelDiaAsync(DateTime.Today);
        return View();
    }

    /// <summary>Endpoint JSON que usa el lector QR de la cámara (protegido con token anti-CSRF).</summary>
    [HttpPost]
    public async Task<IActionResult> Registrar([FromForm] string codigo)
    {
        var r = await inscripciones.CheckInAsync(codigo, UsuarioId);
        return Json(new
        {
            exito = r.Exito,
            mensaje = r.Mensaje,
            tipo = r.Tipo,
            participante = r.Inscripcion?.Participante?.NombreCompleto,
            cedula = r.Inscripcion?.Participante?.Cedula,
            evento = r.Inscripcion?.Evento?.Titulo,
            hora = DateTime.Now.ToString("HH:mm:ss")
        });
    }
}

// ============================================================== CERTIFICADOS
[Permiso(Modulo.Certificados)]
public class CertificadosController(ICertificadoService certificados, IEventoService eventos) : AdminController
{
    public async Task<IActionResult> Index(string? buscar, int? eventoId, int pagina = 1)
    {
        ViewBag.Eventos = (await eventos.ListarAsync(null, null, EstadoEvento.Finalizado, 1)).Items;
        ViewBag.Buscar = buscar; ViewBag.EventoId = eventoId;
        return View(await certificados.ListarAsync(buscar, eventoId, pagina));
    }

    public async Task<IActionResult> Pdf(string folio)
    {
        var bytes = await certificados.GenerarPdfAsync(folio);
        return bytes is null ? NotFound() : File(bytes, "application/pdf", $"Certificado_{folio}.pdf");
    }

    [HttpPost]
    public async Task<IActionResult> Emitir(int inscripcionId, int eventoId)
    {
        Mostrar(await certificados.EmitirAsync(inscripcionId, UsuarioId));
        return RedirectToAction("Index", "Inscripciones", new { eventoId });
    }

    [HttpPost]
    public async Task<IActionResult> Revocar(int id, string motivo)
    {
        Mostrar(await certificados.RevocarAsync(id, motivo));
        return RedirectToAction(nameof(Index));
    }
}

// ============================================================== PARTICIPANTES
[Permiso(Modulo.Participantes)]
public class ParticipantesController(IParticipanteService participantes, IReporteExcelService excel) : AdminController
{
    public async Task<IActionResult> Index(string? buscar, TipoParticipante? tipo, Sexo? sexo, int pagina = 1)
    {
        ViewBag.Buscar = buscar; ViewBag.Tipo = tipo; ViewBag.Sexo = sexo;
        return View(await participantes.ListarAsync(buscar, tipo, sexo, pagina));
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var p = await participantes.ObtenerAsync(id);
        return p is null ? NotFound() : View(p);
    }

    public async Task<IActionResult> Excel(string? buscar, TipoParticipante? tipo, Sexo? sexo) =>
        Excel(await excel.ParticipantesAsync(buscar, tipo, sexo), "Participantes");
}

// ============================================================== REPORTES
[Permiso(Modulo.Reportes)]
public class ReportesController(IDashboardService dashboard, ICategoriaService categorias, IReporteExcelService excel) : AdminController
{
    public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta, int? categoriaId, EstadoEvento? estado, int pagina = 1)
    {
        ViewBag.Categorias = await categorias.ListarAsync();
        ViewBag.Desde = desde; ViewBag.Hasta = hasta; ViewBag.CategoriaId = categoriaId; ViewBag.Estado = estado;
        return View(await dashboard.ParticipacionAsync(desde, hasta, categoriaId, estado, pagina));
    }

    public async Task<IActionResult> ExcelParticipacion(DateTime? desde, DateTime? hasta, int? categoriaId, EstadoEvento? estado) =>
        Excel(await excel.ParticipacionAsync(desde, hasta, categoriaId, estado), "Participacion");

    public async Task<IActionResult> ExcelEstadisticas() => Excel(await excel.EstadisticasAsync(), "Estadisticas_SIGEA");

    public async Task<IActionResult> ExcelEncuestas(int? eventoId) => Excel(await excel.EncuestasAsync(eventoId), "Encuestas");
}

// ============================================================== AUDITORÍA, ERRORES Y SISTEMA
[Permiso(Modulo.Auditoria)]
public class AuditoriaController(IAuditoriaService auditoria, IErrorLogService errores, IReporteExcelService excel, ConexionBD conexion) : AdminController
{
    public async Task<IActionResult> Index(string? tabla, string? accion, string? buscar, DateTime? desde, DateTime? hasta, int pagina = 1)
    {
        ViewBag.Tablas = await auditoria.TablasAsync();
        ViewBag.Tabla = tabla; ViewBag.Accion = accion; ViewBag.Buscar = buscar; ViewBag.Desde = desde; ViewBag.Hasta = hasta;
        return View(await auditoria.ListarAsync(tabla, accion, buscar, desde, hasta, pagina));
    }

    [HttpPost]
    public async Task<IActionResult> VerificarCadena()
    {
        var (integra, alterado, revisados) = await auditoria.VerificarCadenaAsync();
        if (integra) Exito($"Bitácora íntegra: se verificaron {revisados} registros encadenados y ninguno fue alterado.");
        else Error($"¡ALERTA! La cadena de la bitácora está rota en el registro #{alterado}. Un registro fue modificado o eliminado.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Excel(DateTime? desde, DateTime? hasta) => Excel(await excel.AuditoriaAsync(desde, hasta), "Bitacora");

    public async Task<IActionResult> Errores(string? buscar, int pagina = 1)
    {
        ViewBag.Buscar = buscar;
        return View(await errores.ListarAsync(buscar, pagina));
    }

    public async Task<IActionResult> Error(long id)
    {
        var e = await errores.ObtenerAsync(id);
        return e is null ? NotFound() : View("ErrorDetalle", e);
    }

    public async Task<IActionResult> Sistema()
    {
        ViewBag.Prueba = await conexion.ProbarAsync();
        ViewBag.Servidor = conexion.Servidor;
        ViewBag.BaseDatos = conexion.BaseDatos;
        return View();
    }

    /// <summary>Respaldo completo de la BD (.bak) en App_Data/respaldos y descarga inmediata.</summary>
    [HttpPost]
    public async Task<IActionResult> Respaldo([FromServices] RutasSistema rutas, [FromServices] IAuditoriaService bitacora)
    {
        var archivo = await conexion.RespaldarAsync(rutas.CarpetaRespaldos is { Length: > 0 } c ? c : Path.Combine(rutas.DatosPrivados, "respaldos"));
        await bitacora.RegistrarAsync(AccionAuditoria.RESPALDO, "BaseDatos", null, new { archivo = Path.GetFileName(archivo) });
        return PhysicalFile(archivo, "application/octet-stream", Path.GetFileName(archivo));
    }

    /// <summary>Genera un error a propósito para demostrar el control de errores y su evidencia.</summary>
    [HttpPost]
    public IActionResult ProbarError() => throw new InvalidOperationException("Error de prueba generado desde el panel de Auditoría para demostrar el registro de evidencias.");
}
