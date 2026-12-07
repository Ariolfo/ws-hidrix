using Reguemos.Application.Services;

namespace Reguemos.Application.Common.Interfaces;

/// <summary>Resuelve el país de una estación a partir de sus coordenadas.</summary>
public interface IGeoCountryLocator
{
    /// <summary>Rectángulos de país configurados en HidrtbPais.</summary>
    Task<IReadOnlyList<CountryArea>> ListAreasAsync(CancellationToken cancellationToken = default);

    /// <summary>País que contiene el punto, o null.</summary>
    Task<CountryArea?> LocateAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);
}
