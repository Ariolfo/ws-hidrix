namespace Reguemos.Domain.Entities;

/// <summary>Registro de cada apertura de la app: cuándo entró y a qué pantalla.</summary>
public class RegutbAuditoriaIngreso
{
    /// <summary>Identificador.</summary>
    public long AudiId { get; set; }

    /// <summary>Usuario que abrió la app.</summary>
    public string UsuaId { get; set; } = string.Empty;

    /// <summary>Momento UTC de la apertura.</summary>
    public DateTime AudiFechaUtc { get; set; }

    /// <summary>Pantalla de entrada (por ejemplo /map).</summary>
    public string AudiRuta { get; set; } = string.Empty;

    /// <summary>Latitud del teléfono, si el GPS respondió.</summary>
    public decimal? AudiLat { get; set; }

    /// <summary>Longitud del teléfono, si el GPS respondió.</summary>
    public decimal? AudiLng { get; set; }

    /// <summary>android, ios o web.</summary>
    public string? AudiPlataforma { get; set; }
}
