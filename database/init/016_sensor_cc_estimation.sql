/*
  CC estimada por sensor (legado RegutbSensor; vigente en RegutbSensorMeta vía 017).
  Autor: AGROSAVIA · Reguemos | 2026-08-31
*/
USE [dbReguemos];
GO

IF OBJECT_ID(N'dbo.RegutbSensor', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.RegutbSensor', N'Sens_CCEstimado') IS NULL
    BEGIN
        ALTER TABLE dbo.RegutbSensor
            ADD Sens_CCEstimado DECIMAL(5, 2) NULL;
    END

    IF COL_LENGTH(N'dbo.RegutbSensor', N'Sens_MetodoCC') IS NULL
    BEGIN
        ALTER TABLE dbo.RegutbSensor
            ADD Sens_MetodoCC NVARCHAR(50) NULL;
    END

    IF COL_LENGTH(N'dbo.RegutbSensor', N'Sens_FechaEstimacionCC') IS NULL
    BEGIN
        ALTER TABLE dbo.RegutbSensor
            ADD Sens_FechaEstimacionCC DATETIME2(7) NULL;
    END
END
GO
