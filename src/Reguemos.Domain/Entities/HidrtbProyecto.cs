namespace Reguemos.Domain.Entities;

/// <summary>Proyecto / grupo al que se asignan estaciones Visualiti.</summary>
public class HidrtbProyecto
{
    /// <summary>Identificador interno.</summary>
    public int ProyId { get; set; }

    /// <summary>Nombre único del proyecto.</summary>
    public string ProyNombre { get; set; } = string.Empty;

    /// <summary>Descripción opcional.</summary>
    public string? ProyDescripcion { get; set; }

    /// <summary>Nombre del líder del proyecto.</summary>
    public string? ProyLiderNombre { get; set; }

    /// <summary>Correo del líder del proyecto.</summary>
    public string? ProyLiderCorreo { get; set; }

    /// <summary>País del proyecto.</summary>
    public int? PaisId { get; set; }

    /// <summary>Si el proyecto está activo.</summary>
    public bool ProyActivo { get; set; } = true;

    /// <summary>Fecha de creación UTC.</summary>
    public DateTime ProyFechaCreacion { get; set; }

    /// <summary>Fecha de actualización UTC.</summary>
    public DateTime ProyFechaActualizacion { get; set; }

    /// <summary>Inicio del período de eliminación recuperable (UTC). Null si no está eliminado.</summary>
    public DateTime? ProyFechaEliminacion { get; set; }

    /// <summary>Estaciones asignadas al proyecto.</summary>
    public ICollection<HidrtbProyectoEstacion> Estaciones { get; set; } = new List<HidrtbProyectoEstacion>();

    /// <summary>Navegación al país.</summary>
    public HidrtbPais? Pais { get; set; }
}
