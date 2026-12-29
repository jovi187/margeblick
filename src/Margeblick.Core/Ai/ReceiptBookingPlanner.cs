using Margeblick.Core.Models;
using Margeblick.Core.Validation;

namespace Margeblick.Core.Ai;

/// <summary>Eine vom Anwender bestätigte, bearbeitbare Entwurfszeile. Negative oder leere Beträge werden nicht gebucht.</summary>
public sealed record ReceiptBookingItem(string? Description, decimal? Amount);

/// <summary>Ergebnis der Buchungsplanung: fertige Materialbuchungen oder Feldfehler.</summary>
public sealed record ReceiptBookingPlan
{
    public IReadOnlyList<CostEntry> Entries { get; init; } = Array.Empty<CostEntry>();

    /// <summary>Positionen mit Betrag ≤ 0 (z. B. Rabattzeilen), die nicht als Materialkosten gebucht werden.</summary>
    public IReadOnlyList<string> Skipped { get; init; } = Array.Empty<string>();

    public IReadOnlyDictionary<string, string> Errors { get; init; } = new Dictionary<string, string>();

    public bool IsValid => Errors.Count == 0;
}

/// <summary>
/// Wandelt einen ausdrücklich bestätigten Beleg-Entwurf in Materialbuchungen um.
/// Nutzt dieselbe Validierung (<see cref="EntryValidator"/>) und dasselbe Modell (<see cref="CostEntry"/>) wie normale Buchungen.
/// </summary>
public static class ReceiptBookingPlanner
{
    public const int MaxItems = 50;

    public static ReceiptBookingPlan Plan(
        long projectId,
        string? employee,
        string? supplier,
        IReadOnlyList<ReceiptBookingItem>? items,
        DateTimeOffset createdAt)
    {
        var errors = new Dictionary<string, string>();

        if (projectId <= 0)
        {
            errors["projectId"] = "Baustelle ist erforderlich.";
        }

        if (items is null || items.Count == 0)
        {
            errors["items"] = "Bitte mindestens eine Position angeben.";
            return new ReceiptBookingPlan { Errors = errors };
        }

        if (items.Count > MaxItems)
        {
            errors["items"] = $"Höchstens {MaxItems} Positionen pro Beleg.";
            return new ReceiptBookingPlan { Errors = errors };
        }

        var employeeText = employee?.Trim() ?? string.Empty;
        if (employeeText.Length == 0)
        {
            errors["employee"] = "Mitarbeiter ist erforderlich.";
        }
        else if (employeeText.Length < EntryValidator.EmployeeMinLength)
        {
            errors["employee"] = "Mitarbeitername muss mindestens 2 Zeichen lang sein.";
        }
        else if (employeeText.Length > EntryValidator.EmployeeMaxLength)
        {
            errors["employee"] = "Mitarbeitername darf höchstens 60 Zeichen lang sein.";
        }

        var supplierText = string.IsNullOrWhiteSpace(supplier) ? null : supplier.Trim();
        var entries = new List<CostEntry>();
        var skipped = new List<string>();

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var description = string.IsNullOrWhiteSpace(item.Description) ? "Material" : item.Description.Trim();

            if (item.Amount is null)
            {
                errors.TryAdd($"items[{index}].amount", "Betrag fehlt.");
                continue;
            }

            if (item.Amount.Value <= 0m)
            {
                skipped.Add(description);
                continue;
            }

            var note = BuildNote(supplierText, description);
            var validation = EntryValidator.ValidateMaterialBooking(employeeText, null, item.Amount, note);
            foreach (var (field, message) in validation.Errors)
            {
                var key = field switch
                {
                    "amount" => $"items[{index}].amount",
                    "note" => $"items[{index}].note",
                    _ => field
                };
                errors.TryAdd(key, message);
            }

            if (validation.IsValid)
            {
                entries.Add(CostEntry.CreateMaterial(projectId, employeeText, item.Amount.Value, note, createdAt));
            }
        }

        if (errors.Count == 0 && entries.Count == 0)
        {
            errors["items"] = "Keine buchbare Position vorhanden (alle Beträge sind 0 oder negativ).";
        }

        return new ReceiptBookingPlan
        {
            Entries = entries,
            Skipped = skipped,
            Errors = errors
        };
    }

    /// <summary>Baut die Notiz „Lieferant – Beschreibung“ und kürzt sie auf 140 Zeichen.</summary>
    public static string BuildNote(string? supplier, string description)
    {
        var raw = string.IsNullOrWhiteSpace(supplier) ? description : $"{supplier.Trim()} – {description}";
        raw = string.Join(' ', raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (raw.Length <= EntryValidator.NoteMaxLength)
        {
            return raw;
        }

        return raw[..(EntryValidator.NoteMaxLength - 1)].TrimEnd() + "…";
    }
}
