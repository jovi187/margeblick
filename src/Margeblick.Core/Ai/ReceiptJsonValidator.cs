using System.Globalization;
using System.Text.Json;

namespace Margeblick.Core.Ai;

/// <summary>Ergebnis der strikten JSON-Prüfung eines Beleg-Entwurfs.</summary>
public sealed record ReceiptParseResult(bool IsValid, ReceiptDraft? Draft, string? Error)
{
    public static ReceiptParseResult Ok(ReceiptDraft draft) => new(true, draft, null);

    public static ReceiptParseResult Fail(string error) => new(false, null, error);
}

/// <summary>
/// Striktes JSON-Schema für Beleg-Entwürfe (ohne externe Bibliothek):
/// <code>
/// { "supplier": string|null, "date": "YYYY-MM-DD"|null,
///   "items": [ { "description": string, "quantity": number|null, "unit": string|null,
///                "unitPrice": number|null, "lineTotal": number|null } ],
///   "totalPrice": number|null, "uncertainties": [string] }
/// </code>
/// Pflichtfelder, unbekannte Felder, falsche Typen, zu viele Nachkommastellen und Werte außerhalb
/// des Bereichs werden abgelehnt. Es werden keine Werte ergänzt oder geschätzt.
/// </summary>
public static class ReceiptJsonValidator
{
    public const int MaxTextLength = 10_000;
    public const int MaxItems = 50;
    public const int MaxUncertainties = 20;
    public const int MaxSupplierLength = 120;
    public const int MaxDescriptionLength = 200;
    public const int MaxUnitLength = 20;
    public const int MaxUncertaintyLength = 200;
    public const decimal MaxAmount = 1_000_000m;

    private static readonly string[] RootKeys = ["supplier", "date", "items", "totalPrice", "uncertainties"];
    private static readonly string[] ItemKeys = ["description", "quantity", "unit", "unitPrice", "lineTotal"];

    /// <summary>Liest die Modellantwort (auch mit Markdown-Zaun) und validiert sie streng gegen das Schema.</summary>
    public static ReceiptParseResult Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return ReceiptParseResult.Fail("Die KI hat keine Antwort geliefert.");
        }

        var json = ExtractJsonObject(raw);
        if (json is null)
        {
            return ReceiptParseResult.Fail("Die Antwort enthielt kein JSON-Objekt.");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                MaxDepth = 8,
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow
            });
        }
        catch (JsonException)
        {
            return ReceiptParseResult.Fail("Die Antwort war kein gültiges JSON.");
        }

        using (document)
        {
            return ReadDraft(document.RootElement);
        }
    }

    /// <summary>
    /// Deterministische Prüfhinweise für den bearbeitbaren Entwurf (fehlende Preise, Summen oder Mengen).
    /// Sie ergänzen den Entwurf nur für die Anzeige und ändern keine Zahlen.
    /// </summary>
    public static IReadOnlyList<string> BuildHints(ReceiptDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var hints = new List<string>();
        if (draft.TotalPrice is null)
        {
            hints.Add("Gesamtpreis fehlt im Beleg – bitte prüfen.");
        }

        foreach (var item in draft.Items)
        {
            if (item.UnitPrice is null && item.LineTotal is null)
            {
                hints.Add($"Position „{item.Description}“: kein Preis erkannt.");
            }
            else if (item.LineTotal is null)
            {
                hints.Add($"Position „{item.Description}“: Positionssumme fehlt.");
            }

            if (item.Quantity is null)
            {
                hints.Add($"Position „{item.Description}“: Menge fehlt.");
            }
        }

        return hints;
    }

    /// <summary>Schneidet ein JSON-Objekt aus der Antwort heraus (entfernt z. B. Code-Zäune oder Vorrede).</summary>
    public static string? ExtractJsonObject(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var text = raw.Trim();
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            return null;
        }

        return text[start..(end + 1)];
    }

    private static ReceiptParseResult ReadDraft(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return ReceiptParseResult.Fail("Das JSON muss ein Objekt sein.");
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in root.EnumerateObject())
        {
            if (!names.Add(property.Name))
            {
                return ReceiptParseResult.Fail($"Feld '{property.Name}' ist doppelt vorhanden.");
            }
        }

        foreach (var key in RootKeys)
        {
            if (!names.Contains(key))
            {
                return ReceiptParseResult.Fail($"Pflichtfeld '{key}' fehlt.");
            }
        }

        foreach (var name in names)
        {
            if (!RootKeys.Contains(name))
            {
                return ReceiptParseResult.Fail($"Unbekanntes Feld '{name}'.");
            }
        }

        var supplier = ReadNullableText(root.GetProperty("supplier"), "supplier", MaxSupplierLength);
        if (supplier.Error is not null)
        {
            return ReceiptParseResult.Fail(supplier.Error);
        }

        var date = ReadDate(root.GetProperty("date"), out var dateError);
        if (dateError is not null)
        {
            return ReceiptParseResult.Fail(dateError);
        }

        var itemsElement = root.GetProperty("items");
        if (itemsElement.ValueKind != JsonValueKind.Array)
        {
            return ReceiptParseResult.Fail("Feld 'items' muss eine Liste sein.");
        }

        var itemCount = itemsElement.GetArrayLength();
        if (itemCount == 0)
        {
            return ReceiptParseResult.Fail("Es wurden keine Positionen erkannt.");
        }

        if (itemCount > MaxItems)
        {
            return ReceiptParseResult.Fail($"Zu viele Positionen (höchstens {MaxItems}).");
        }

        var items = new List<ReceiptItem>(itemCount);
        var index = 0;
        foreach (var element in itemsElement.EnumerateArray())
        {
            var item = ReadItem(element, index);
            if (item.Error is not null)
            {
                return ReceiptParseResult.Fail(item.Error);
            }

            items.Add(item.Item!);
            index++;
        }

        var totalPrice = ReadNullableAmount(root.GetProperty("totalPrice"), "totalPrice", out var totalError);
        if (totalError is not null)
        {
            return ReceiptParseResult.Fail(totalError);
        }

        var uncertaintiesElement = root.GetProperty("uncertainties");
        if (uncertaintiesElement.ValueKind != JsonValueKind.Array)
        {
            return ReceiptParseResult.Fail("Feld 'uncertainties' muss eine Liste sein.");
        }

        if (uncertaintiesElement.GetArrayLength() > MaxUncertainties)
        {
            return ReceiptParseResult.Fail($"Zu viele Unklarheiten (höchstens {MaxUncertainties}).");
        }

        var uncertainties = new List<string>();
        foreach (var element in uncertaintiesElement.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                return ReceiptParseResult.Fail("Jeder Eintrag in 'uncertainties' muss ein Text sein.");
            }

            var value = (element.GetString() ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return ReceiptParseResult.Fail("Einträge in 'uncertainties' dürfen nicht leer sein.");
            }

            if (value.Length > MaxUncertaintyLength)
            {
                return ReceiptParseResult.Fail($"Eintrag in 'uncertainties' ist zu lang (höchstens {MaxUncertaintyLength} Zeichen).");
            }

            uncertainties.Add(value);
        }

        return ReceiptParseResult.Ok(new ReceiptDraft
        {
            Supplier = supplier.Value,
            Date = date,
            Items = items,
            TotalPrice = totalPrice,
            Uncertainties = uncertainties
        });
    }

    private static (ReceiptItem? Item, string? Error) ReadItem(JsonElement element, int index)
    {
        var label = $"items[{index}]";
        if (element.ValueKind != JsonValueKind.Object)
        {
            return (null, $"'{label}' muss ein Objekt sein.");
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!names.Add(property.Name))
            {
                return (null, $"Feld '{label}.{property.Name}' ist doppelt vorhanden.");
            }
        }

        foreach (var key in ItemKeys)
        {
            if (!names.Contains(key))
            {
                return (null, $"Pflichtfeld '{label}.{key}' fehlt.");
            }
        }

        foreach (var name in names)
        {
            if (!ItemKeys.Contains(name))
            {
                return (null, $"Unbekanntes Feld '{label}.{name}'.");
            }
        }

        var descriptionElement = element.GetProperty("description");
        if (descriptionElement.ValueKind != JsonValueKind.String)
        {
            return (null, $"'{label}.description' muss ein Text sein.");
        }

        var description = (descriptionElement.GetString() ?? string.Empty).Trim();
        if (description.Length == 0)
        {
            return (null, $"'{label}.description' darf nicht leer sein.");
        }

        if (description.Length > MaxDescriptionLength)
        {
            return (null, $"'{label}.description' ist zu lang (höchstens {MaxDescriptionLength} Zeichen).");
        }

        var quantity = ReadNullableAmount(element.GetProperty("quantity"), $"{label}.quantity", out var quantityError, maxDecimals: 3, allowNegative: false);
        if (quantityError is not null)
        {
            return (null, quantityError);
        }

        var unit = ReadNullableText(element.GetProperty("unit"), $"{label}.unit", MaxUnitLength);
        if (unit.Error is not null)
        {
            return (null, unit.Error);
        }

        var unitPrice = ReadNullableAmount(element.GetProperty("unitPrice"), $"{label}.unitPrice", out var unitPriceError);
        if (unitPriceError is not null)
        {
            return (null, unitPriceError);
        }

        var lineTotal = ReadNullableAmount(element.GetProperty("lineTotal"), $"{label}.lineTotal", out var lineTotalError);
        if (lineTotalError is not null)
        {
            return (null, lineTotalError);
        }

        return (new ReceiptItem
        {
            Description = description,
            Quantity = quantity,
            Unit = unit.Value,
            UnitPrice = unitPrice,
            LineTotal = lineTotal
        }, null);
    }

    private static (string? Value, string? Error) ReadNullableText(JsonElement element, string field, int maxLength)
    {
        if (element.ValueKind == JsonValueKind.Null)
        {
            return (null, null);
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            return (null, $"Feld '{field}' muss ein Text oder null sein.");
        }

        var value = (element.GetString() ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            return (null, null);
        }

        if (value.Length > maxLength)
        {
            return (null, $"Feld '{field}' ist zu lang (höchstens {maxLength} Zeichen).");
        }

        return (value, null);
    }

    private static decimal? ReadNullableAmount(
        JsonElement element,
        string field,
        out string? error,
        int maxDecimals = 2,
        bool allowNegative = true)
    {
        error = null;

        if (element.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (element.ValueKind != JsonValueKind.Number)
        {
            error = $"Feld '{field}' muss eine Zahl oder null sein.";
            return null;
        }

        if (!element.TryGetDecimal(out var value))
        {
            error = $"Feld '{field}' ist keine gültige Zahl.";
            return null;
        }

        var minimum = allowNegative ? -MaxAmount : 0m;
        if (value < minimum || value > MaxAmount)
        {
            error = $"Feld '{field}' liegt außerhalb des erlaubten Bereichs.";
            return null;
        }

        if (decimal.Round(value, maxDecimals) != value)
        {
            error = $"Feld '{field}' hat zu viele Nachkommastellen (höchstens {maxDecimals}).";
            return null;
        }

        return value;
    }

    private static string? ReadDate(JsonElement element, out string? error)
    {
        error = null;

        if (element.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            error = "Feld 'date' muss ein Text (YYYY-MM-DD) oder null sein.";
            return null;
        }

        var raw = (element.GetString() ?? string.Empty).Trim();
        if (raw.Length == 0)
        {
            return null;
        }

        if (raw.Length != 10
            || !DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            error = "Feld 'date' muss im Format YYYY-MM-DD sein.";
            return null;
        }

        return raw;
    }
}
