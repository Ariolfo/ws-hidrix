using System.Globalization;
using System.Text;

namespace Reguemos.Application.Services;

/// <summary>
/// Arma el usuario a partir del nombre y la inicial del primer apellido.
/// Ariolfo Camacho queda en ariolfoc. Si ya existe, se agrega 2, 3, …
/// </summary>
public static class UserNameSuggester
{
    /// <summary>Nombre en minúsculas, sin tildes ni espacios, más la inicial del segundo término.</summary>
    public static string FromFullName(string? fullName)
    {
        var parts = (fullName ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return string.Empty;
        }

        var given = Fold(parts[0]);
        if (parts.Length == 1 || given.Length == 0)
        {
            return given;
        }

        var surname = Fold(parts[1]);
        if (surname.Length == 0)
        {
            return given;
        }

        return given + surname[0];
    }

    /// <summary>ariolfoc, y a partir del segundo intento ariolfoc2.</summary>
    public static string WithSuffix(string baseName, int attempt)
    {
        if (attempt <= 1)
        {
            return baseName;
        }

        return baseName + attempt.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Deja solo letras y dígitos en minúscula, sin tildes.</summary>
    public static string Fold(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(char.ToLowerInvariant(ch));
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
