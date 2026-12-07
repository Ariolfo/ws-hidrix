namespace Reguemos.Domain.Entities;

/// <summary>
/// Catálogo de países.
/// </summary>
public class HidrtbPais
{
    /// <summary>Identificador numérico del país.</summary>
    public int PaisId { get; set; }

    /// <summary>Nombre del país.</summary>
    public string PaisNombre { get; set; } = string.Empty;

    /// <summary>Estado del registro (por defecto 2).</summary>
    public int PaisEstado { get; set; } = 2;

    /// <summary>Latitud mínima del rectángulo operativo.</summary>
    public decimal? PaisLatMin { get; set; }

    /// <summary>Latitud máxima del rectángulo operativo.</summary>
    public decimal? PaisLatMax { get; set; }

    /// <summary>Longitud mínima del rectángulo operativo.</summary>
    public decimal? PaisLngMin { get; set; }

    /// <summary>Longitud máxima del rectángulo operativo.</summary>
    public decimal? PaisLngMax { get; set; }

    /// <summary>Zona horaria IANA (America/Bogota, …).</summary>
    public string? PaisZonaHoraria { get; set; }

    /// <summary>Departamentos asociados al país.</summary>
    public ICollection<HidrtbDepartamento> Departamentos { get; set; } = new List<HidrtbDepartamento>();
}
