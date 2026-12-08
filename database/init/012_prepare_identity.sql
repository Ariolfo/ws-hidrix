/*
  Prepara la BD existente para ASP.NET Identity (migración EF IdentityMigration).
  - Elimina RegutbUsuario antiguo (BIGINT) incompatible con Identity (NVARCHAR Id).
  - Elimina tablas legacy ya no usadas por el código actual.
  Los usuarios previos deben volver a registrarse (no había hash de contraseña).
  Autor: AGROSAVIA · Reguemos | 2026-08-12
*/
USE [dbReguemos];
GO

/* ---- Tablas legacy fuera del modelo actual ---- */
IF OBJECT_ID(N'dbo.RegutbUsuarioDispositivo', N'U') IS NOT NULL
    DROP TABLE dbo.RegutbUsuarioDispositivo;
GO

IF OBJECT_ID(N'dbo.RegutbDevicePushToken', N'U') IS NOT NULL
    DROP TABLE dbo.RegutbDevicePushToken;
GO

IF OBJECT_ID(N'dbo.RegutbEventoUsuario', N'U') IS NOT NULL
    DROP TABLE dbo.RegutbEventoUsuario;
GO

IF OBJECT_ID(N'dbo.RegutbMetodoCC', N'U') IS NOT NULL
    DROP TABLE dbo.RegutbMetodoCC;
GO

/* ---- Usuario antiguo (solo si aún es BIGINT / sin columnas Identity) ---- */
IF OBJECT_ID(N'dbo.RegutbUsuario', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.RegutbUsuario', N'PasswordHash') IS NULL
BEGIN
    DECLARE @sql NVARCHAR(MAX) = N'';

    SELECT @sql = @sql + N'ALTER TABLE dbo.RegutbUsuario DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';'
    FROM sys.foreign_keys fk
    WHERE fk.parent_object_id = OBJECT_ID(N'dbo.RegutbUsuario');

    SELECT @sql = @sql + N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id))
        + N'.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id))
        + N' DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';'
    FROM sys.foreign_keys fk
    WHERE fk.referenced_object_id = OBJECT_ID(N'dbo.RegutbUsuario');

    IF LEN(@sql) > 0
        EXEC sp_executesql @sql;

    DROP TABLE dbo.RegutbUsuario;
END
GO

/* Identity tables will be created by: dotnet ef database update */
PRINT N'OK: BD lista para IdentityMigration.';
GO
