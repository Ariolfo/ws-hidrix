/*
  Esquema Regutb* — nomenclatura PAUTAS_BD / Guía de Arquitectura AGROSAVIA.
  Geo: País → Departamento → Ciudad (sin FK redundantes).
  Usuario referencia solo Ciudad.
  Autor: AGROSAVIA · Reguemos | 2026-08-07
*/
USE [dbReguemos];
GO

IF OBJECT_ID(N'dbo.RegutbPais', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RegutbPais (
        Pais_Id     INT           NOT NULL,
        Pais_Nombre NVARCHAR(255) NOT NULL,
        Pais_Estado INT           NOT NULL CONSTRAINT DF_RegutbPais_Estado DEFAULT (2),
        CONSTRAINT PK_RegutbPais PRIMARY KEY (Pais_Id)
    );
END
GO

IF OBJECT_ID(N'dbo.RegutbDepartamento', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RegutbDepartamento (
        Depo_Id     INT           NOT NULL,
        Pais_Id     INT           NOT NULL,
        Depo_Code   NVARCHAR(50)  NOT NULL,
        Depo_Nombre NVARCHAR(255) NOT NULL,
        CONSTRAINT PK_RegutbDepartamento PRIMARY KEY (Depo_Id),
        CONSTRAINT FK_RegutbDepartamento_Pais FOREIGN KEY (Pais_Id) REFERENCES dbo.RegutbPais (Pais_Id),
        CONSTRAINT UQ_RegutbDepartamento_Pais_Code UNIQUE (Pais_Id, Depo_Code)
    );
END
GO

IF OBJECT_ID(N'dbo.RegutbCiudad', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RegutbCiudad (
        Ciu_Id     INT           NOT NULL,
        Ciu_Nombre NVARCHAR(255) NOT NULL,
        Depo_Id    INT           NOT NULL,
        Ciu_Cod    NVARCHAR(50)  NOT NULL,
        CONSTRAINT PK_RegutbCiudad PRIMARY KEY (Ciu_Id),
        CONSTRAINT FK_RegutbCiudad_Depo FOREIGN KEY (Depo_Id) REFERENCES dbo.RegutbDepartamento (Depo_Id),
        CONSTRAINT UQ_RegutbCiudad_Depo_Cod UNIQUE (Depo_Id, Ciu_Cod)
    );
END
GO

-- RegutbUsuario is managed by EF Core (ASP.NET Identity / ApplicationUser).
-- It is created by 'dotnet ef database update' with nvarchar(450) PK.

-- Logs Serilog (misma BD; columnas estándar del sink MSSqlServer)
IF OBJECT_ID(N'dbo.RegutbLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RegutbLog (
        Id              INT IDENTITY(1,1) NOT NULL,
        Message         NVARCHAR(MAX) NULL,
        MessageTemplate NVARCHAR(MAX) NULL,
        Level           NVARCHAR(128) NULL,
        TimeStamp       DATETIME NOT NULL,
        Exception       NVARCHAR(MAX) NULL,
        Properties      NVARCHAR(MAX) NULL,
        CONSTRAINT PK_RegutbLog PRIMARY KEY CLUSTERED (Id)
    );
    CREATE INDEX idx_RegutbLog_TimeStamp ON dbo.RegutbLog (TimeStamp);
    CREATE INDEX idx_RegutbLog_Level ON dbo.RegutbLog (Level);
END
GO
