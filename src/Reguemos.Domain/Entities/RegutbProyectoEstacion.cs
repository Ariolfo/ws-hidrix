namespace Reguemos.Domain.Entities;

/// <summary>Sensor lógico Visualiti (M###-n) asignado a un proyecto.</summary>
public class RegutbProyectoEstacion
{
    /// <summary>Identificador interno.</summary>
    public int PrestId { get; set; }

    /// <summary>Proyecto.</summary>
    public int ProyId { get; set; }

    /// <summary>Serial lógico Visualiti (ej. M333-1).</summary>
    public string SensNombre { get; set; } = string.Empty;

    /// <summary>Si la asignación está activa.</summary>
    public bool PrestActivo { get; set; } = true;

    /// <summary>Estación guardada porque el proyecto está en eliminación recuperable.</summary>
    public bool PrestRetenido { get; set; }

    /// <summary>Fecha de creación UTC.</summary>
    public DateTime PrestFechaCreacion { get; set; }

    /// <summary>Fecha de actualización UTC.</summary>
    public DateTime PrestFechaActualizacion { get; set; }

    /// <summary>Navegación al proyecto.</summary>
    public RegutbProyecto? Proyecto { get; set; }
}
