using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIGEA.Business.Infraestructura;
using SIGEA.Business.Validacion;
using SIGEA.Data;
using SIGEA.Data.Repositorios;
using SIGEA.Domain.Common;
using SIGEA.Domain.Contracts;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Servicios;

public enum EstadoVerificacion { Valido, Alterado, Revocado, NoEncontrado }

public record VerificacionCertificado(
    EstadoVerificacion Estado,
    string Titulo,
    string Detalle,
    Certificado? Certificado,
    bool FirmaValida,
    bool DatosCoinciden,
    IReadOnlyList<string> Diferencias);

public interface ICertificadoService
{
    Task<Resultado<Certificado>> EmitirAsync(int inscripcionId, int usuarioId);
    Task<Resultado<int>> EmitirMasivoAsync(int eventoId, int usuarioId);
    Task<VerificacionCertificado> VerificarAsync(string folio);
    Task<Resultado> RevocarAsync(int id, string motivo);
    Task<Paginado<Certificado>> ListarAsync(string? buscar, int? eventoId, int pagina);
    Task<Certificado?> ObtenerPorFolioAsync(string folio);
    Task<byte[]?> GenerarPdfAsync(string folio, int? participanteId = null);
    string UrlVerificacion(string folio);
}

/// <summary>
/// Emisión y verificación de certificados FIRMADOS DIGITALMENTE.
///
///  1. Se arma un JSON canónico con los datos del certificado (participante, evento, horas...).
///  2. Se firma con la llave PRIVADA RSA (contrato ICryptoService "firma").
///  3. Se guarda el JSON, la firma y su huella SHA-256 (contrato ICryptoService "integridad").
///
/// En la verificación pública se comprueba (a) que la firma corresponde al JSON guardado y
/// (b) que el JSON coincide con los datos ACTUALES de la base de datos. Si alguien modifica
/// directamente un nombre, las horas o la firma en la BD, el certificado aparece como ALTERADO.
/// </summary>
public class CertificadoService(
    SigeaDbContext db,
    [FromKeyedServices(CryptoKeys.Firma)] ICryptoService firma,
    [FromKeyedServices(CryptoKeys.Integridad)] ICryptoService integridad,
    IPdfService pdf,
    IAuditoriaService auditoria,
    RutasSistema rutas) : ICertificadoService
{
    private static readonly JsonSerializerOptions JsonCanonico = new() { WriteIndented = false };

    public string UrlVerificacion(string folio) => $"{rutas.UrlBase.TrimEnd('/')}/verificar/{Uri.EscapeDataString(folio)}";

    public async Task<Resultado<Certificado>> EmitirAsync(int inscripcionId, int usuarioId)
    {
        var ins = await CargarInscripcion().FirstOrDefaultAsync(i => i.Id == inscripcionId);
        if (ins is null) return Resultado<Certificado>.Falla("Inscripción no encontrada.");
        if (ins.Evento!.Estado != EstadoEvento.Finalizado) return Resultado<Certificado>.Falla("Solo se emiten certificados de eventos FINALIZADOS.");
        if (ins.Estado != EstadoInscripcion.Asistio) return Resultado<Certificado>.Falla("El participante no registró asistencia.");
        if (ins.Certificado is not null) return Resultado<Certificado>.Falla($"Ya existe el certificado {ins.Certificado.Folio}.");

        var cert = await CrearAsync(ins, usuarioId, await SiguienteNumeroAsync());
        await db.SaveChangesAsync();
        await auditoria.RegistrarAsync(AccionAuditoria.EMITIR, "Certificados", cert.Id.ToString(), new { cert.Folio, cert.Huella });
        return Resultado<Certificado>.Ok(cert, $"Certificado {cert.Folio} emitido y firmado digitalmente.");
    }

    public async Task<Resultado<int>> EmitirMasivoAsync(int eventoId, int usuarioId)
    {
        var ev = await db.Eventos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventoId);
        if (ev is null) return Resultado<int>.Falla("Evento no encontrado.");
        if (ev.Estado != EstadoEvento.Finalizado) return Resultado<int>.Falla("El evento debe estar FINALIZADO para emitir certificados.");

        var pendientes = await CargarInscripcion()
            .Where(i => i.EventoId == eventoId && i.Estado == EstadoInscripcion.Asistio && i.Certificado == null)
            .ToListAsync();
        if (pendientes.Count == 0) return Resultado<int>.Ok(0, "No hay certificados pendientes de emitir para este evento.");

        var numero = await SiguienteNumeroAsync();
        foreach (var ins in pendientes) await CrearAsync(ins, usuarioId, numero++);
        await db.SaveChangesAsync();
        await auditoria.RegistrarAsync(AccionAuditoria.EMITIR, "Certificados", null, new { evento = ev.Codigo, cantidad = pendientes.Count });
        return Resultado<int>.Ok(pendientes.Count, $"Se emitieron y firmaron {pendientes.Count} certificado(s).");
    }

    public async Task<VerificacionCertificado> VerificarAsync(string folio)
    {
        folio = Sanitizador.Texto(folio, 30).ToUpperInvariant();
        var cert = await db.Certificados.AsNoTracking()
            .Include(c => c.EmitidoPor)
            .Include(c => c.Inscripcion).ThenInclude(i => i!.Participante)
            .Include(c => c.Inscripcion).ThenInclude(i => i!.Evento).ThenInclude(e => e!.Categoria)
            .FirstOrDefaultAsync(c => c.Folio == folio);

        if (cert is null)
            return new(EstadoVerificacion.NoEncontrado, "Certificado no encontrado",
                "No existe ningún certificado emitido con ese folio. Verifique que lo escribió correctamente.", null, false, false, []);

        var firmaValida = firma.Verificar(cert.ContenidoFirmado, cert.Firma)
                          && integridad.Verificar(cert.ContenidoFirmado, cert.Huella);
        var actual = ContenidoCanonico(cert.Inscripcion!, cert.Folio, cert.FechaEmision);
        var diferencias = Diferencias(cert.ContenidoFirmado, actual);
        var coinciden = diferencias.Count == 0;

        if (!firmaValida || !coinciden)
            return new(EstadoVerificacion.Alterado, "¡ATENCIÓN! Certificado NO CONFIABLE",
                "Los datos de este certificado fueron modificados después de su firma. La firma digital no corresponde con la información registrada.",
                cert, firmaValida, coinciden, diferencias);

        if (cert.Revocado)
            return new(EstadoVerificacion.Revocado, "Certificado REVOCADO",
                $"Este certificado fue anulado por la institución. Motivo: {cert.MotivoRevocacion}", cert, true, true, []);

        return new(EstadoVerificacion.Valido, "Certificado auténtico y válido",
            "La firma digital es válida y los datos coinciden exactamente con los registros oficiales.", cert, true, true, []);
    }

    public async Task<Resultado> RevocarAsync(int id, string motivo)
    {
        motivo = Sanitizador.Texto(motivo, 300);
        if (motivo.Length < 10) return Resultado.Falla("Indique un motivo de revocación (mínimo 10 caracteres).");
        var cert = await db.Certificados.FindAsync(id);
        if (cert is null) return Resultado.Falla("Certificado no encontrado.");
        if (cert.Revocado) return Resultado.Falla("El certificado ya estaba revocado.");
        cert.Revocado = true;
        cert.MotivoRevocacion = motivo;
        await db.SaveChangesAsync();
        await auditoria.RegistrarAsync(AccionAuditoria.REVOCAR, "Certificados", cert.Id.ToString(), new { cert.Folio, motivo });
        return Resultado.Ok($"Certificado {cert.Folio} revocado.");
    }

    public Task<Paginado<Certificado>> ListarAsync(string? buscar, int? eventoId, int pagina)
    {
        var q = db.Certificados.AsNoTracking()
            .Include(c => c.Inscripcion).ThenInclude(i => i!.Participante)
            .Include(c => c.Inscripcion).ThenInclude(i => i!.Evento)
            .AsQueryable();
        buscar = Sanitizador.Busqueda(buscar);
        if (buscar is not null) q = q.Where(c => c.Folio.Contains(buscar) || c.Inscripcion!.Participante!.Cedula.Contains(buscar)
                                                || c.Inscripcion.Participante.Nombre.Contains(buscar) || c.Inscripcion.Participante.Apellido.Contains(buscar));
        if (eventoId > 0) q = q.Where(c => c.Inscripcion!.EventoId == eventoId);
        return q.OrderByDescending(c => c.Id).PaginarAsync(pagina, 15);
    }

    public Task<Certificado?> ObtenerPorFolioAsync(string folio) =>
        db.Certificados.AsNoTracking()
            .Include(c => c.EmitidoPor)
            .Include(c => c.Inscripcion).ThenInclude(i => i!.Participante)
            .Include(c => c.Inscripcion).ThenInclude(i => i!.Evento).ThenInclude(e => e!.Categoria)
            .FirstOrDefaultAsync(c => c.Folio == folio);

    public async Task<byte[]?> GenerarPdfAsync(string folio, int? participanteId = null)
    {
        var cert = await ObtenerPorFolioAsync(Sanitizador.Texto(folio, 30).ToUpperInvariant());
        if (cert is null || cert.Revocado) return null;
        if (participanteId.HasValue && cert.Inscripcion!.ParticipanteId != participanteId) return null;
        return pdf.Certificado(cert, UrlVerificacion(cert.Folio));
    }

    // ----------------------------------------------------------------- privados

    private IQueryable<Inscripcion> CargarInscripcion() =>
        db.Inscripciones.Include(i => i.Participante).Include(i => i.Certificado)
            .Include(i => i.Evento).ThenInclude(e => e!.Categoria);

    private async Task<Certificado> CrearAsync(Inscripcion ins, int usuarioId, int numero)
    {
        var fecha = DateTime.Now;
        fecha = new DateTime(fecha.Year, fecha.Month, fecha.Day, fecha.Hour, fecha.Minute, fecha.Second, fecha.Kind);
        var folio = $"SIGEA-{fecha.Year}-{numero:000000}";
        var contenido = ContenidoCanonico(ins, folio, fecha);
        var cert = new Certificado
        {
            InscripcionId = ins.Id,
            Folio = folio,
            FechaEmision = fecha,
            ContenidoFirmado = contenido,
            Firma = firma.Transformar(contenido),
            AlgoritmoFirma = firma.Algoritmo,
            Huella = integridad.Transformar(contenido),
            EmitidoPorId = usuarioId
        };
        db.Certificados.Add(cert);
        await Task.CompletedTask;
        return cert;
    }

    private async Task<int> SiguienteNumeroAsync()
    {
        var prefijo = $"SIGEA-{DateTime.Now.Year}-";
        var ultimo = await db.Certificados.Where(c => c.Folio.StartsWith(prefijo)).OrderByDescending(c => c.Folio).Select(c => c.Folio).FirstOrDefaultAsync();
        return ultimo is null ? 1 : int.Parse(ultimo[prefijo.Length..]) + 1;
    }

    /// <summary>JSON canónico (orden de campos fijo) con todos los datos que certifica el documento.</summary>
    public static string ContenidoCanonico(Inscripcion ins, string folio, DateTime fechaEmision)
    {
        var p = ins.Participante!;
        var e = ins.Evento!;
        var datos = new SortedDictionary<string, string>
        {
            ["folio"] = folio,
            ["participante"] = $"{p.Nombre} {p.Apellido}",
            ["cedula"] = p.Cedula,
            ["eventoCodigo"] = e.Codigo,
            ["evento"] = e.Titulo,
            ["categoria"] = e.Categoria?.Nombre ?? string.Empty,
            ["modalidad"] = e.Modalidad.ToString(),
            ["horas"] = e.HorasAcademicas.ToString(),
            ["fechaInicio"] = e.FechaInicio.ToString("yyyy-MM-dd"),
            ["fechaFin"] = e.FechaFin.ToString("yyyy-MM-dd"),
            ["asistencia"] = ins.FechaCheckIn?.ToString("yyyy-MM-ddTHH:mm") ?? string.Empty,
            ["emision"] = fechaEmision.ToString("yyyy-MM-ddTHH:mm:ss")
        };
        return JsonSerializer.Serialize(datos, JsonCanonico);
    }

    private static List<string> Diferencias(string firmado, string actual)
    {
        try
        {
            var a = JsonSerializer.Deserialize<Dictionary<string, string>>(firmado) ?? [];
            var b = JsonSerializer.Deserialize<Dictionary<string, string>>(actual) ?? [];
            return a.Keys.Union(b.Keys)
                .Where(k => a.GetValueOrDefault(k) != b.GetValueOrDefault(k))
                .Select(k => $"{k}: firmado «{a.GetValueOrDefault(k)}» ≠ actual «{b.GetValueOrDefault(k)}»")
                .ToList();
        }
        catch (JsonException)
        {
            return ["El contenido firmado fue manipulado y ya no es un documento válido."];
        }
    }
}
