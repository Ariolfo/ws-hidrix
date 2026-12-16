namespace Reguemos.Domain.Entities;

/// <summary>
/// Catálogo de departamentos / provincias.
/// </summary>
public class RegutbDepartamento
{
    /// <summary>Identificador del departamento.</summary>
    public int DepoId { get; set; }

    /// <summary>Identificador del país al que pertenece.</summary>
    public int PaisId { get; set; }

    /// <summary>Código textual del departamento.</summary>
    public string DepoCode { get; set; } = string.Empty;

    /// <summary>Nombre del departamento.</summary>
    public string DepoNombre { get; set; } = string.Empty;

    /// <summary>País navegación.</summary>
    public RegutbPais? Pais { get; set; }

    /// <summary>Ciudades del departamento.</summary>
    public ICollection<RegutbCiudad> Ciudades { get; set; } = new List<RegutbCiudad>();
}
