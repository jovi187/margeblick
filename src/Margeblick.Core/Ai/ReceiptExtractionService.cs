using System.Diagnostics;

namespace Margeblick.Core.Ai;

/// <summary>Ergebnis der Beleg-Extraktion: entweder ein geprüfter Entwurf oder ein Fehler (Fallback).</summary>
public sealed record ReceiptExtractionResult
{
    public bool Success { get; init; }

    public ReceiptDraft? Draft { get; init; }

    /// <summary>Deterministische Prüfhinweise aus dem Validator (keine KI-Aussagen).</summary>
    public IReadOnlyList<string> Hints { get; init; } = Array.Empty<string>();

    public string? Error { get; init; }

    public string Provider { get; init; } = string.Empty;

    public string Model { get; init; } = string.Empty;

    public int DurationMs { get; init; }
}

/// <summary>
/// Beleg-Extraktor: schickt den Text an den KI-Anbieter, validiert die Antwort strikt und liefert
/// einen Entwurf. Bei ungültiger Antwort, Timeout oder Anbieterfehler gibt es keinen Entwurf,
/// sondern einen Fehler (Fallback). Der Service hat bewusst keinen Zugriff auf die Datenbank.
/// </summary>
public sealed class ReceiptExtractionService
{
    private readonly IAiProvider _provider;

    public ReceiptExtractionService(IAiProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _provider = provider;
    }

    public async Task<ReceiptExtractionResult> ExtractAsync(string? text, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var trimmed = text?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return Failed("Bitte Beleg-Text eingeben.", stopwatch);
        }

        if (trimmed.Length > ReceiptJsonValidator.MaxTextLength)
        {
            return Failed($"Der Beleg-Text darf höchstens {ReceiptJsonValidator.MaxTextLength} Zeichen lang sein.", stopwatch);
        }

        string raw;
        try
        {
            raw = await _provider
                .CompleteAsync(new AiPrompt(AiPrompts.ExtractionSystem, AiPrompts.BuildExtractionUser(trimmed), JsonMode: true), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (AiProviderException ex)
        {
            return Failed(ex.Message, stopwatch);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Failed("Das KI-Modell hat nicht rechtzeitig geantwortet.", stopwatch);
        }

        var parsed = ReceiptJsonValidator.Parse(raw);
        if (!parsed.IsValid)
        {
            return Failed(
                $"Die KI-Antwort war kein gültiger Beleg-Entwurf und wurde verworfen ({parsed.Error}). Es wurde nichts gebucht.",
                stopwatch);
        }

        return new ReceiptExtractionResult
        {
            Success = true,
            Draft = parsed.Draft,
            Hints = ReceiptJsonValidator.BuildHints(parsed.Draft!),
            Provider = _provider.ProviderName,
            Model = _provider.ModelName,
            DurationMs = (int)stopwatch.ElapsedMilliseconds
        };
    }

    private ReceiptExtractionResult Failed(string error, Stopwatch stopwatch) => new()
    {
        Success = false,
        Error = error,
        Provider = _provider.ProviderName,
        Model = _provider.ModelName,
        DurationMs = (int)stopwatch.ElapsedMilliseconds
    };
}
