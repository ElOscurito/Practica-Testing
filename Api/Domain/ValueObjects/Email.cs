using System.Text.RegularExpressions;
using Vogen;

namespace Api.Domain.ValueObjects;

[ValueObject<string>]
public partial class Email
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static Validation Validate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Validation.Invalid("El email no puede estar vacío.");

        if (!EmailRegex.IsMatch(value))
            return Validation.Invalid("El formato del email es inválido.");

        return Validation.Ok;
    }

    // Normalización opcional del valor antes de guardarlo/validarlo
    private static string NormalizeInput(string value) => value.Trim().ToLowerInvariant();
}
