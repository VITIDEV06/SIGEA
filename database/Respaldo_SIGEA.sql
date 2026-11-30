-- =====================================================================
-- SIGEA - Respaldo y restauración de la base de datos
-- Ejecutar con:  sqlcmd -S "(localdb)\MSSQLLocalDB" -i Respaldo_SIGEA.sql -v Carpeta="C:\Respaldos"
--   (use una carpeta SIN espacios en la ruta; o bien use el botón «Generar respaldo» en Panel > Auditoría > Sistema)
-- =====================================================================

-- 1) RESPALDO COMPLETO (genera SIGEA.bak con compresión de página si el motor lo soporta)
BACKUP DATABASE [SIGEA]
    TO DISK = N'$(Carpeta)\SIGEA.bak'
    WITH FORMAT, INIT, NAME = N'SIGEA - Respaldo completo', STATS = 10;
GO

-- 2) VERIFICAR QUE EL RESPALDO ES LEGIBLE
RESTORE VERIFYONLY FROM DISK = N'$(Carpeta)\SIGEA.bak';
GO

-- 3) RESTAURAR (descomentar para usar en otra máquina)
-- USE master;
-- IF DB_ID(N'SIGEA') IS NOT NULL ALTER DATABASE [SIGEA] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
-- RESTORE FILELISTONLY FROM DISK = N'$(Carpeta)\SIGEA.bak';   -- muestra los nombres lógicos
-- RESTORE DATABASE [SIGEA] FROM DISK = N'$(Carpeta)\SIGEA.bak'
--     WITH REPLACE,
--     MOVE N'SIGEA'     TO N'$(Carpeta)\SIGEA.mdf',
--     MOVE N'SIGEA_log' TO N'$(Carpeta)\SIGEA_log.ldf';
-- ALTER DATABASE [SIGEA] SET MULTI_USER;
-- GO
