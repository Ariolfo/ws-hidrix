/*
  Proyectos y asignaciones de estaciones Visualiti.
  - RegutbProyecto: grupos/proyectos
  - RegutbProyectoEstacion: estación (serial) en un proyecto
  - RegutbUsuarioEstacion: estación (+ cultivo opcional) asignada a agricultor
  Autor: AGROSAVIA · Reguemos | 2026-12-07
*/
USE [dbReguemos];
GO

IF OBJECT_ID(N'dbo.RegutbProyecto', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RegutbProyecto (
        Proy_Id                 INT IDENTITY(1,1) NOT NULL,
        Proy_Nombre             NVARCHAR(120)     NOT NULL,
        Proy_Descripcion        NVARCHAR(500)     NULL,
        Proy_Activo             BIT               NOT NULL CONSTRAINT DF_RegutbProyecto_Activo DEFAULT (1),
        Proy_FechaCreacion      DATETIME2(7)      NOT NULL CONSTRAINT DF_RegutbProyecto_Creacion DEFAULT (SYSUTCDATETIME()),
        Proy_FechaActualizacion DATETIME2(7)      NOT NULL CONSTRAINT DF_RegutbProyecto_Actualizacion DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_RegutbProyecto PRIMARY KEY (Proy_Id),
        CONSTRAINT UQ_RegutbProyecto_Nombre UNIQUE (Proy_Nombre)
    );
END
GO

IF OBJECT_ID(N'dbo.RegutbProyectoEstacion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RegutbProyectoEstacion (
        Prest_Id                 INT IDENTITY(1,1) NOT NULL,
        Proy_Id                  INT               NOT NULL,
        Sens_Nombre              NVARCHAR(50)      NOT NULL,
        Prest_Activo             BIT               NOT NULL CONSTRAINT DF_RegutbProyectoEstacion_Activo DEFAULT (1),
        Prest_FechaCreacion      DATETIME2(7)      NOT NULL CONSTRAINT DF_RegutbProyectoEstacion_Creacion DEFAULT (SYSUTCDATETIME()),
        Prest_FechaActualizacion DATETIME2(7)      NOT NULL CONSTRAINT DF_RegutbProyectoEstacion_Actualizacion DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_RegutbProyectoEstacion PRIMARY KEY (Prest_Id),
        CONSTRAINT UQ_RegutbProyectoEstacion_Proy_Sens UNIQUE (Proy_Id, Sens_Nombre),
        CONSTRAINT FK_RegutbProyectoEstacion_Proy FOREIGN KEY (Proy_Id)
            REFERENCES dbo.RegutbProyecto (Proy_Id)
    );
    CREATE INDEX IX_RegutbProyectoEstacion_Sens ON dbo.RegutbProyectoEstacion (Sens_Nombre);
END
GO

IF OBJECT_ID(N'dbo.RegutbUsuarioEstacion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RegutbUsuarioEstacion (
        Usest_Id                 INT IDENTITY(1,1) NOT NULL,
        Usua_Id                  NVARCHAR(450)     NOT NULL,
        Sens_Nombre              NVARCHAR(50)      NOT NULL,
        Cult_Id                  INT               NULL,
        Usest_Activo             BIT               NOT NULL CONSTRAINT DF_RegutbUsuarioEstacion_Activo DEFAULT (1),
        Usest_FechaCreacion      DATETIME2(7)      NOT NULL CONSTRAINT DF_RegutbUsuarioEstacion_Creacion DEFAULT (SYSUTCDATETIME()),
        Usest_FechaActualizacion DATETIME2(7)      NOT NULL CONSTRAINT DF_RegutbUsuarioEstacion_Actualizacion DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_RegutbUsuarioEstacion PRIMARY KEY (Usest_Id),
        CONSTRAINT UQ_RegutbUsuarioEstacion_Usua_Sens UNIQUE (Usua_Id, Sens_Nombre),
        CONSTRAINT FK_RegutbUsuarioEstacion_Cult FOREIGN KEY (Cult_Id)
            REFERENCES dbo.RegutbCultivo (Cult_Id)
    );
    CREATE INDEX IX_RegutbUsuarioEstacion_Sens ON dbo.RegutbUsuarioEstacion (Sens_Nombre);
    CREATE INDEX IX_RegutbUsuarioEstacion_Usua ON dbo.RegutbUsuarioEstacion (Usua_Id);
END
GO
