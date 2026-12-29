namespace Margeblick.Core.Ai;

/// <summary>Eine Position aus einem Beleg-Entwurf. Preise sind netto bzw. wie auf dem Beleg ausgewiesen.</summary>
public sealed record ReceiptItem
{
    public string Description { get; init; } = string.Empty;

    public decimal? Quantity { get; init; }

    public string? Unit { get; init; }

    public decimal? UnitPrice { get; init; }

    public decimal? LineTotal { get; init; }
}

/// <summary>
/// Geprüfter Beleg-Entwurf aus der KI-Extraktion. Wird niemals direkt gespeichert, sondern nur zur
/// Bearbeitung und ausdrücklichen Bestätigung durch den Anwender angezeigt.
/// </summary>
public sealed record ReceiptDraft
{
    public string? Supplier { get; init; }

    /// <summary>Belegdatum im Format <c>YYYY-MM-DD</c> oder null, wenn nicht erkennbar.</summary>
    public string? Date { get; init; }

    public IReadOnlyList<ReceiptItem> Items { get; init; } = Array.Empty<ReceiptItem>();

    public decimal? TotalPrice { get; init; }

    /// <summary>Unklarheiten, die das Modell im Beleg erkannt hat (fehlende Preise, Tippfehler, mehrdeutiges Datum …).</summary>
    public IReadOnlyList<string> Uncertainties { get; init; } = Array.Empty<string>();
}
