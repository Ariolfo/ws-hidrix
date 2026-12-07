/*
  Proyecto: líder (nombre y correo) y país.
  Autor: AGROSAVIA · Reguemos | 2026-12-07
*/
USE [dbReguemos];
GO

IF COL_LENGTH(N'dbo.HidrtbProyecto', N'Proy_LiderNombre') IS NULL
    ALTER TABLE dbo.HidrtbProyecto ADD Proy_LiderNombre NVARCHAR(150) NULL;
IF COL_LENGTH(N'dbo.HidrtbProyecto', N'Proy_LiderCorreo') IS NULL
    ALTER TABLE dbo.HidrtbProyecto ADD Proy_LiderCorreo NVARCHAR(256) NULL;
IF COL_LENGTH(N'dbo.HidrtbProyecto', N'Pais_Id') IS NULL
    ALTER TABLE dbo.HidrtbProyecto ADD Pais_Id INT NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HidrtbProyecto_Pais'
)
    ALTER TABLE dbo.HidrtbProyecto
        ADD CONSTRAINT FK_HidrtbProyecto_Pais
        FOREIGN KEY (Pais_Id) REFERENCES dbo.HidrtbPais (Pais_Id);
GO
