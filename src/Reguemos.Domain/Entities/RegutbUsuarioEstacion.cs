namespace Reguemos.Domain.Entities;

/// <summary>Sensor lógico Visualiti (M###-n) asignado a un agricultor.</summary>
public class RegutbUsuarioEstacion
{
    /// <summary>Identificador interno.</summary>
    public int UsestId { get; set; }

    /// <summary>Id Identity del agricultor.</summary>
    public string UsuaId { get; set; } = string.Empty;

    /// <summary>Serial lógico Visualiti (ej. M333-1).</summary>
    public string SensNombre { get; set; } = string.Empty;

    /// <summary>Cultivo asignado si Visualiti no lo trae.</summary>
    public int? CultId { get; set; }

    /// <summary>Si la asignación está activa.</summary>
    public bool UsestActivo { get; set; } = true;

    /// <summary>Fecha de creación UTC.</summary>
    public DateTime UsestFechaCreacion { get; set; }

    /// <summary>Fecha de actualización UTC.</summary>
    public DateTime UsestFechaActualizacion { get; set; }

    /// <summary>Navegación al cultivo.</summary>
    public RegutbCultivo? Cultivo { get; set; }
}
