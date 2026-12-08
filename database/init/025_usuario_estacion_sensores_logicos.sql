/*
  Expande asignaciones agricultor–estación físicas (M317) a sensores lógicos (M317-1, M317-2).
  La consulta Visualiti y el mapa tratan M###-n; un físico legado abría ambos canales.
  Autor: AGROSAVIA · Reguemos | 2026-12-08
*/
USE [dbReguemos];
GO

SET NOCOUNT ON;

DECLARE @now DATETIME2(7) = SYSUTCDATETIME();

;WITH Fisicas AS (
    SELECT
        u.Usest_Id,
        u.Usua_Id,
        u.Sens_Nombre,
        u.Cult_Id,
        u.Usest_FechaCreacion
    FROM dbo.RegutbUsuarioEstacion AS u
    WHERE u.Usest_Activo = 1
      AND CHARINDEX(N'-', u.Sens_Nombre) = 0
      AND LEN(LTRIM(RTRIM(u.Sens_Nombre))) > 0
)
INSERT INTO dbo.RegutbUsuarioEstacion (
    Usua_Id,
    Sens_Nombre,
    Cult_Id,
    Usest_Activo,
    Usest_FechaCreacion,
    Usest_FechaActualizacion
)
SELECT
    f.Usua_Id,
    f.Sens_Nombre + N'-' + CAST(c.Canal AS NVARCHAR(2)),
    f.Cult_Id,
    1,
    f.Usest_FechaCreacion,
    @now
FROM Fisicas AS f
CROSS JOIN (VALUES (1), (2)) AS c(Canal)
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.RegutbUsuarioEstacion AS x
    WHERE x.Usua_Id = f.Usua_Id
      AND x.Sens_Nombre = f.Sens_Nombre + N'-' + CAST(c.Canal AS NVARCHAR(2))
);

UPDATE u
SET
    u.Usest_Activo = 0,
    u.Usest_FechaActualizacion = @now
FROM dbo.RegutbUsuarioEstacion AS u
WHERE u.Usest_Activo = 1
  AND CHARINDEX(N'-', u.Sens_Nombre) = 0
  AND LEN(LTRIM(RTRIM(u.Sens_Nombre))) > 0
  AND EXISTS (
      SELECT 1
      FROM dbo.RegutbUsuarioEstacion AS x
      WHERE x.Usua_Id = u.Usua_Id
        AND x.Usest_Activo = 1
        AND (
            x.Sens_Nombre = u.Sens_Nombre + N'-1'
            OR x.Sens_Nombre = u.Sens_Nombre + N'-2'
        )
  );
GO
