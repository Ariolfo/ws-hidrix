/*
  Normaliza FKs geográficas en BD existente:
  - Ciudad solo → Departamento (quita Pais_Id / Depo_Cod)
  - Usuario solo → Ciudad (Ciu_Id)
  Autor: AGROSAVIA · Reguemos | 2026-08-07
*/
USE [dbReguemos];
GO

/* -------- Ciudad -------- */
IF COL_LENGTH('dbo.RegutbCiudad', 'Pais_Id') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RegutbCiudad_Pais')
        ALTER TABLE dbo.RegutbCiudad DROP CONSTRAINT FK_RegutbCiudad_Pais;

    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_RegutbCiudad_Cod' AND object_id = OBJECT_ID(N'dbo.RegutbCiudad'))
        ALTER TABLE dbo.RegutbCiudad DROP CONSTRAINT UQ_RegutbCiudad_Cod;

    ALTER TABLE dbo.RegutbCiudad DROP COLUMN Pais_Id;
END
GO

IF COL_LENGTH('dbo.RegutbCiudad', 'Depo_Cod') IS NOT NULL
BEGIN
    ALTER TABLE dbo.RegutbCiudad DROP COLUMN Depo_Cod;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_RegutbCiudad_Depo_Cod' AND object_id = OBJECT_ID(N'dbo.RegutbCiudad'))
BEGIN
    ALTER TABLE dbo.RegutbCiudad
        ADD CONSTRAINT UQ_RegutbCiudad_Depo_Cod UNIQUE (Depo_Id, Ciu_Cod);
END
GO

-- RegutbUsuario is managed by EF Core (ASP.NET Identity).
-- No manual schema changes needed here.
GO
