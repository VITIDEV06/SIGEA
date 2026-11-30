using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SIGEA.Business.Infraestructura;
using SIGEA.Business.Servicios;
using SIGEA.Data;
using SIGEA.Domain.Contracts;
using SIGEA.Domain.Entities;
using SIGEA.Domain.Enums;

namespace SIGEA.Business;

/// <summary>
/// Crea la base de datos (si no existe) y carga datos iniciales y de demostración.
/// Credenciales de prueba documentadas en el README.
/// </summary>
public class DbInicializador(
    SigeaDbContext db,
    [FromKeyedServices(CryptoKeys.Password)] ICryptoService passwords,
    IImagenService imagenes,
    ICertificadoService certificados,
    ILogger<DbInicializador> log)
{
    public const string PasswordDemo = "Sigea#2026";

    /// <param name="datosDemo">true: usuarios demo con contraseña conocida y datos ficticios.</param>
    /// <param name="passwordAdminInicial">Solo sin datos demo: contraseña inicial del administrador
    /// (Sigea:AdminPasswordInicial). Si no se indica, se genera una aleatoria y se informa una sola vez en el log.</param>
    public async Task InicializarAsync(bool datosDemo, string? passwordAdminInicial = null)
    {
        if (db.Database.IsRelational())
        {
            await AdoptarBaseExistenteAsync();
            await db.Database.MigrateAsync();          // aplica las migraciones pendientes de EF Core
        }
        else
        {
            await db.Database.EnsureCreatedAsync();    // proveedores en memoria (pruebas)
        }
        if (await db.Roles.AnyAsync()) return;

        log.LogInformation("Base de datos vacía: cargando datos iniciales...");
        var todos = Enum.GetValues<Modulo>();
        var admin = Rol("Administrador", "Control total del sistema.", true, false, todos);
        var organizador = Rol("Organizador", "Gestiona eventos, ponentes, inscripciones, certificados y reportes.", false, false,
            [Modulo.Dashboard, Modulo.Categorias, Modulo.Ponentes, Modulo.Eventos, Modulo.Inscripciones, Modulo.Asistencia, Modulo.Certificados, Modulo.Reportes, Modulo.Participantes]);
        var recepcion = Rol("Recepción", "Registra la asistencia (check-in con QR) el día del evento.", false, false,
            [Modulo.Dashboard, Modulo.Asistencia, Modulo.Inscripciones]);
        var participante = Rol("Participante", "Estudiantes, docentes y público que se inscribe a los eventos.", true, true, []);
        db.Roles.AddRange(admin, organizador, recepcion, participante);

        var hash = passwords.Transformar(PasswordDemo);
        Usuario uAdmin;
        if (datosDemo)
        {
            uAdmin = new Usuario { NombreCompleto = "Administrador General", Correo = "admin@sigea.local", PasswordHash = hash, Rol = admin };
            db.Usuarios.AddRange(uAdmin,
                new Usuario { NombreCompleto = "Laura Organizadora", Correo = "organizador@sigea.local", PasswordHash = hash, Rol = organizador },
                new Usuario { NombreCompleto = "Carlos Recepción", Correo = "recepcion@sigea.local", PasswordHash = hash, Rol = recepcion });
        }
        else
        {
            // Producción: un único administrador, sin la contraseña pública de la demo y con cambio obligatorio.
            var inicial = string.IsNullOrWhiteSpace(passwordAdminInicial) ? GenerarPasswordTemporal() : passwordAdminInicial;
            uAdmin = new Usuario
            {
                NombreCompleto = "Administrador General", Correo = "admin@sigea.local",
                PasswordHash = passwords.Transformar(inicial), Rol = admin, DebeCambiarPassword = true
            };
            db.Usuarios.Add(uAdmin);
            if (string.IsNullOrWhiteSpace(passwordAdminInicial))
                log.LogWarning("Administrador inicial creado: admin@sigea.local / {Password} (temporal: se pedirá cambiarla al ingresar).", inicial);
        }

        var cats = new[]
        {
            Cat("Conferencia", "Exposición magistral de un especialista.", "#156082", "bi-mic"),
            Cat("Taller", "Actividad práctica guiada, con computadora.", "#C8641A", "bi-tools"),
            Cat("Seminario", "Sesiones de estudio y discusión sobre un tema.", "#6F42C1", "bi-journal-bookmark"),
            Cat("Congreso", "Evento de varios días con múltiples ponencias.", "#198754", "bi-people"),
            Cat("Webinar", "Conferencia transmitida en línea.", "#0B7A9E", "bi-camera-video"),
            Cat("Hackatón", "Competencia de desarrollo por equipos.", "#C2255C", "bi-code-slash")
        };
        db.Categorias.AddRange(cats);
        await db.SaveChangesAsync();

        if (datosDemo) await CargarDemoAsync(rolParticipante: participante, cats, uAdmin, hash);
        log.LogInformation("Datos iniciales cargados.");
    }

    /// <summary>
    /// Las bases creadas por versiones anteriores (con EnsureCreated) ya tienen el esquema pero no la tabla
    /// __EFMigrationsHistory. Se registra la migración inicial como aplicada para que Migrate() no intente
    /// recrear las tablas. No modifica datos.
    /// </summary>
    private async Task AdoptarBaseExistenteAsync()
    {
        if (!await db.Database.CanConnectAsync()) return;   // la base no existe: Migrate() la crea
        if ((await db.Database.GetAppliedMigrationsAsync()).Any()) return;

        var tieneEsquema = await db.Database
            .SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'[dbo].[Roles]', N'U') IS NULL THEN 0 ELSE 1 END AS [Value]")
            .SingleAsync() == 1;
        if (!tieneEsquema) return;

        var inicial = db.Database.GetMigrations().First();
        var version = typeof(DbContext).Assembly.GetName().Version?.ToString(3) ?? "10.0.0";
        log.LogWarning("Base de datos creada sin migraciones: se registra {Migracion} como aplicada.", inicial);
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
                CREATE TABLE [__EFMigrationsHistory] ([MigrationId] nvarchar(150) NOT NULL PRIMARY KEY, [ProductVersion] nvarchar(32) NOT NULL);
            INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES ({0}, {1});
            """, inicial, version);
    }

    private static string GenerarPasswordTemporal()
    {
        const string letras = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
        var cuerpo = System.Security.Cryptography.RandomNumberGenerator.GetString(letras, 14);
        return $"{cuerpo}#9a";   // garantiza símbolo, dígito y minúscula para la política de contraseñas
    }

    private async Task CargarDemoAsync(Rol rolParticipante, Categoria[] cats, Usuario admin, string hash)
    {
        var rnd = new Random(2026);
        Categoria C(string n) => cats.First(c => c.Nombre == n);

        var ponentes = new[]
        {
            Pon("Ana", "Castillo", "Ciberseguridad", "Universidad Nexo", "Ingeniera en sistemas, especialista en seguridad de aplicaciones web y pruebas de penetración. Instructora OWASP."),
            Pon("Roberto", "Méndez", "Inteligencia Artificial", "Centro de Innovación Digital", "Doctor en Ciencias de la Computación. Investiga modelos de lenguaje aplicados a la educación."),
            Pon("María José", "Herrera", "Desarrollo Web .NET", "Comunidad .NET Istmo", "Arquitecta de software con 12 años de experiencia en ASP.NET Core y la nube."),
            Pon("Luis", "Batista", "Bases de Datos", "Banco Regional", "DBA certificado en SQL Server. Experto en rendimiento y alta disponibilidad."),
            Pon("Daniela", "Pinzón", "Experiencia de Usuario", "Estudio Creativo Istmo", "Diseñadora UX/UI. Ha liderado proyectos de accesibilidad para el sector público."),
            Pon("Jorge", "Quintero", "Computación en la nube", "Comunidad Cloud Panamá", "Arquitecto de soluciones cloud y promotor de comunidades tecnológicas."),
        };
        db.Ponentes.AddRange(ponentes);

        string[] nombresF = ["María", "Ana", "Sofía", "Valentina", "Isabel", "Gabriela", "Camila", "Daniela", "Lucía", "Paola", "Andrea", "Mariela"];
        string[] nombresM = ["José", "Luis", "Carlos", "Juan", "Miguel", "Andrés", "Diego", "Ricardo", "Fernando", "Eduardo", "Ernesto", "Abdiel"];
        string[] apellidos = ["González", "Rodríguez", "Pérez", "Sánchez", "Castillo", "Herrera", "Vásquez", "Morales", "Batista", "Jaén", "Samaniego", "Saavedra", "Núñez", "Ríos", "Barría", "De León"];
        string[] instituciones = ["Universidad Nexo", "Instituto Politécnico Aurora", "Centro Universitario Galaxia", "Instituto Técnico Superior", "Empresa privada"];

        var participantes = new List<Participante>();
        var demo = new Participante
        {
            Cedula = "8-888-8888", Nombre = "Victoria", Apellido = "Demostración", Sexo = Sexo.Femenino, FechaNacimiento = new DateTime(2003, 5, 14),
            Telefono = "6000-0000", Institucion = "Universidad Nexo", Tipo = TipoParticipante.Estudiante,
            Usuario = new Usuario { NombreCompleto = "Victoria Demostración", Correo = "participante@sigea.local", PasswordHash = hash, Rol = rolParticipante }
        };
        participantes.Add(demo);
        for (var i = 1; i <= 44; i++)
        {
            var mujer = rnd.Next(2) == 0;
            var nombre = mujer ? nombresF[rnd.Next(nombresF.Length)] : nombresM[rnd.Next(nombresM.Length)];
            var apellido = apellidos[rnd.Next(apellidos.Length)];
            var tipo = (TipoParticipante)(rnd.Next(10) switch { < 6 => 1, < 8 => 2, 8 => 3, _ => 4 });
            var edad = tipo == TipoParticipante.Estudiante ? rnd.Next(18, 27) : rnd.Next(25, 60);
            participantes.Add(new Participante
            {
                Cedula = $"{rnd.Next(1, 10)}-{rnd.Next(100, 999)}-{1000 + i}",
                Nombre = nombre, Apellido = apellido, Sexo = mujer ? Sexo.Femenino : Sexo.Masculino,
                FechaNacimiento = DateTime.Today.AddYears(-edad).AddDays(-rnd.Next(365)),
                Telefono = $"6{rnd.Next(100, 999)}-{rnd.Next(1000, 9999)}",
                Institucion = instituciones[rnd.Next(instituciones.Length)], Tipo = tipo,
                Usuario = new Usuario
                {
                    NombreCompleto = $"{nombre} {apellido}", Correo = $"{Quitar(nombre)}.{Quitar(apellido)}{i}@correo.local",
                    PasswordHash = hash, Rol = rolParticipante
                }
            });
        }
        db.Participantes.AddRange(participantes);
        await db.SaveChangesAsync();

        var hoy = DateTime.Today;
        var ahora = DateTime.Now;
        var eventos = new List<Evento>
        {
            Ev(1, "Seguridad en Aplicaciones Web: OWASP Top 10", C("Conferencia"), Modalidad.Presencial, hoy.AddDays(-75).AddHours(9), 3, 4, 60, EstadoEvento.Finalizado, [0]),
            Ev(2, "Taller práctico de ASP.NET Core MVC", C("Taller"), Modalidad.Presencial, hoy.AddDays(-40).AddHours(8), 6, 12, 25, EstadoEvento.Finalizado, [2, 3]),
            Ev(3, "Inteligencia Artificial aplicada a la Educación", C("Webinar"), Modalidad.Virtual, hoy.AddDays(-12).AddHours(18), 2, 2, 100, EstadoEvento.Finalizado, [1]),
            Ev(4, "Congreso Nacional de Ingeniería de Software 2026", C("Congreso"), Modalidad.Hibrido, ahora.AddHours(-1), 6, 16, 80, EstadoEvento.EnCurso, [0, 1, 2, 5]),
            Ev(5, "Diseño de Bases de Datos de Alto Rendimiento", C("Seminario"), Modalidad.Presencial, hoy.AddDays(6).AddHours(14), 4, 8, 40, EstadoEvento.Publicado, [3]),
            Ev(6, "Hackatón Universitaria: Soluciones para la Ciudad", C("Hackatón"), Modalidad.Presencial, hoy.AddDays(15).AddHours(8), 30, 30, 12, EstadoEvento.Publicado, [4, 5]),
            Ev(7, "UX/UI: Diseño Centrado en las Personas", C("Taller"), Modalidad.Hibrido, hoy.AddDays(26).AddHours(9), 4, 6, 35, EstadoEvento.Publicado, [4]),
            Ev(8, "Arquitecturas Cloud Native con Contenedores", C("Conferencia"), Modalidad.Virtual, hoy.AddDays(40).AddHours(19), 2, 2, 150, EstadoEvento.Borrador, [5]),
        };
        foreach (var (e, i) in eventos.Select((e, i) => (e, i)))
        {
            for (var v = 0; v < 2; v++)
            {
                var img = await imagenes.GenerarIlustracionAsync("eventos", e.Categoria!.Color, i + v);
                e.Imagenes.Add(new EventoImagen { Ruta = img.Ruta, ThumbRuta = img.ThumbRuta, Orden = v, EsPrincipal = v == 0 });
            }
        }
        // Los ponentes se asignan por índice.
        for (var i = 0; i < eventos.Count; i++)
            foreach (var p in IndicesPonentes[i]) eventos[i].Ponentes.Add(new EventoPonente { Ponente = ponentes[p], Tema = eventos[i].Titulo });
        db.Eventos.AddRange(eventos);
        await db.SaveChangesAsync();

        // Inscripciones realistas.
        void Inscribir(Evento ev, int cuantos, Func<int, EstadoInscripcion> estado, bool incluirDemo)
        {
            var elegidos = participantes.Skip(1).OrderBy(_ => rnd.Next()).Take(cuantos).ToList();
            if (incluirDemo) elegidos.Insert(0, demo);
            for (var k = 0; k < elegidos.Count; k++)
            {
                var est = estado(k);
                var creada = ev.FechaInicio.AddDays(-rnd.Next(3, 25)).AddMinutes(-rnd.Next(600));
                db.Inscripciones.Add(new Inscripcion
                {
                    Evento = ev, Participante = elegidos[k], Estado = est, FechaCreacion = creada,
                    CodigoQR = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24)),
                    IpRegistro = $"10.0.{rnd.Next(1, 20)}.{rnd.Next(2, 250)}",
                    FechaCheckIn = est == EstadoInscripcion.Asistio ? ev.FechaInicio.AddMinutes(rnd.Next(-25, 20)) : null,
                    CheckInPorId = est == EstadoInscripcion.Asistio ? admin.Id : null
                });
            }
        }
        Inscribir(eventos[0], 34, k => k % 7 == 3 ? EstadoInscripcion.Ausente : EstadoInscripcion.Asistio, true);
        Inscribir(eventos[1], 24, k => k % 6 == 5 ? EstadoInscripcion.Ausente : EstadoInscripcion.Asistio, true);
        Inscribir(eventos[2], 38, k => k % 4 == 1 ? EstadoInscripcion.Ausente : EstadoInscripcion.Asistio, false);
        Inscribir(eventos[3], 30, k => k < 12 ? EstadoInscripcion.Asistio : EstadoInscripcion.Confirmada, true);
        Inscribir(eventos[4], 18, _ => EstadoInscripcion.Confirmada, true);
        Inscribir(eventos[5], 15, k => k < 12 ? EstadoInscripcion.Confirmada : EstadoInscripcion.ListaEspera, false);
        Inscribir(eventos[6], 9, _ => EstadoInscripcion.Confirmada, false);
        await db.SaveChangesAsync();

        // Encuestas de satisfacción de los eventos finalizados.
        string[] comentarios = ["Excelente contenido, muy práctico.", "El ponente domina el tema.", "Me gustaría más tiempo para preguntas.",
                                "Muy bien organizado.", "El aula estaba un poco llena.", "Aprendí muchísimo, gracias.", ""];
        string[] temas = ["Docker y Kubernetes", "Pruebas automatizadas", "Blazor", "Machine Learning con ML.NET", "Power BI", ""];
        var asistentes = await db.Inscripciones.Where(i => i.Estado == EstadoInscripcion.Asistio && i.Evento!.Estado == EstadoEvento.Finalizado).ToListAsync();
        foreach (var ins in asistentes.Where(_ => rnd.Next(10) < 7))
        {
            var baseCal = rnd.Next(10) < 8 ? 4 : 3;
            var c1 = Math.Min(5, baseCal + rnd.Next(2)); var c2 = Math.Min(5, baseCal + rnd.Next(2)); var c3 = Math.Min(5, baseCal - 1 + rnd.Next(3));
            db.Encuestas.Add(new Encuesta
            {
                InscripcionId = ins.Id, CalificacionContenido = c1, CalificacionPonentes = c2, CalificacionOrganizacion = c3,
                Satisfaccion = (NivelSatisfaccion)Math.Clamp((int)Math.Round((c1 + c2 + c3) / 3.0), 1, 5),
                Recomendaria = c1 + c2 + c3 >= 11, Comentario = comentarios[rnd.Next(comentarios.Length)],
                TemaSugerido = temas[rnd.Next(temas.Length)], Fecha = ins.FechaCheckIn!.Value.AddDays(1)
            });
        }
        await db.SaveChangesAsync();

        // Certificados firmados de los eventos finalizados (excepto el más reciente, para demostrar la emisión).
        await certificados.EmitirMasivoAsync(eventos[0].Id, admin.Id);
        await certificados.EmitirMasivoAsync(eventos[1].Id, admin.Id);
    }

    private static readonly int[][] IndicesPonentes = [[0], [2, 3], [1], [0, 1, 2, 5], [3], [4, 5], [4], [5]];

    private static Rol Rol(string nombre, string desc, bool sistema, bool participante, IEnumerable<Modulo> modulos)
    {
        var r = new Rol { Nombre = nombre, Descripcion = desc, EsSistema = sistema, EsParticipante = participante };
        foreach (var m in modulos) r.Permisos.Add(new RolPermiso { Modulo = m });
        return r;
    }

    private static Categoria Cat(string n, string d, string color, string icono) => new() { Nombre = n, Descripcion = d, Color = color, Icono = icono };

    private static Ponente Pon(string n, string a, string esp, string inst, string bio) =>
        new() { Nombre = n, Apellido = a, Especialidad = esp, Institucion = inst, Biografia = bio, Correo = $"{Quitar(n).Replace(" ", "")}.{Quitar(a)}@ponentes.local" };

    private static Evento Ev(int n, string titulo, Categoria cat, Modalidad mod, DateTime inicio, int horasDuracion, int horasAcad, int cupo, EstadoEvento estado, int[] _)
        => new()
        {
            Codigo = $"EVT-{inicio.Year}-{n:0000}", Titulo = titulo, Categoria = cat, CategoriaId = cat.Id, Modalidad = mod,
            Descripcion = $"{titulo}. Evento académico organizado por la Facultad de Ingeniería de Sistemas Computacionales. " +
                          "Dirigido a estudiantes, docentes y profesionales interesados en actualizar sus conocimientos con especialistas del sector. " +
                          "Incluye certificado de participación firmado digitalmente para quienes registren su asistencia.",
            Lugar = mod == Modalidad.Virtual ? null : "Auditorio Central, Edificio 1, Campus Nexo",
            EnlaceVirtual = mod == Modalidad.Presencial ? null : "https://meet.sigea.local/sala-" + n,
            FechaInicio = inicio, FechaFin = inicio.AddHours(horasDuracion), HorasAcademicas = horasAcad, Cupo = cupo, Estado = estado
        };

    private static string Quitar(string s) =>
        new string(s.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark && c != ' ')
            .ToArray()).ToLowerInvariant();
}
