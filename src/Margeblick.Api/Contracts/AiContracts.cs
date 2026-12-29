using System.Text.Json;
using Margeblick.Core.Ai;

namespace Margeblick.Api.Contracts;

/// <summary>JSON-Body für POST /api/ai/receipts/extract.</summary>
public sealed class ExtractReceiptRequest
{
    public JsonElement Text { get; set; }
}

/// <summary>JSON-Body für POST /api/ai/receipts/confirm. Zahlen werden tolerant gelesen (Zahl oder Text mit Komma/Punkt).</summary>
public sealed class ConfirmReceiptRequest
{
    public JsonElement ProjectId { get; set; }

    public JsonElement Employee { get; set; }

    public JsonElement Supplier { get; set; }

    public JsonElement Items { get; set; }
}

/// <summary>Antwort auf die Beleg-Extraktion: geprüfter Entwurf, noch nicht gebucht.</summary>
public sealed record ReceiptExtractionResponse(
    bool Ok,
    ReceiptDraft Draft,
    IReadOnlyList<string> Hints,
    string Provider,
    string Model,
    int DurationMs);

/// <summary>Antwort auf die bestätigte Beleg-Buchung: alle neuen Buchungen und die Baustelle mit frischer Ampel.</summary>
public sealed record ReceiptBookedResponse(IReadOnlyList<EntryResponse> Entries, ProjectResponse Project);

/// <summary>Antwort auf POST /api/projects/{id}/explain. <c>Source</c> ist <c>ai</c> oder <c>fallback</c>.</summary>
public sealed record ExplanationResponse(
    long ProjectId,
    string Explanation,
    string Source,
    string? Reason,
    string Provider,
    string Model,
    int DurationMs,
    ExplanationFacts Facts);
