using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Reguemos.Application.Common.Interfaces;
using Reguemos.Application.DTOs;
using Reguemos.Application.Services;
using Reguemos.Infrastructure.Persistence;

namespace Reguemos.Infrastructure.Services;

/// <summary>
/// País por el rectángulo de RegutbPais. Departamento y municipio por el nombre
/// que devuelve el geocodificador inverso, comparado con el catálogo.
/// </summary>
public sealed class RegistrationLocationService : IRegistrationLocationService
{
    private readonly HttpClient _http;
    private readonly ReguemosDbContext _db;
    private readonly IGeoCountryLocator _countries;

    /// <summary>Inicializa el servicio.</summary>
    public RegistrationLocationService(
        HttpClient http,
        ReguemosDbContext db,
        IGeoCountryLocator countries)
    {
        _http = http;
        _db = db;
        _countries = countries;
    }

    /// <inheritdoc />
    public async Task<GeoPlaceSuggestionDto> SuggestAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        var suggestion = new GeoPlaceSuggestionDto();
        var country = await _countries.LocateAsync(latitude, longitude, cancellationToken);
        if (country is null)
        {
            return suggestion;
        }

        suggestion.CountryId = country.Id;
        suggestion.CountryName = country.Name;

        var address = await ReverseAsync(latitude, longitude, cancellationToken);
        if (address is null)
        {
            return suggestion;
        }

        var departments = await _db.Departamentos
            .AsNoTracking()
            .Where(d => d.PaisId == country.Id)
            .Select(d => new NamedRow(d.DepoId, d.DepoNombre, 0))
            .ToListAsync(cancellationToken);
        var department = Match(departments, address.State);
        if (department is not null)
        {
            suggestion.DepartmentId = department.Id;
            suggestion.DepartmentName = department.Name;
        }

        var cityQuery = _db.Ciudades.AsNoTracking().Where(c => c.Departamento!.PaisId == country.Id);
        if (department is not null)
        {
            cityQuery = cityQuery.Where(c => c.DepoId == department.Id);
        }

        var cities = await cityQuery
            .Select(c => new NamedRow(c.CiuId, c.CiuNombre, c.DepoId))
            .ToListAsync(cancellationToken);
        var city = Match(cities, address.CityNames.ToArray());
        if (city is null)
        {
            return suggestion;
        }

        suggestion.CityId = city.Id;
        suggestion.CityName = city.Name;
        if (suggestion.DepartmentId is null)
        {
            var owner = departments.FirstOrDefault(d => d.Id == city.ParentId);
            if (owner is not null)
            {
                suggestion.DepartmentId = owner.Id;
                suggestion.DepartmentName = owner.Name;
            }
        }

        return suggestion;
    }

    private async Task<ReverseAddress?> ReverseAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        var lat = latitude.ToString(CultureInfo.InvariantCulture);
        var lng = longitude.ToString(CultureInfo.InvariantCulture);
        var url = $"https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat={lat}&lon={lng}&accept-language=es";
        using var response = await _http.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var doc = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        if (doc.ValueKind != JsonValueKind.Object
            || !doc.TryGetProperty("address", out var address)
            || address.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new ReverseAddress(
            Read(address, "state"),
            new[]
            {
                Read(address, "city"),
                Read(address, "town"),
                Read(address, "municipality"),
                Read(address, "village"),
                Read(address, "county"),
                Read(address, "city_district"),
            }.Where(v => !string.IsNullOrWhiteSpace(v)).Cast<string>().ToArray());
    }

    private static string? Read(JsonElement address, string name)
    {
        return address.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static NamedRow? Match(IReadOnlyList<NamedRow> rows, params string?[] candidates)
    {
        NamedRow? loose = null;
        var looseLength = 0;
        foreach (var candidate in candidates)
        {
            var key = UserNameSuggester.Fold(candidate);
            if (key.Length < 3)
            {
                continue;
            }

            foreach (var row in rows)
            {
                var name = UserNameSuggester.Fold(row.Name);
                if (name.Length == 0)
                {
                    continue;
                }

                if (name == key)
                {
                    return row;
                }

                var contained = name.Contains(key, StringComparison.Ordinal) || key.Contains(name, StringComparison.Ordinal);
                if (contained && name.Length > looseLength)
                {
                    loose = row;
                    looseLength = name.Length;
                }
            }
        }

        return loose;
    }

    private sealed record NamedRow(int Id, string Name, int ParentId);

    private sealed record ReverseAddress(string? State, IReadOnlyList<string> CityNames);
}
