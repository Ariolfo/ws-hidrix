using Reguemos.Application.DTOs;

namespace Reguemos.Application.Common.Interfaces;

/// <summary>Sugiere país, departamento y municipio a partir de coordenadas.</summary>
public interface IRegistrationLocationService
{
    /// <summary>Ubica el punto en el catálogo. El municipio solo viene si el nombre coincide.</summary>
    Task<GeoPlaceSuggestionDto> SuggestAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);
}
