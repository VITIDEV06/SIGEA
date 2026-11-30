-- =====================================================================
-- SIGEA - Sistema de Gestión de Eventos Académicos y Certificación Digital
-- Script de creación del esquema (generado desde el modelo EF Core: GenerateCreateScript)
-- Motor: SQL Server 2019+ / LocalDB
-- Uso: sqlcmd -S "(localdb)\MSSQLLocalDB" -i SIGEA_Esquema.sql
-- Nota: la aplicación crea la BD y carga los datos demo automáticamente al iniciar.
-- =====================================================================
IF DB_ID(N'SIGEA') IS NULL CREATE DATABASE [SIGEA];
GO
USE [SIGEA];
GO

CREATE TABLE [AuditLogs] (
    [Id] bigint NOT NULL IDENTITY,
    [Tabla] nvarchar(60) NOT NULL,
    [RegistroId] nvarchar(40) NULL,
    [Accion] nvarchar(20) NOT NULL,
    [UsuarioId] int NULL,
    [UsuarioNombre] nvarchar(150) NULL,
    [Fecha] datetime2 NOT NULL,
    [Ip] nvarchar(45) NULL,
    [ValoresAnteriores] nvarchar(max) NULL,
    [ValoresNuevos] nvarchar(max) NULL,
    [HashAnterior] nvarchar(64) NOT NULL,
    [Hash] nvarchar(64) NOT NULL,
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Categorias] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(60) NOT NULL,
    [Descripcion] nvarchar(250) NULL,
    [Color] nvarchar(7) NOT NULL,
    [Icono] nvarchar(40) NOT NULL,
    [Activo] bit NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [CreadoPorId] int NULL,
    [FechaModificacion] datetime2 NULL,
    [ModificadoPorId] int NULL,
    CONSTRAINT [PK_Categorias] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [ErrorLogs] (
    [Id] bigint NOT NULL IDENTITY,
    [Referencia] nvarchar(12) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [Tipo] nvarchar(200) NOT NULL,
    [Mensaje] nvarchar(2000) NOT NULL,
    [StackTrace] nvarchar(max) NULL,
    [Ruta] nvarchar(400) NULL,
    [Metodo] nvarchar(10) NULL,
    [Usuario] nvarchar(150) NULL,
    [Ip] nvarchar(45) NULL,
    CONSTRAINT [PK_ErrorLogs] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Ponentes] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(60) NOT NULL,
    [Apellido] nvarchar(60) NOT NULL,
    [Correo] nvarchar(150) NULL,
    [Especialidad] nvarchar(100) NULL,
    [Institucion] nvarchar(120) NULL,
    [Biografia] nvarchar(1500) NULL,
    [FotoRuta] nvarchar(260) NULL,
    [FotoThumbRuta] nvarchar(260) NULL,
    [Activo] bit NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [CreadoPorId] int NULL,
    [FechaModificacion] datetime2 NULL,
    [ModificadoPorId] int NULL,
    CONSTRAINT [PK_Ponentes] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Roles] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(50) NOT NULL,
    [Descripcion] nvarchar(250) NULL,
    [EsSistema] bit NOT NULL,
    [EsParticipante] bit NOT NULL,
    [Activo] bit NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [CreadoPorId] int NULL,
    [FechaModificacion] datetime2 NULL,
    [ModificadoPorId] int NULL,
    CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Eventos] (
    [Id] int NOT NULL IDENTITY,
    [Codigo] nvarchar(20) NOT NULL,
    [Titulo] nvarchar(150) NOT NULL,
    [Descripcion] nvarchar(4000) NOT NULL,
    [CategoriaId] int NOT NULL,
    [Modalidad] int NOT NULL,
    [Lugar] nvarchar(150) NULL,
    [EnlaceVirtual] nvarchar(300) NULL,
    [FechaInicio] datetime2 NOT NULL,
    [FechaFin] datetime2 NOT NULL,
    [HorasAcademicas] int NOT NULL,
    [Cupo] int NOT NULL,
    [Estado] int NOT NULL,
    [MotivoCancelacion] nvarchar(500) NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [CreadoPorId] int NULL,
    [FechaModificacion] datetime2 NULL,
    [ModificadoPorId] int NULL,
    CONSTRAINT [PK_Eventos] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Eventos_Cupo] CHECK ([Cupo] > 0),
    CONSTRAINT [CK_Eventos_Fechas] CHECK ([FechaFin] >= [FechaInicio]),
    CONSTRAINT [FK_Eventos_Categorias_CategoriaId] FOREIGN KEY ([CategoriaId]) REFERENCES [Categorias] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [RolPermisos] (
    [Id] int NOT NULL IDENTITY,
    [RolId] int NOT NULL,
    [Modulo] int NOT NULL,
    CONSTRAINT [PK_RolPermisos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RolPermisos_Roles_RolId] FOREIGN KEY ([RolId]) REFERENCES [Roles] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [Usuarios] (
    [Id] int NOT NULL IDENTITY,
    [NombreCompleto] nvarchar(120) NOT NULL,
    [Correo] nvarchar(150) NOT NULL,
    [PasswordHash] nvarchar(300) NOT NULL,
    [RolId] int NOT NULL,
    [Activo] bit NOT NULL,
    [IntentosFallidos] int NOT NULL,
    [BloqueadoHasta] datetime2 NULL,
    [UltimoAcceso] datetime2 NULL,
    [DebeCambiarPassword] bit NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [CreadoPorId] int NULL,
    [FechaModificacion] datetime2 NULL,
    [ModificadoPorId] int NULL,
    CONSTRAINT [PK_Usuarios] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Usuarios_Roles_RolId] FOREIGN KEY ([RolId]) REFERENCES [Roles] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [EventoImagenes] (
    [Id] int NOT NULL IDENTITY,
    [EventoId] int NOT NULL,
    [Ruta] nvarchar(260) NOT NULL,
    [ThumbRuta] nvarchar(260) NOT NULL,
    [EsPrincipal] bit NOT NULL,
    [Orden] int NOT NULL,
    CONSTRAINT [PK_EventoImagenes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EventoImagenes_Eventos_EventoId] FOREIGN KEY ([EventoId]) REFERENCES [Eventos] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [EventoPonentes] (
    [EventoId] int NOT NULL,
    [PonenteId] int NOT NULL,
    [Tema] nvarchar(150) NULL,
    CONSTRAINT [PK_EventoPonentes] PRIMARY KEY ([EventoId], [PonenteId]),
    CONSTRAINT [FK_EventoPonentes_Eventos_EventoId] FOREIGN KEY ([EventoId]) REFERENCES [Eventos] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_EventoPonentes_Ponentes_PonenteId] FOREIGN KEY ([PonenteId]) REFERENCES [Ponentes] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Participantes] (
    [Id] int NOT NULL IDENTITY,
    [UsuarioId] int NOT NULL,
    [Cedula] nvarchar(20) NOT NULL,
    [Nombre] nvarchar(60) NOT NULL,
    [Apellido] nvarchar(60) NOT NULL,
    [Sexo] int NOT NULL,
    [FechaNacimiento] datetime2 NULL,
    [Telefono] nvarchar(20) NULL,
    [Institucion] nvarchar(120) NULL,
    [Tipo] int NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [CreadoPorId] int NULL,
    [FechaModificacion] datetime2 NULL,
    [ModificadoPorId] int NULL,
    CONSTRAINT [PK_Participantes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Participantes_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Inscripciones] (
    [Id] int NOT NULL IDENTITY,
    [EventoId] int NOT NULL,
    [ParticipanteId] int NOT NULL,
    [Estado] int NOT NULL,
    [CodigoQR] nvarchar(64) NOT NULL,
    [IpRegistro] nvarchar(45) NULL,
    [FechaCheckIn] datetime2 NULL,
    [CheckInPorId] int NULL,
    [FechaCancelacion] datetime2 NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [CreadoPorId] int NULL,
    [FechaModificacion] datetime2 NULL,
    [ModificadoPorId] int NULL,
    CONSTRAINT [PK_Inscripciones] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Inscripciones_Eventos_EventoId] FOREIGN KEY ([EventoId]) REFERENCES [Eventos] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Inscripciones_Participantes_ParticipanteId] FOREIGN KEY ([ParticipanteId]) REFERENCES [Participantes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Inscripciones_Usuarios_CheckInPorId] FOREIGN KEY ([CheckInPorId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Certificados] (
    [Id] int NOT NULL IDENTITY,
    [InscripcionId] int NOT NULL,
    [Folio] nvarchar(30) NOT NULL,
    [FechaEmision] datetime2 NOT NULL,
    [ContenidoFirmado] nvarchar(max) NOT NULL,
    [Firma] nvarchar(max) NOT NULL,
    [AlgoritmoFirma] nvarchar(40) NOT NULL,
    [Huella] nvarchar(64) NOT NULL,
    [EmitidoPorId] int NOT NULL,
    [Revocado] bit NOT NULL,
    [MotivoRevocacion] nvarchar(300) NULL,
    CONSTRAINT [PK_Certificados] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Certificados_Inscripciones_InscripcionId] FOREIGN KEY ([InscripcionId]) REFERENCES [Inscripciones] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Certificados_Usuarios_EmitidoPorId] FOREIGN KEY ([EmitidoPorId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Encuestas] (
    [Id] int NOT NULL IDENTITY,
    [InscripcionId] int NOT NULL,
    [CalificacionContenido] int NOT NULL,
    [CalificacionPonentes] int NOT NULL,
    [CalificacionOrganizacion] int NOT NULL,
    [Satisfaccion] int NOT NULL,
    [Recomendaria] bit NOT NULL,
    [Comentario] nvarchar(1000) NULL,
    [TemaSugerido] nvarchar(200) NULL,
    [Fecha] datetime2 NOT NULL,
    CONSTRAINT [PK_Encuestas] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Encuestas_Rango] CHECK ([CalificacionContenido] BETWEEN 1 AND 5 AND [CalificacionPonentes] BETWEEN 1 AND 5 AND [CalificacionOrganizacion] BETWEEN 1 AND 5),
    CONSTRAINT [FK_Encuestas_Inscripciones_InscripcionId] FOREIGN KEY ([InscripcionId]) REFERENCES [Inscripciones] ([Id]) ON DELETE NO ACTION
);
GO


CREATE INDEX [IX_AuditLogs_Fecha] ON [AuditLogs] ([Fecha]);
GO


CREATE INDEX [IX_AuditLogs_Tabla_RegistroId] ON [AuditLogs] ([Tabla], [RegistroId]);
GO


CREATE UNIQUE INDEX [IX_Categorias_Nombre] ON [Categorias] ([Nombre]);
GO


CREATE INDEX [IX_Certificados_EmitidoPorId] ON [Certificados] ([EmitidoPorId]);
GO


CREATE UNIQUE INDEX [IX_Certificados_Folio] ON [Certificados] ([Folio]);
GO


CREATE UNIQUE INDEX [IX_Certificados_InscripcionId] ON [Certificados] ([InscripcionId]);
GO


CREATE UNIQUE INDEX [IX_Encuestas_InscripcionId] ON [Encuestas] ([InscripcionId]);
GO


CREATE INDEX [IX_ErrorLogs_Fecha] ON [ErrorLogs] ([Fecha]);
GO


CREATE INDEX [IX_ErrorLogs_Referencia] ON [ErrorLogs] ([Referencia]);
GO


CREATE INDEX [IX_EventoImagenes_EventoId] ON [EventoImagenes] ([EventoId]);
GO


CREATE INDEX [IX_EventoPonentes_PonenteId] ON [EventoPonentes] ([PonenteId]);
GO


CREATE INDEX [IX_Eventos_CategoriaId] ON [Eventos] ([CategoriaId]);
GO


CREATE UNIQUE INDEX [IX_Eventos_Codigo] ON [Eventos] ([Codigo]);
GO


CREATE INDEX [IX_Eventos_Estado_FechaInicio] ON [Eventos] ([Estado], [FechaInicio]);
GO


CREATE INDEX [IX_Inscripciones_CheckInPorId] ON [Inscripciones] ([CheckInPorId]);
GO


CREATE UNIQUE INDEX [IX_Inscripciones_CodigoQR] ON [Inscripciones] ([CodigoQR]);
GO


CREATE UNIQUE INDEX [IX_Inscripciones_EventoId_ParticipanteId] ON [Inscripciones] ([EventoId], [ParticipanteId]);
GO


CREATE INDEX [IX_Inscripciones_ParticipanteId] ON [Inscripciones] ([ParticipanteId]);
GO


CREATE UNIQUE INDEX [IX_Participantes_Cedula] ON [Participantes] ([Cedula]);
GO


CREATE UNIQUE INDEX [IX_Participantes_UsuarioId] ON [Participantes] ([UsuarioId]);
GO


CREATE UNIQUE INDEX [IX_Roles_Nombre] ON [Roles] ([Nombre]);
GO


CREATE UNIQUE INDEX [IX_RolPermisos_RolId_Modulo] ON [RolPermisos] ([RolId], [Modulo]);
GO


CREATE UNIQUE INDEX [IX_Usuarios_Correo] ON [Usuarios] ([Correo]);
GO


CREATE INDEX [IX_Usuarios_RolId] ON [Usuarios] ([RolId]);
GO


