using Microsoft.EntityFrameworkCore;
using SIGEA.Domain.Entities;

namespace SIGEA.Data;

/// <summary>
/// Contexto de datos (Unidad de Trabajo de Entity Framework Core).
/// Todas las consultas se traducen a SQL parametrizado (protección contra Inyección SQL - OWASP A03).
/// </summary>
public class SigeaDbContext(DbContextOptions<SigeaDbContext> options) : DbContext(options)
{
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<RolPermiso> RolPermisos => Set<RolPermiso>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Participante> Participantes => Set<Participante>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Ponente> Ponentes => Set<Ponente>();
    public DbSet<Evento> Eventos => Set<Evento>();
    public DbSet<EventoImagen> EventoImagenes => Set<EventoImagen>();
    public DbSet<EventoPonente> EventoPonentes => Set<EventoPonente>();
    public DbSet<Inscripcion> Inscripciones => Set<Inscripcion>();
    public DbSet<Certificado> Certificados => Set<Certificado>();
    public DbSet<Encuesta> Encuestas => Set<Encuesta>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ErrorLog> ErrorLogs => Set<ErrorLog>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        mb.Entity<Rol>(e =>
        {
            e.ToTable("Roles");
            e.HasIndex(x => x.Nombre).IsUnique();
            e.HasMany(x => x.Permisos).WithOne(p => p.Rol).HasForeignKey(p => p.RolId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<RolPermiso>(e =>
        {
            e.ToTable("RolPermisos");
            e.HasIndex(x => new { x.RolId, x.Modulo }).IsUnique();
        });

        mb.Entity<Usuario>(e =>
        {
            e.ToTable("Usuarios");
            e.HasIndex(x => x.Correo).IsUnique();
            e.HasOne(x => x.Rol).WithMany(r => r.Usuarios).HasForeignKey(x => x.RolId);
            e.HasOne(x => x.Participante).WithOne(p => p.Usuario).HasForeignKey<Participante>(p => p.UsuarioId);
        });

        mb.Entity<Participante>(e =>
        {
            e.ToTable("Participantes");
            e.HasIndex(x => x.Cedula).IsUnique();
            e.HasIndex(x => x.UsuarioId).IsUnique();
            e.Ignore(x => x.NombreCompleto);
        });

        mb.Entity<Categoria>(e =>
        {
            e.ToTable("Categorias");
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        mb.Entity<Ponente>(e =>
        {
            e.ToTable("Ponentes");
            e.Ignore(x => x.NombreCompleto);
        });

        mb.Entity<Evento>(e =>
        {
            e.ToTable("Eventos", t =>
            {
                t.HasCheckConstraint("CK_Eventos_Fechas", "[FechaFin] >= [FechaInicio]");
                t.HasCheckConstraint("CK_Eventos_Cupo", "[Cupo] > 0");
            });
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasIndex(x => new { x.Estado, x.FechaInicio });
            e.HasOne(x => x.Categoria).WithMany(c => c.Eventos).HasForeignKey(x => x.CategoriaId);
            e.HasMany(x => x.Imagenes).WithOne(i => i.Evento).HasForeignKey(i => i.EventoId).OnDelete(DeleteBehavior.Cascade);
            e.Ignore(x => x.ImagenPrincipal);
        });

        mb.Entity<EventoImagen>().ToTable("EventoImagenes");

        mb.Entity<EventoPonente>(e =>
        {
            e.ToTable("EventoPonentes");
            e.HasKey(x => new { x.EventoId, x.PonenteId });
            e.HasOne(x => x.Evento).WithMany(ev => ev.Ponentes).HasForeignKey(x => x.EventoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Ponente).WithMany(p => p.Eventos).HasForeignKey(x => x.PonenteId);
        });

        mb.Entity<Inscripcion>(e =>
        {
            e.ToTable("Inscripciones");
            e.HasIndex(x => new { x.EventoId, x.ParticipanteId }).IsUnique();
            e.HasIndex(x => x.CodigoQR).IsUnique();
            e.HasOne(x => x.Evento).WithMany(ev => ev.Inscripciones).HasForeignKey(x => x.EventoId);
            e.HasOne(x => x.Participante).WithMany(p => p.Inscripciones).HasForeignKey(x => x.ParticipanteId);
            e.HasOne(x => x.CheckInPor).WithMany().HasForeignKey(x => x.CheckInPorId);
        });

        mb.Entity<Certificado>(e =>
        {
            e.ToTable("Certificados");
            e.HasIndex(x => x.Folio).IsUnique();
            e.HasIndex(x => x.InscripcionId).IsUnique();
            e.HasOne(x => x.Inscripcion).WithOne(i => i.Certificado).HasForeignKey<Certificado>(x => x.InscripcionId);
            e.HasOne(x => x.EmitidoPor).WithMany().HasForeignKey(x => x.EmitidoPorId);
        });

        mb.Entity<Encuesta>(e =>
        {
            e.ToTable("Encuestas", t =>
            {
                t.HasCheckConstraint("CK_Encuestas_Rango",
                    "[CalificacionContenido] BETWEEN 1 AND 5 AND [CalificacionPonentes] BETWEEN 1 AND 5 AND [CalificacionOrganizacion] BETWEEN 1 AND 5");
            });
            e.HasIndex(x => x.InscripcionId).IsUnique();
            e.HasOne(x => x.Inscripcion).WithOne(i => i.Encuesta).HasForeignKey<Encuesta>(x => x.InscripcionId);
            e.Ignore(x => x.Promedio);
        });

        mb.Entity<AuditLog>(e =>
        {
            e.ToTable("AuditLogs");
            e.HasIndex(x => x.Fecha);
            e.HasIndex(x => new { x.Tabla, x.RegistroId });
        });

        mb.Entity<ErrorLog>(e =>
        {
            e.ToTable("ErrorLogs");
            e.HasIndex(x => x.Referencia);
            e.HasIndex(x => x.Fecha);
        });

        // Ninguna relación borra en cascada (los datos históricos no se pierden), excepto las
        // tablas "detalle" que pertenecen totalmente a su padre (permisos, galería, ponentes del evento).
        var detalles = new[] { typeof(RolPermiso), typeof(EventoImagen), typeof(EventoPonente) };
        foreach (var fk in mb.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            if (!(detalles.Contains(fk.DeclaringEntityType.ClrType) && fk.PrincipalEntityType.ClrType != typeof(Ponente)))
                fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
