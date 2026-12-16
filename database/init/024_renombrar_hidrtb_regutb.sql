/*
  Renombra el prefijo Hidrtb a Regutb en dbReguemos.
  Tablas, llaves, restricciones e índices. No toca dbHidrix.
  Idempotente: si el objeto ya se llama Regutb, no hace nada.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
GO

USE [dbReguemos];
GO

IF OBJECT_ID('tempdb..#ren') IS NOT NULL DROP TABLE #ren;
CREATE TABLE #ren (
    seq int NOT NULL,
    kind nvarchar(20) NOT NULL,
    schema_name sysname NULL,
    parent_name sysname NULL,
    old_name sysname NOT NULL
);

INSERT INTO #ren (seq, kind, schema_name, parent_name, old_name)
SELECT 1, N'table', s.name, NULL, t.name
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE t.name LIKE N'Hidrtb%';

INSERT INTO #ren (seq, kind, schema_name, parent_name, old_name)
SELECT 2, N'constraint', NULL, NULL, o.name
FROM sys.objects o
WHERE o.type IN (N'PK', N'F', N'UQ', N'C', N'D')
  AND o.name LIKE N'%Hidrtb%';

INSERT INTO #ren (seq, kind, schema_name, parent_name, old_name)
SELECT 3, N'index',
       OBJECT_SCHEMA_NAME(i.object_id),
       REPLACE(OBJECT_NAME(i.object_id), N'Hidrtb', N'Regutb'),
       i.name
FROM sys.indexes i
WHERE i.name LIKE N'%Hidrtb%'
  AND i.is_primary_key = 0
  AND i.is_unique_constraint = 0
  AND i.type > 0;

DECLARE @kind nvarchar(20);
DECLARE @schema sysname;
DECLARE @parent sysname;
DECLARE @old sysname;
DECLARE @new sysname;
DECLARE @sql nvarchar(1000);

DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT kind, schema_name, parent_name, old_name
    FROM #ren
    ORDER BY seq, old_name;

OPEN c;
FETCH NEXT FROM c INTO @kind, @schema, @parent, @old;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @new = REPLACE(@old, N'Hidrtb', N'Regutb');

    IF @kind = N'table'
       AND OBJECT_ID(QUOTENAME(@schema) + N'.' + QUOTENAME(@old), N'U') IS NOT NULL
       AND OBJECT_ID(QUOTENAME(@schema) + N'.' + QUOTENAME(@new), N'U') IS NULL
    BEGIN
        SET @sql = N'EXEC sp_rename N''' + QUOTENAME(@schema) + N'.' + QUOTENAME(@old)
            + N''', N''' + @new + N''', N''OBJECT'';';
        EXEC sys.sp_executesql @sql;
    END
    ELSE IF @kind = N'constraint'
       AND OBJECT_ID(@new) IS NULL
       AND (
            OBJECT_ID(@old, N'PK') IS NOT NULL
            OR OBJECT_ID(@old, N'F') IS NOT NULL
            OR OBJECT_ID(@old, N'UQ') IS NOT NULL
            OR OBJECT_ID(@old, N'C') IS NOT NULL
            OR OBJECT_ID(@old, N'D') IS NOT NULL
       )
    BEGIN
        EXEC sp_rename @old, @new, N'OBJECT';
    END
    ELSE IF @kind = N'index'
       AND EXISTS (
            SELECT 1
            FROM sys.indexes i
            WHERE i.object_id = OBJECT_ID(QUOTENAME(@schema) + N'.' + QUOTENAME(@parent))
              AND i.name = @old
       )
    BEGIN
        SET @sql = N'EXEC sp_rename N''' + QUOTENAME(@schema) + N'.' + QUOTENAME(@parent) + N'.' + QUOTENAME(@old)
            + N''', N''' + @new + N''', N''INDEX'';';
        EXEC sys.sp_executesql @sql;
    END

    FETCH NEXT FROM c INTO @kind, @schema, @parent, @old;
END
CLOSE c;
DEALLOCATE c;
DROP TABLE #ren;
GO
