/*
  Lugar de nota evento riego: ciudad del catálogo (reemplaza GPS opcional).
  Autor: AGROSAVIA · Reguemos | 2026-08-24
*/
USE [dbReguemos];
GO

IF COL_LENGTH(N'dbo.RegutbNotaEventoRiego', N'Ciu_Id') IS NULL
BEGIN
    ALTER TABLE dbo.RegutbNotaEventoRiego
        ADD Ciu_Id INT NULL;

    ALTER TABLE dbo.RegutbNotaEventoRiego
        ADD CONSTRAINT FK_RegutbNotaEventoRiego_Ciudad
            FOREIGN KEY (Ciu_Id) REFERENCES dbo.RegutbCiudad (Ciu_Id);
END
GO
