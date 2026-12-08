/*
  Agricultor vinculado a un proyecto (RegutbUsuario.Proy_Id).
  Autor: AGROSAVIA · Reguemos | 2026-12-07
*/
USE [dbReguemos];
GO

IF COL_LENGTH(N'dbo.RegutbUsuario', N'Proy_Id') IS NULL
    ALTER TABLE dbo.RegutbUsuario ADD Proy_Id INT NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RegutbUsuario_Proyecto'
)
    ALTER TABLE dbo.RegutbUsuario
        ADD CONSTRAINT FK_RegutbUsuario_Proyecto
        FOREIGN KEY (Proy_Id) REFERENCES dbo.RegutbProyecto (Proy_Id)
        ON DELETE SET NULL;
GO
