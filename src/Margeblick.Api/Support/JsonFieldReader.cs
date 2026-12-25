using System.Globalization;
using System.Text.Json;

namespace Margeblick.Api.Support;

/// <summary>
/// Liest JSON-Felder tolerant: Zahlen dürfen als JSON-Zahl oder als Text mit Komma oder Punkt kommen.
/// </summary>
public static class JsonFieldReader
{
    /// <summary>Liest ein Textfeld. Fehlt es oder ist es null, ist das Ergebnis null (Pflichtprüfung folgt im Validator).</summary>
    public static (string? Value, string? Error) ReadString(JsonElement element, string label) =>
        element.ValueKind switch
        {
            JsonValueKind.Undefined or JsonValueKind.Null => (null, null),
            JsonValueKind.String => (element.GetString(), null),
            _ => (null, $"{label} muss ein Text sein.")
        };

    /// <summary>Liest eine Dezimalzahl aus JSON-Zahl oder Text („4500,50“ oder „4500.50“).</summary>
    public static (decimal? Value, string? Error) ReadDecimal(JsonElement element, string label)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Undefined:
            case JsonValueKind.Null:
                return (null, null);
            case JsonValueKind.Number:
                return element.TryGetDecimal(out var number)
                    ? (number, null)
                    : (null, $"{label} ist keine gültige Zahl.");
            case JsonValueKind.String:
                var raw = element.GetString();
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return (null, null);
                }

                return TryParseDecimal(raw, out var parsed)
                    ? (parsed, null)
                    : (null, $"{label} ist keine gültige Zahl.");
            default:
                return (null, $"{label} ist keine gültige Zahl.");
        }
    }

    /// <summary>
    /// Akzeptiert „4500,50“, „4500.50“, „4500“ oder „4.500,50 €“ (Leerzeichen und €-Zeichen werden entfernt).
    /// Ein Punkt plus Komma gleichzeitig (Tausenderpunkt) ist nicht erlaubt.
    /// </summary>
    public static bool TryParseDecimal(string? raw, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var text = raw.Trim().Replace("€", string.Empty).Replace(" ", string.Empty);
        if (text.Contains(','))
        {
            if (text.Contains('.'))
            {
                return false;
            }

            text = text.Replace(',', '.');
        }

        return decimal.TryParse(
            text,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out value);
    }
}
