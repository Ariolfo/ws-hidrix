namespace Reguemos.Application.Services;

/// <summary>País con rectángulo geográfico y zona horaria (HidrtbPais).</summary>
public sealed class CountryArea
{
    /// <summary>Id de país.</summary>
    public int Id { get; init; }

    /// <summary>Nombre.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Zona horaria IANA.</summary>
    public string TimeZoneId { get; init; } = CountryTimeZoneResolver.DefaultTimeZoneId;

    /// <summary>Latitud mínima.</summary>
    public double LatMin { get; init; }

    /// <summary>Latitud máxima.</summary>
    public double LatMax { get; init; }

    /// <summary>Longitud mínima.</summary>
    public double LngMin { get; init; }

    /// <summary>Longitud máxima.</summary>
    public double LngMax { get; init; }
}

/// <summary>Ubica un punto en el rectángulo de país más pequeño que lo contiene.</summary>
public static class CountryAreaMatcher
{
    /// <summary>Devuelve el país del punto, o null si cae fuera de todos los rectángulos.</summary>
    public static CountryArea? Match(double latitude, double longitude, IReadOnlyList<CountryArea> areas)
    {
        CountryArea? best = null;
        var bestArea = double.MaxValue;
        foreach (var area in areas)
        {
            if (latitude < area.LatMin || latitude > area.LatMax
                || longitude < area.LngMin || longitude > area.LngMax)
            {
                continue;
            }

            var size = Math.Abs(area.LatMax - area.LatMin) * Math.Abs(area.LngMax - area.LngMin);
            if (size < bestArea)
            {
                best = area;
                bestArea = size;
            }
        }

        return best;
    }
}
