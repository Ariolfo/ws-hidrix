/*
  Proyectos y asignaciones de estaciones Visualiti.
  - HidrtbProyecto: grupos/proyectos
  - HidrtbProyectoEstacion: estación (serial) en un proyecto
  - HidrtbUsuarioEstacion: estación (+ cultivo opcional) asignada a agricultor
  Autor: AGROSAVIA · Reguemos | 2026-12-07
*/
USE [dbReguemos];
GO

IF OBJECT_ID(N'dbo.HidrtbProyecto', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HidrtbProyecto (
        Proy_Id                 INT IDENTITY(1,1) NOT NULL,
        Proy_Nombre             NVARCHAR(120)     NOT NULL,
        Proy_Descripcion        NVARCHAR(500)     NULL,
        Proy_Activo             BIT               NOT NULL CONSTRAINT DF_HidrtbProyecto_Activo DEFAULT (1),
        Proy_FechaCreacion      DATETIME2(7)      NOT NULL CONSTRAINT DF_HidrtbProyecto_Creacion DEFAULT (SYSUTCDATETIME()),
        Proy_FechaActualizacion DATETIME2(7)      NOT NULL CONSTRAINT DF_HidrtbProyecto_Actualizacion DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_HidrtbProyecto PRIMARY KEY (Proy_Id),
        CONSTRAINT UQ_HidrtbProyecto_Nombre UNIQUE (Proy_Nombre)
    );
END
GO

IF OBJECT_ID(N'dbo.HidrtbProyectoEstacion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HidrtbProyectoEstacion (
        Prest_Id                 INT IDENTITY(1,1) NOT NULL,
        Proy_Id                  INT               NOT NULL,
        Sens_Nombre              NVARCHAR(50)      NOT NULL,
        Prest_Activo             BIT               NOT NULL CONSTRAINT DF_HidrtbProyectoEstacion_Activo DEFAULT (1),
        Prest_FechaCreacion      DATETIME2(7)      NOT NULL CONSTRAINT DF_HidrtbProyectoEstacion_Creacion DEFAULT (SYSUTCDATETIME()),
        Prest_FechaActualizacion DATETIME2(7)      NOT NULL CONSTRAINT DF_HidrtbProyectoEstacion_Actualizacion DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_HidrtbProyectoEstacion PRIMARY KEY (Prest_Id),
        CONSTRAINT UQ_HidrtbProyectoEstacion_Proy_Sens UNIQUE (Proy_Id, Sens_Nombre),
        CONSTRAINT FK_HidrtbProyectoEstacion_Proy FOREIGN KEY (Proy_Id)
            REFERENCES dbo.HidrtbProyecto (Proy_Id)
    );
    CREATE INDEX IX_HidrtbProyectoEstacion_Sens ON dbo.HidrtbProyectoEstacion (Sens_Nombre);
END
GO

IF OBJECT_ID(N'dbo.HidrtbUsuarioEstacion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HidrtbUsuarioEstacion (
        Usest_Id                 INT IDENTITY(1,1) NOT NULL,
        Usua_Id                  NVARCHAR(450)     NOT NULL,
        Sens_Nombre              NVARCHAR(50)      NOT NULL,
        Cult_Id                  INT               NULL,
        Usest_Activo             BIT               NOT NULL CONSTRAINT DF_HidrtbUsuarioEstacion_Activo DEFAULT (1),
        Usest_FechaCreacion      DATETIME2(7)      NOT NULL CONSTRAINT DF_HidrtbUsuarioEstacion_Creacion DEFAULT (SYSUTCDATETIME()),
        Usest_FechaActualizacion DATETIME2(7)      NOT NULL CONSTRAINT DF_HidrtbUsuarioEstacion_Actualizacion DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_HidrtbUsuarioEstacion PRIMARY KEY (Usest_Id),
        CONSTRAINT UQ_HidrtbUsuarioEstacion_Usua_Sens UNIQUE (Usua_Id, Sens_Nombre),
        CONSTRAINT FK_HidrtbUsuarioEstacion_Cult FOREIGN KEY (Cult_Id)
            REFERENCES dbo.HidrtbCultivo (Cult_Id)
    );
    CREATE INDEX IX_HidrtbUsuarioEstacion_Sens ON dbo.HidrtbUsuarioEstacion (Sens_Nombre);
    CREATE INDEX IX_HidrtbUsuarioEstacion_Usua ON dbo.HidrtbUsuarioEstacion (Usua_Id);
END
GO
