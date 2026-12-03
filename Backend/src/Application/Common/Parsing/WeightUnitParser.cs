using Domain.Shipments.Enums;

namespace Application.Common.Parsing;

/// <summary>
/// Parses the weight-unit text coming from the API.
///
/// <see cref="Enum.TryParse{TEnum}(string, bool, out TEnum)"/> also accepts
/// numeric strings (including undefined values such as <c>"99"</c>), which
/// would silently create a bogus unit. This helper additionally requires the
/// parsed value to be a defined member of the enum, and it rejects blank
/// input, so both validators and handlers share the same rule.
/// </summary>
public static class WeightUnitParser
{
    public static bool TryParse(string? value, out WeightUnit unit)
    {
        unit = default;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        return Enum.TryParse(value, ignoreCase: true, out unit)
               && Enum.IsDefined(unit);
    }
}
