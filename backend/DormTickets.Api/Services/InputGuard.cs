using DormTickets.Api.Exceptions;

namespace DormTickets.Api.Services;

/// <summary>Service-level input checks that DataAnnotations cannot express (e.g. whitespace-only text).</summary>
internal static class InputGuard
{
    /// <summary>Trims the text and checks that its trimmed length is within the range; throws BadRequest otherwise.</summary>
    public static string RequireText(string? value, string fieldName, int minLength, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            throw new BadRequestException($"Pole „{fieldName}” nie może być puste ani składać się z samych spacji.");
        if (trimmed.Length < minLength || trimmed.Length > maxLength)
            throw new BadRequestException($"Pole „{fieldName}” musi mieć od {minLength} do {maxLength} znaków.");
        return trimmed;
    }

    /// <summary>Throws BadRequest when the enum value is not one of the defined members.</summary>
    public static void RequireDefined<TEnum>(TEnum value, string fieldName) where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
            throw new BadRequestException($"Niepoprawna wartość pola „{fieldName}”.");
    }
}
