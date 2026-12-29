using Margeblick.Core.Ai;

namespace Margeblick.Core.Tests.Ai;

/// <summary>Deterministischer KI-Anbieter für Unit-Tests. Zählt Aufrufe und merkt sich den letzten Prompt.</summary>
internal sealed class FakeAiProvider : IAiProvider
{
    private readonly Func<AiPrompt, string> _responder;

    public FakeAiProvider(Func<AiPrompt, string> responder, string providerName = "fake", string modelName = "fake-model")
    {
        _responder = responder;
        ProviderName = providerName;
        ModelName = modelName;
    }

    public string ProviderName { get; }

    public string ModelName { get; }

    public int Calls { get; private set; }

    public AiPrompt? LastPrompt { get; private set; }

    public Task<string> CompleteAsync(AiPrompt prompt, CancellationToken cancellationToken = default)
    {
        Calls++;
        LastPrompt = prompt;
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_responder(prompt));
    }
}

internal static class AiTestJson
{
    /// <summary>Vollständiger, schema-konformer Beleg als JSON-Text.</summary>
    public const string ValidReceipt = """
        {
          "supplier": "Baumarkt Nord GmbH",
          "date": "2026-03-14",
          "items": [
            { "description": "Kupferrohr 15 mm", "quantity": 10, "unit": "Stk", "unitPrice": 4.90, "lineTotal": 49.00 },
            { "description": "Dämmung 20 mm", "quantity": 5, "unit": "m", "unitPrice": 3.20, "lineTotal": 16.00 }
          ],
          "totalPrice": 65.00,
          "uncertainties": []
        }
        """;

    /// <summary>Ersetzt oder entfernt ein Feld im obersten JSON-Objekt (für Schema-Tests).</summary>
    public static string WithoutRootField(string field)
    {
        var lines = ValidReceipt.Split('\n')
            .Where(line => !line.TrimStart().StartsWith($"\"{field}\"", StringComparison.Ordinal))
            .ToArray();
        var json = string.Join('\n', lines);
        // Komma vor der schließenden Klammer bereinigen, falls das letzte Feld entfernt wurde.
        return json.Replace(",\n}", "\n}").Replace(",\r\n}", "\r\n}");
    }
}
