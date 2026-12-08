/*
  Auditoría de apertura de la app: cuándo ingresó y a qué pantalla.
  Autor: AGROSAVIA · Reguemos | 2026-12-07
*/
USE [dbReguemos];
GO

IF OBJECT_ID(N'dbo.RegutbAuditoriaIngreso', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RegutbAuditoriaIngreso (
        Audi_Id          BIGINT IDENTITY(1,1) NOT NULL,
        Usua_Id          NVARCHAR(450)        NOT NULL,
        Audi_FechaUtc    DATETIME2(7)         NOT NULL CONSTRAINT DF_RegutbAuditoriaIngreso_Fecha DEFAULT (SYSUTCDATETIME()),
        Audi_Ruta        NVARCHAR(200)        NOT NULL,
        Audi_Lat         DECIMAL(9, 6)        NULL,
        Audi_Lng         DECIMAL(9, 6)        NULL,
        Audi_Plataforma  NVARCHAR(32)         NULL,
        CONSTRAINT PK_RegutbAuditoriaIngreso PRIMARY KEY (Audi_Id)
    );
    CREATE INDEX IX_RegutbAuditoriaIngreso_Usua ON dbo.RegutbAuditoriaIngreso (Usua_Id);
    CREATE INDEX IX_RegutbAuditoriaIngreso_Fecha ON dbo.RegutbAuditoriaIngreso (Audi_FechaUtc);
END
GO
