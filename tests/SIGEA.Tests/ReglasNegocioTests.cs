using Microsoft.EntityFrameworkCore;
using SIGEA.Business.Servicios;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Tests;

/// <summary>Reglas de negocio: máquina de estados del evento, cupos, lista de espera y choque de horario.</summary>
public class ReglasNegocioTests
{
    // ------------------------------------------------------------- Máquina de estados

    [Theory]
    [InlineData(EstadoEvento.Borrador, EstadoEvento.Publicado, true)]
    [InlineData(EstadoEvento.Borrador, EstadoEvento.Finalizado, false)]
    [InlineData(EstadoEvento.Publicado, EstadoEvento.EnCurso, true)]
    [InlineData(EstadoEvento.EnCurso, EstadoEvento.Finalizado, true)]
    [InlineData(EstadoEvento.Finalizado, EstadoEvento.Publicado, false)]
    [InlineData(EstadoEvento.Cancelado, EstadoEvento.Borrador, false)]
    public void Evento_TransicionesPermitidas(EstadoEvento desde, EstadoEvento hacia, bool permitida)
    {
        var svc = new EventoService(null!, null!);
        Assert.Equal(permitida, svc.TransicionesPermitidas(desde).Contains(hacia));
    }

    [Fact]
    public async Task Evento_NoSePublicaSinDosImagenes()
    {
        using var db = Utilidades.CrearDb();
        var ev = Utilidades.CrearEvento(db, 10, EstadoEvento.Borrador);
        var svc = new EventoService(db, null!);

        var r = await svc.CambiarEstadoAsync(ev.Id, EstadoEvento.Publicado, null);
        Assert.False(r.Exito);

        db.EventoImagenes.AddRange(
            new EventoImagen { EventoId = ev.Id, Ruta = "/a.jpg", ThumbRuta = "/a_t.jpg", EsPrincipal = true },
            new EventoImagen { EventoId = ev.Id, Ruta = "/b.jpg", ThumbRuta = "/b_t.jpg" });
        await db.SaveChangesAsync();

        r = await svc.CambiarEstadoAsync(ev.Id, EstadoEvento.Publicado, null);
        Assert.True(r.Exito);
    }

    [Fact]
    public async Task Evento_AlFinalizar_LosQueNoLlegaronQuedanAusentes()
    {
        using var db = Utilidades.CrearDb();
        var ev = Utilidades.CrearEvento(db, 10, EstadoEvento.EnCurso);
        var a = Utilidades.CrearParticipante(db, "Ana", "8-1-1");
        var b = Utilidades.CrearParticipante(db, "Beto", "8-1-2");
        db.Inscripciones.AddRange(
            new Inscripcion { EventoId = ev.Id, ParticipanteId = a.Id, Estado = EstadoInscripcion.Asistio, CodigoQR = "A" },
            new Inscripcion { EventoId = ev.Id, ParticipanteId = b.Id, Estado = EstadoInscripcion.Confirmada, CodigoQR = "B" });
        await db.SaveChangesAsync();

        var r = await new EventoService(db, null!).CambiarEstadoAsync(ev.Id, EstadoEvento.Finalizado, null);

        Assert.True(r.Exito);
        Assert.Equal(EstadoInscripcion.Asistio, db.Inscripciones.Single(i => i.ParticipanteId == a.Id).Estado);
        Assert.Equal(EstadoInscripcion.Ausente, db.Inscripciones.Single(i => i.ParticipanteId == b.Id).Estado);
    }

    // ------------------------------------------------------------- Cupos y lista de espera

    [Fact]
    public async Task Inscripcion_CupoLleno_VaALaListaDeEspera()
    {
        using var db = Utilidades.CrearDb();
        var ev = Utilidades.CrearEvento(db, cupo: 1);
        var p1 = Utilidades.CrearParticipante(db, "Ana", "8-1-1");
        var p2 = Utilidades.CrearParticipante(db, "Beto", "8-1-2");
        var svc = new InscripcionService(db, new AuditoriaFalsa());

        var r1 = await svc.InscribirAsync(ev.Id, p1.Id, "127.0.0.1");
        var r2 = await svc.InscribirAsync(ev.Id, p2.Id, "127.0.0.1");

        Assert.Equal(EstadoInscripcion.Confirmada, r1.Valor!.Estado);
        Assert.Equal(EstadoInscripcion.ListaEspera, r2.Valor!.Estado);
        Assert.Equal(48, r1.Valor.CodigoQR.Length);
        Assert.NotEqual(r1.Valor.CodigoQR, r2.Valor.CodigoQR);
    }

    [Fact]
    public async Task Inscripcion_AlCancelar_SePromueveAlPrimeroDeLaListaDeEspera()
    {
        using var db = Utilidades.CrearDb();
        var ev = Utilidades.CrearEvento(db, cupo: 1);
        var p1 = Utilidades.CrearParticipante(db, "Ana", "8-1-1");
        var p2 = Utilidades.CrearParticipante(db, "Beto", "8-1-2");
        var p3 = Utilidades.CrearParticipante(db, "Carla", "8-1-3");
        var svc = new InscripcionService(db, new AuditoriaFalsa());

        var r1 = await svc.InscribirAsync(ev.Id, p1.Id, null);
        await svc.InscribirAsync(ev.Id, p2.Id, null);
        await Task.Delay(20);
        await svc.InscribirAsync(ev.Id, p3.Id, null);

        var c = await svc.CancelarAsync(r1.Valor!.Id, p1.Id);

        Assert.True(c.Exito);
        var estados = await db.Inscripciones.AsNoTracking().ToDictionaryAsync(i => i.ParticipanteId, i => i.Estado);
        Assert.Equal(EstadoInscripcion.Cancelada, estados[p1.Id]);
        Assert.Equal(EstadoInscripcion.Confirmada, estados[p2.Id]);   // FIFO: el primero en espera obtiene el cupo
        Assert.Equal(EstadoInscripcion.ListaEspera, estados[p3.Id]);
    }

    [Fact]
    public async Task Inscripcion_NoPermiteDuplicados()
    {
        using var db = Utilidades.CrearDb();
        var ev = Utilidades.CrearEvento(db, cupo: 5);
        var p = Utilidades.CrearParticipante(db, "Ana", "8-1-1");
        var svc = new InscripcionService(db, new AuditoriaFalsa());

        Assert.True((await svc.InscribirAsync(ev.Id, p.Id, null)).Exito);
        Assert.False((await svc.InscribirAsync(ev.Id, p.Id, null)).Exito);
    }

    [Fact]
    public async Task Inscripcion_DetectaChoqueDeHorario()
    {
        using var db = Utilidades.CrearDb();
        var inicio = DateTime.Now.AddDays(5);
        var ev1 = Utilidades.CrearEvento(db, 5, inicio: inicio);
        var ev2 = Utilidades.CrearEvento(db, 5, inicio: inicio.AddHours(1)); // se solapa con ev1
        var p = Utilidades.CrearParticipante(db, "Ana", "8-1-1");
        var svc = new InscripcionService(db, new AuditoriaFalsa());

        Assert.True((await svc.InscribirAsync(ev1.Id, p.Id, null)).Exito);
        var r = await svc.InscribirAsync(ev2.Id, p.Id, null);
        Assert.False(r.Exito);
        Assert.Contains("choque", r.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Inscripcion_RechazaEventoEnBorrador()
    {
        using var db = Utilidades.CrearDb();
        var ev = Utilidades.CrearEvento(db, 5, EstadoEvento.Borrador);
        var p = Utilidades.CrearParticipante(db, "Ana", "8-1-1");
        Assert.False((await new InscripcionService(db, new AuditoriaFalsa()).InscribirAsync(ev.Id, p.Id, null)).Exito);
    }

    [Fact]
    public async Task Inscripcion_UnParticipanteNoPuedeCancelarLaDeOtro()
    {
        using var db = Utilidades.CrearDb();
        var ev = Utilidades.CrearEvento(db, 5);
        var duena = Utilidades.CrearParticipante(db, "Ana", "8-1-1");
        var intruso = Utilidades.CrearParticipante(db, "Beto", "8-1-2");
        var svc = new InscripcionService(db, new AuditoriaFalsa());
        var r = await svc.InscribirAsync(ev.Id, duena.Id, null);

        var c = await svc.CancelarAsync(r.Valor!.Id, intruso.Id);   // OWASP A01: control de acceso a nivel de objeto
        Assert.False(c.Exito);
    }

    [Fact]
    public async Task Eventos_del_dia_incluye_el_evento_de_hoy_aunque_haya_mas_de_diez_eventos_futuros()
    {
        using var db = Utilidades.CrearDb();
        for (var d = 1; d <= 12; d++) Utilidades.CrearEvento(db, 10, inicio: DateTime.Today.AddDays(d).AddHours(9));
        var hoy = Utilidades.CrearEvento(db, 10, EstadoEvento.EnCurso, DateTime.Today.AddHours(9));
        Utilidades.CrearEvento(db, 10, EstadoEvento.Borrador, DateTime.Today.AddHours(10));

        var lista = await new EventoService(db, null!).ListarDelDiaAsync(DateTime.Today);

        Assert.Equal([hoy.Id], lista.Select(e => e.Id));
    }
}
