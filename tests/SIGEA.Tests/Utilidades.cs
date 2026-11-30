using Microsoft.EntityFrameworkCore;
using SIGEA.Business.Servicios;
using SIGEA.Data;
using SIGEA.Domain.Common;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Tests;

/// <summary>Base de datos en memoria y datos mínimos para las pruebas.</summary>
internal static class Utilidades
{
    public static SigeaDbContext CrearDb() =>
        new(new DbContextOptionsBuilder<SigeaDbContext>()
            .UseInMemoryDatabase($"sigea-test-{Guid.NewGuid()}")
            .Options);

    public static Evento CrearEvento(SigeaDbContext db, int cupo, EstadoEvento estado = EstadoEvento.Publicado, DateTime? inicio = null)
    {
        var categoria = new Categoria { Nombre = "Conferencia", Color = "#1A5F7A", Icono = "bi-mic" };
        var ini = inicio ?? DateTime.Now.AddDays(3);
        var ev = new Evento
        {
            Codigo = $"EVT-2026-{Random.Shared.Next(1000, 9999)}",
            Titulo = "Evento de prueba",
            Descripcion = "Descripción de prueba",
            Categoria = categoria,
            Modalidad = Modalidad.Presencial,
            Lugar = "Auditorio",
            FechaInicio = ini,
            FechaFin = ini.AddHours(3),
            Cupo = cupo,
            HorasAcademicas = 4,
            Estado = estado
        };
        db.Eventos.Add(ev);
        db.SaveChanges();
        return ev;
    }

    public static Participante CrearParticipante(SigeaDbContext db, string nombre, string cedula)
    {
        var p = new Participante { UsuarioId = 0, Nombre = nombre, Apellido = "Prueba", Cedula = cedula, Tipo = TipoParticipante.Estudiante };
        db.Participantes.Add(p);
        db.SaveChanges();
        return p;
    }
}

/// <summary>Doble de prueba: la bitácora de negocio no es el objetivo de estas pruebas.</summary>
internal sealed class AuditoriaFalsa : IAuditoriaService
{
    public List<(AccionAuditoria Accion, string Tabla)> Registros { get; } = [];

    public Task RegistrarAsync(AccionAuditoria accion, string tabla, string? registroId, object? detalle = null, int? usuarioId = null, string? usuarioNombre = null)
    {
        Registros.Add((accion, tabla));
        return Task.CompletedTask;
    }

    public Task<Paginado<AuditLog>> ListarAsync(string? tabla, string? accion, string? buscar, DateTime? desde, DateTime? hasta, int pagina) => throw new NotSupportedException();
    public Task<(bool Integra, long? PrimerRegistroAlterado, int Revisados)> VerificarCadenaAsync() => throw new NotSupportedException();
    public Task<List<string>> TablasAsync() => throw new NotSupportedException();
}
