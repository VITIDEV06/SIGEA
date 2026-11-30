using SIGEA.Business.Infraestructura;
using SIGEA.Business.Seguridad;
using SIGEA.Business.Servicios;
using SIGEA.Data;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Tests;

/// <summary>
/// Certificados firmados digitalmente: emisión, verificación pública y detección de alteraciones
/// (modificar la BD después de firmar debe invalidar el certificado).
/// </summary>
public class CertificadoTests : IDisposable
{
    private readonly string _llaves = Path.Combine(Path.GetTempPath(), "sigea-cert-" + Guid.NewGuid());
    private readonly RsaFirmaDigitalService _firma;

    public CertificadoTests() => _firma = new RsaFirmaDigitalService(_llaves);

    private CertificadoService Servicio(SigeaDbContext db) =>
        new(db, _firma, new Sha256IntegridadService(), null!, new AuditoriaFalsa(), new RutasSistema { UrlBase = "https://sigea.test" });

    private static Inscripcion Asistente(SigeaDbContext db, EstadoEvento estadoEvento = EstadoEvento.Finalizado)
    {
        // Usuario emisor (en SQL Server lo garantiza la FK; el Include de una relación requerida lo exige).
        var rol = new Rol { Nombre = "Administrador" };
        db.Usuarios.Add(new Usuario { Id = 1, NombreCompleto = "Admin", Correo = "admin@sigea.test", PasswordHash = "x", Rol = rol });
        var ev = Utilidades.CrearEvento(db, 10, estadoEvento, DateTime.Now.AddDays(-2));
        var p = Utilidades.CrearParticipante(db, "Victoria", "8-888-8888");
        var ins = new Inscripcion { EventoId = ev.Id, ParticipanteId = p.Id, Estado = EstadoInscripcion.Asistio, CodigoQR = "QR1", FechaCheckIn = ev.FechaInicio.AddMinutes(5) };
        db.Inscripciones.Add(ins);
        db.SaveChanges();
        return ins;
    }

    [Fact]
    public async Task Emitir_GeneraFolioFirmaYHuella_YVerificaComoValido()
    {
        using var db = Utilidades.CrearDb();
        var ins = Asistente(db);
        var svc = Servicio(db);

        var r = await svc.EmitirAsync(ins.Id, usuarioId: 1);

        Assert.True(r.Exito, r.Mensaje);
        Assert.Matches(@"^SIGEA-\d{4}-000001$", r.Valor!.Folio);
        Assert.Equal(64, r.Valor.Huella.Length);
        Assert.Equal(EstadoVerificacion.Valido, (await svc.VerificarAsync(r.Valor.Folio)).Estado);
        Assert.Equal("https://sigea.test/verificar/" + r.Valor.Folio, svc.UrlVerificacion(r.Valor.Folio));
    }

    [Fact]
    public async Task Emitir_SoloSiElEventoFinalizoYHuboAsistencia()
    {
        using var db = Utilidades.CrearDb();
        var ins = Asistente(db, EstadoEvento.EnCurso);
        Assert.False((await Servicio(db).EmitirAsync(ins.Id, 1)).Exito);
    }

    [Fact]
    public async Task Verificar_DetectaDatosAlteradosEnLaBaseDeDatos()
    {
        using var db = Utilidades.CrearDb();
        var ins = Asistente(db);
        var svc = Servicio(db);
        var folio = (await svc.EmitirAsync(ins.Id, 1)).Valor!.Folio;

        // Alguien cambia el nombre directamente en la base de datos…
        var p = db.Participantes.Single();
        p.Apellido = "Falsificada";
        await db.SaveChangesAsync();

        var v = await svc.VerificarAsync(folio);
        Assert.Equal(EstadoVerificacion.Alterado, v.Estado);
        Assert.Contains(v.Diferencias, d => d.StartsWith("participante"));
    }

    [Fact]
    public async Task Verificar_DetectaContenidoFirmadoManipulado()
    {
        using var db = Utilidades.CrearDb();
        var ins = Asistente(db);
        var svc = Servicio(db);
        var folio = (await svc.EmitirAsync(ins.Id, 1)).Valor!.Folio;

        // …o modifica el contenido firmado (p. ej. para aumentar las horas académicas).
        var cert = db.Certificados.Single();
        cert.ContenidoFirmado = cert.ContenidoFirmado.Replace("\"horas\":\"4\"", "\"horas\":\"40\"");
        await db.SaveChangesAsync();

        var v = await svc.VerificarAsync(folio);
        Assert.Equal(EstadoVerificacion.Alterado, v.Estado);
        Assert.False(v.FirmaValida);
    }

    [Fact]
    public async Task Revocar_ExigeMotivoYCambiaElEstado()
    {
        using var db = Utilidades.CrearDb();
        var ins = Asistente(db);
        var svc = Servicio(db);
        var cert = (await svc.EmitirAsync(ins.Id, 1)).Valor!;

        Assert.False((await svc.RevocarAsync(cert.Id, "corto")).Exito);
        Assert.True((await svc.RevocarAsync(cert.Id, "Emitido por error administrativo")).Exito);
        Assert.Equal(EstadoVerificacion.Revocado, (await svc.VerificarAsync(cert.Folio)).Estado);
    }

    [Fact]
    public async Task Verificar_FolioInexistente()
    {
        using var db = Utilidades.CrearDb();
        Assert.Equal(EstadoVerificacion.NoEncontrado, (await Servicio(db).VerificarAsync("SIGEA-2026-999999")).Estado);
    }

    public void Dispose()
    {
        _firma.Dispose();
        if (Directory.Exists(_llaves)) Directory.Delete(_llaves, true);
    }
}
