/*
  Eliminación recuperable de proyectos (30 días) y retención de estaciones.
  Autor: AGROSAVIA · Reguemos | 2026-12-07
*/
USE [dbReguemos];
GO

IF COL_LENGTH(N'dbo.RegutbProyecto', N'Proy_FechaEliminacion') IS NULL
    ALTER TABLE dbo.RegutbProyecto ADD Proy_FechaEliminacion DATETIME2(7) NULL;
GO

IF COL_LENGTH(N'dbo.RegutbProyectoEstacion', N'Prest_Retenido') IS NULL
    ALTER TABLE dbo.RegutbProyectoEstacion
        ADD Prest_Retenido BIT NOT NULL
            CONSTRAINT DF_RegutbProyectoEstacion_Retenido DEFAULT (0);
GO
