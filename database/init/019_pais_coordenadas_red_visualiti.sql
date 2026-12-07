/*
  País por coordenadas (sin rangos de estación en código)
  y red Visualiti (redVisualiti_id) en HidrtbRed.
  Autor: AGROSAVIA · Reguemos | 2026-12-07
*/
USE [dbReguemos];
GO

IF COL_LENGTH(N'dbo.HidrtbPais', N'Pais_LatMin') IS NULL
    ALTER TABLE dbo.HidrtbPais ADD Pais_LatMin DECIMAL(9, 5) NULL;
IF COL_LENGTH(N'dbo.HidrtbPais', N'Pais_LatMax') IS NULL
    ALTER TABLE dbo.HidrtbPais ADD Pais_LatMax DECIMAL(9, 5) NULL;
IF COL_LENGTH(N'dbo.HidrtbPais', N'Pais_LngMin') IS NULL
    ALTER TABLE dbo.HidrtbPais ADD Pais_LngMin DECIMAL(9, 5) NULL;
IF COL_LENGTH(N'dbo.HidrtbPais', N'Pais_LngMax') IS NULL
    ALTER TABLE dbo.HidrtbPais ADD Pais_LngMax DECIMAL(9, 5) NULL;
IF COL_LENGTH(N'dbo.HidrtbPais', N'Pais_ZonaHoraria') IS NULL
    ALTER TABLE dbo.HidrtbPais ADD Pais_ZonaHoraria NVARCHAR(64) NULL;
GO

/* Rectángulos que no se solapan. El borde sur de Colombia queda en 0.55
   para no llevar Cumbal (~0.9 N) a Ecuador. */
UPDATE dbo.HidrtbPais
SET Pais_LatMin = -5.20000,
    Pais_LatMax = 0.55000,
    Pais_LngMin = -81.50000,
    Pais_LngMax = -75.00000,
    Pais_ZonaHoraria = N'America/Guayaquil'
WHERE Pais_Id = 218;

UPDATE dbo.HidrtbPais
SET Pais_LatMin = 0.55000,
    Pais_LatMax = 12.85000,
    Pais_LngMin = -79.20000,
    Pais_LngMax = -66.70000,
    Pais_ZonaHoraria = N'America/Bogota'
WHERE Pais_Id = 170;

UPDATE dbo.HidrtbPais
SET Pais_LatMin = 12.85000,
    Pais_LatMax = 16.60000,
    Pais_LngMin = -89.60000,
    Pais_LngMax = -83.00000,
    Pais_ZonaHoraria = N'America/Tegucigalpa'
WHERE Pais_Id = 340;
GO

IF COL_LENGTH(N'dbo.HidrtbRed', N'Red_VisualitiId') IS NULL
    ALTER TABLE dbo.HidrtbRed ADD Red_VisualitiId INT NULL;
GO

SET QUOTED_IDENTIFIER ON;
GO
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_HidrtbRed_VisualitiId' AND object_id = OBJECT_ID(N'dbo.HidrtbRed')
)
    CREATE UNIQUE INDEX UX_HidrtbRed_VisualitiId
        ON dbo.HidrtbRed (Red_VisualitiId)
        WHERE Red_VisualitiId IS NOT NULL;
GO
