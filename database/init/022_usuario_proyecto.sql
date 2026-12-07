/*
  Agricultor vinculado a un proyecto (HidrtbUsuario.Proy_Id).
  Autor: AGROSAVIA · Reguemos | 2026-12-07
*/
USE [dbReguemos];
GO

IF COL_LENGTH(N'dbo.HidrtbUsuario', N'Proy_Id') IS NULL
    ALTER TABLE dbo.HidrtbUsuario ADD Proy_Id INT NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HidrtbUsuario_Proyecto'
)
    ALTER TABLE dbo.HidrtbUsuario
        ADD CONSTRAINT FK_HidrtbUsuario_Proyecto
        FOREIGN KEY (Proy_Id) REFERENCES dbo.HidrtbProyecto (Proy_Id)
        ON DELETE SET NULL;
GO
