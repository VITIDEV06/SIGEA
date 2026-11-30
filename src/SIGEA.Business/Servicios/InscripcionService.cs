using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SIGEA.Business.Dtos;
using SIGEA.Business.Validacion;
using SIGEA.Data;
using SIGEA.Data.Repositorios;
using SIGEA.Domain.Common;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Business.Servicios;

public record ResultadoCheckIn(bool Exito, string Mensaje, string Tipo, Inscripcion? Inscripcion);

public interface IInscripcionService
{
    Task<Resultado<Inscripcion>> InscribirAsync(int eventoId, int participanteId, string? ip);
    Task<Resultado> CancelarAsync(int inscripcionId, int? participanteId);
    Task<Paginado<Inscripcion>> ListarPorEventoAsync(int eventoId, string? buscar, EstadoInscripcion? estado, int pagina);
    Task<List<Inscripcion>> MisInscripcionesAsync(int participanteId);
    Task<Inscripcion?> ObtenerAsync(int id, int? participanteId = null);
    Task<Inscripcion?> ObtenerPorEventoYParticipanteAsync(int eventoId, int participanteId);
    Task<ResultadoCheckIn> CheckInAsync(string codigo, int usuarioId);
    Task<Resultado> ResponderEncuestaAsync(EncuestaDto dto, int participanteId);
}

/// <summary>
/// Inscripciones con control de cupo, LISTA DE ESPERA automática (FIFO) y check-in por código QR.
/// </summary>
public class InscripcionService(SigeaDbContext db, IAuditoriaService auditoria) : IInscripcionService
{
    public async Task<Resultado<Inscripcion>> InscribirAsync(int eventoId, int participanteId, string? ip)
    {
        var ev = await db.Eventos.Include(e => e.Inscripciones).FirstOrDefaultAsync(e => e.Id == eventoId);
        if (ev is null) return Resultado<Inscripcion>.Falla("Evento no encontrado.");
        if (ev.Estado is not (EstadoEvento.Publicado or EstadoEvento.EnCurso))
            return Resultado<Inscripcion>.Falla("Este evento no está abierto a inscripciones.");
        if (ev.FechaFin < DateTime.Now) return Resultado<Inscripcion>.Falla("El evento ya terminó.");

        var ocupados = ev.Inscripciones.Count(i => i.Estado is EstadoInscripcion.Confirmada or EstadoInscripcion.Asistio);
        var estado = ocupados < ev.Cupo ? EstadoInscripcion.Confirmada : EstadoInscripcion.ListaEspera;

        var existente = ev.Inscripciones.FirstOrDefault(i => i.ParticipanteId == participanteId);
        if (existente is not null && existente.Estado != EstadoInscripcion.Cancelada)
            return Resultado<Inscripcion>.Falla("Usted ya está inscrito(a) en este evento.");

        // Choque de horario con otra inscripción activa del participante.
        var choque = await db.Inscripciones.Include(i => i.Evento)
            .Where(i => i.ParticipanteId == participanteId && i.EventoId != eventoId && i.Estado == EstadoInscripcion.Confirmada)
            .Where(i => i.Evento!.FechaInicio < ev.FechaFin && ev.FechaInicio < i.Evento.FechaFin)
            .Select(i => i.Evento!.Titulo).FirstOrDefaultAsync();
        if (choque is not null) return Resultado<Inscripcion>.Falla($"Tiene un choque de horario con «{choque}».");

        var ins = existente ?? new Inscripcion { EventoId = eventoId, ParticipanteId = participanteId };
        ins.Estado = estado;
        ins.CodigoQR = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)); // 48 caracteres, no adivinable
        ins.IpRegistro = ip;
        ins.FechaCancelacion = null;
        if (existente is null) db.Inscripciones.Add(ins); else ins.FechaCreacion = DateTime.Now;
        await db.SaveChangesAsync();

        return Resultado<Inscripcion>.Ok(ins, estado == EstadoInscripcion.Confirmada
            ? "¡Inscripción confirmada! Descargue su entrada con código QR."
            : "El cupo está lleno: quedó en LISTA DE ESPERA. Le asignaremos un cupo automáticamente si se libera uno.");
    }

    public async Task<Resultado> CancelarAsync(int inscripcionId, int? participanteId)
    {
        var ins = await db.Inscripciones.Include(i => i.Evento).FirstOrDefaultAsync(i => i.Id == inscripcionId);
        // Un participante solo puede cancelar SUS inscripciones (control de acceso a nivel de objeto - OWASP A01).
        if (ins is null || (participanteId.HasValue && ins.ParticipanteId != participanteId)) return Resultado.Falla("Inscripción no encontrada.");
        if (ins.Estado is not (EstadoInscripcion.Confirmada or EstadoInscripcion.ListaEspera))
            return Resultado.Falla("Esta inscripción ya no se puede cancelar.");
        if (ins.Evento!.Estado is EstadoEvento.Finalizado or EstadoEvento.Cancelado) return Resultado.Falla("El evento ya no admite cambios.");

        var liberaCupo = ins.Estado == EstadoInscripcion.Confirmada;
        ins.Estado = EstadoInscripcion.Cancelada;
        ins.FechaCancelacion = DateTime.Now;

        string mensaje = "Inscripción cancelada.";
        if (liberaCupo)
        {
            var siguiente = await db.Inscripciones.Include(i => i.Participante)
                .Where(i => i.EventoId == ins.EventoId && i.Estado == EstadoInscripcion.ListaEspera)
                .OrderBy(i => i.FechaCreacion).FirstOrDefaultAsync();
            if (siguiente is not null)
            {
                siguiente.Estado = EstadoInscripcion.Confirmada;
                mensaje += $" El cupo fue asignado automáticamente a {siguiente.Participante!.NombreCompleto} (lista de espera).";
            }
        }
        await db.SaveChangesAsync();
        return Resultado.Ok(mensaje);
    }

    public Task<Paginado<Inscripcion>> ListarPorEventoAsync(int eventoId, string? buscar, EstadoInscripcion? estado, int pagina)
    {
        var q = db.Inscripciones.AsNoTracking().Include(i => i.Participante).Include(i => i.Certificado).Include(i => i.Encuesta)
            .Where(i => i.EventoId == eventoId);
        buscar = Sanitizador.Busqueda(buscar);
        if (buscar is not null) q = q.Where(i => i.Participante!.Nombre.Contains(buscar) || i.Participante.Apellido.Contains(buscar) || i.Participante.Cedula.Contains(buscar));
        if (estado.HasValue) q = q.Where(i => i.Estado == estado);
        return q.OrderBy(i => i.Estado).ThenBy(i => i.FechaCreacion).PaginarAsync(pagina, 15);
    }

    public Task<List<Inscripcion>> MisInscripcionesAsync(int participanteId) =>
        db.Inscripciones.AsNoTracking()
            .Include(i => i.Evento).ThenInclude(e => e!.Categoria)
            .Include(i => i.Evento).ThenInclude(e => e!.Imagenes)
            .Include(i => i.Certificado).Include(i => i.Encuesta)
            .Where(i => i.ParticipanteId == participanteId)
            .AsSplitQuery()
            .OrderByDescending(i => i.Evento!.FechaInicio).ToListAsync();

    public Task<Inscripcion?> ObtenerAsync(int id, int? participanteId = null) =>
        db.Inscripciones.AsNoTracking()
            .Include(i => i.Evento).ThenInclude(e => e!.Categoria)
            .Include(i => i.Participante).Include(i => i.Certificado).Include(i => i.Encuesta)
            .FirstOrDefaultAsync(i => i.Id == id && (participanteId == null || i.ParticipanteId == participanteId));

    public Task<Inscripcion?> ObtenerPorEventoYParticipanteAsync(int eventoId, int participanteId) =>
        db.Inscripciones.AsNoTracking().FirstOrDefaultAsync(i => i.EventoId == eventoId && i.ParticipanteId == participanteId);

    public async Task<ResultadoCheckIn> CheckInAsync(string codigo, int usuarioId)
    {
        codigo = new string((codigo ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        // Se acepta tanto el contenido completo del QR como un enlace que lo contenga.
        if (codigo.Length > 48) codigo = codigo[^48..];
        if (codigo.Length != 48) return new(false, "Código inválido.", "danger", null);

        var ins = await db.Inscripciones.Include(i => i.Evento).Include(i => i.Participante)
            .FirstOrDefaultAsync(i => i.CodigoQR == codigo);
        if (ins is null) return new(false, "El código no corresponde a ninguna inscripción.", "danger", null);

        var ev = ins.Evento!;
        if (ev.Estado is not (EstadoEvento.Publicado or EstadoEvento.EnCurso))
            return new(false, $"El evento está en estado {ev.Estado}; no admite check-in.", "danger", ins);
        if (DateTime.Now < ev.FechaInicio.AddHours(-2) || DateTime.Now > ev.FechaFin.AddHours(1))
            return new(false, $"Fuera del horario del evento ({ev.FechaInicio:dd/MM HH:mm} - {ev.FechaFin:HH:mm}).", "warning", ins);

        switch (ins.Estado)
        {
            case EstadoInscripcion.Asistio:
                return new(false, $"Ya registró su asistencia a las {ins.FechaCheckIn:HH:mm}.", "warning", ins);
            case EstadoInscripcion.ListaEspera:
                return new(false, "El participante está en LISTA DE ESPERA, no tiene cupo confirmado.", "warning", ins);
            case EstadoInscripcion.Cancelada or EstadoInscripcion.Ausente:
                return new(false, "La inscripción está cancelada.", "danger", ins);
        }

        ins.Estado = EstadoInscripcion.Asistio;
        ins.FechaCheckIn = DateTime.Now;
        ins.CheckInPorId = usuarioId;
        if (ev.Estado == EstadoEvento.Publicado) ev.Estado = EstadoEvento.EnCurso; // el primer check-in inicia el evento
        await db.SaveChangesAsync();
        await auditoria.RegistrarAsync(AccionAuditoria.CHECKIN, "Inscripciones", ins.Id.ToString(), new { evento = ev.Codigo, participante = ins.Participante!.Cedula });
        return new(true, $"¡Bienvenido(a), {ins.Participante.NombreCompleto}! Asistencia registrada.", "success", ins);
    }

    public async Task<Resultado> ResponderEncuestaAsync(EncuestaDto dto, int participanteId)
    {
        var errores = Validador.ValidarModelo(dto);
        if (errores.Count > 0) return Resultado.Falla(errores.ToArray());
        var ins = await db.Inscripciones.Include(i => i.Encuesta).FirstOrDefaultAsync(i => i.Id == dto.InscripcionId && i.ParticipanteId == participanteId);
        if (ins is null) return Resultado.Falla("Inscripción no encontrada.");
        if (ins.Estado != EstadoInscripcion.Asistio) return Resultado.Falla("Solo puede evaluar eventos a los que asistió.");
        if (ins.Encuesta is not null) return Resultado.Falla("Ya respondió la encuesta de este evento. ¡Gracias!");

        db.Encuestas.Add(new Encuesta
        {
            InscripcionId = ins.Id,
            CalificacionContenido = dto.CalificacionContenido,
            CalificacionPonentes = dto.CalificacionPonentes,
            CalificacionOrganizacion = dto.CalificacionOrganizacion,
            Satisfaccion = dto.Satisfaccion,
            Recomendaria = dto.Recomendaria,
            Comentario = Sanitizador.Multilinea(dto.Comentario, 1000),
            TemaSugerido = Sanitizador.TextoOpcional(dto.TemaSugerido, 200)
        });
        await db.SaveChangesAsync();
        return Resultado.Ok("¡Gracias por su opinión! Nos ayuda a mejorar.");
    }
}
