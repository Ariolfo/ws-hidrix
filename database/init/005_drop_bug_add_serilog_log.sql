/*
  Migra BD existente:
  - Elimina RegutbBug (reemplazada por Serilog → RegutbLog)
  - Crea RegutbLog para Serilog.Sinks.MSSqlServer
*/
USE [dbReguemos];
GO

IF OBJECT_ID(N'dbo.RegutbBug', N'U') IS NOT NULL
BEGIN
    DROP TABLE dbo.RegutbBug;
END
GO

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
