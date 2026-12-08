/*
  Expande enlaces proyecto–estación físicos (M317) a sensores lógicos (M317-1, M317-2).
  La asignación de proyecto y de agricultor trabaja a nivel de canal Visualiti.
  Autor: AGROSAVIA · Reguemos | 2026-12-08
*/
USE [dbReguemos];
GO

SET NOCOUNT ON;

DECLARE @now DATETIME2(7) = SYSUTCDATETIME();

;WITH Fisicas AS (
    SELECT
        e.Prest_Id,
        e.Proy_Id,
        e.Sens_Nombre,
        e.Prest_Retenido,
        e.Prest_FechaCreacion
    FROM dbo.RegutbProyectoEstacion AS e
    WHERE e.Prest_Activo = 1
      AND CHARINDEX(N'-', e.Sens_Nombre) = 0
      AND LEN(LTRIM(RTRIM(e.Sens_Nombre))) > 0
)
INSERT INTO dbo.RegutbProyectoEstacion (
    Proy_Id,
    Sens_Nombre,
    Prest_Activo,
    Prest_Retenido,
    Prest_FechaCreacion,
    Prest_FechaActualizacion
)
SELECT
    f.Proy_Id,
    f.Sens_Nombre + N'-' + CAST(c.Canal AS NVARCHAR(2)),
    1,
    f.Prest_Retenido,
    f.Prest_FechaCreacion,
    @now
FROM Fisicas AS f
CROSS JOIN (VALUES (1), (2)) AS c(Canal)
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.RegutbProyectoEstacion AS x
    WHERE x.Proy_Id = f.Proy_Id
      AND x.Sens_Nombre = f.Sens_Nombre + N'-' + CAST(c.Canal AS NVARCHAR(2))
);

UPDATE e
SET
    e.Prest_Activo = 0,
    e.Prest_FechaActualizacion = @now
FROM dbo.RegutbProyectoEstacion AS e
WHERE e.Prest_Activo = 1
  AND CHARINDEX(N'-', e.Sens_Nombre) = 0
  AND LEN(LTRIM(RTRIM(e.Sens_Nombre))) > 0
  AND EXISTS (
      SELECT 1
      FROM dbo.RegutbProyectoEstacion AS x
      WHERE x.Proy_Id = e.Proy_Id
        AND x.Prest_Activo = 1
        AND (
            x.Sens_Nombre = e.Sens_Nombre + N'-1'
            OR x.Sens_Nombre = e.Sens_Nombre + N'-2'
        )
  );
GO
