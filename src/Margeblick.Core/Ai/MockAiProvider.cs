namespace Margeblick.Core.Ai;

/// <summary>
/// Deterministischer Mock-Anbieter für Unit-Tests und Offline-Demos (kein Netzwerk, kein Modell).
/// Ohne eigene Antwortfunktion liefert er einen festen Beispiel-Beleg bzw. einen festen Erklärungssatz.
/// </summary>
public sealed class MockAiProvider : IAiProvider
{
    private readonly Func<AiPrompt, string> _responder;

    public MockAiProvider(Func<AiPrompt, string>? responder = null)
    {
        _responder = responder ?? DefaultResponse;
    }

    public string ProviderName => "mock";

    public string ModelName => "mock";

    /// <summary>Fester Beispiel-Beleg für den Offline-Betrieb (frei erfunden, keine echten Daten).</summary>
    public const string DemoReceiptJson = """
        {
          "supplier": "Baumarkt Nord GmbH",
          "date": "2026-03-14",
          "items": [
            { "description": "Kupferrohr 15 mm", "quantity": 10, "unit": "Stk", "unitPrice": 4.90, "lineTotal": 49.00 },
            { "description": "Pressfitting 15 mm", "quantity": 20, "unit": "Stk", "unitPrice": 1.85, "lineTotal": 37.00 },
            { "description": "Dämmung 20 mm", "quantity": 5, "unit": "m", "unitPrice": 3.20, "lineTotal": 16.00 }
          ],
          "totalPrice": 102.00,
          "uncertainties": []
        }
        """;

    public Task<string> CompleteAsync(AiPrompt prompt, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_responder(prompt));
    }

    private static string DefaultResponse(AiPrompt prompt) =>
        prompt.JsonMode ? DemoReceiptJson : "Die Ampel steht auf Gelb, weil die Kostenquote 85,2 % beträgt.";
}
