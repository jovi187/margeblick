using System.Net.Http;

namespace Margeblick.Core.Ai;

/// <summary>Erzeugt den konfigurierten KI-Anbieter. Standard ist Ollama, <c>mock</c> ist offline.</summary>
public static class AiProviderFactory
{
    public static IAiProvider Create(AiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.UseMock)
        {
            return new MockAiProvider();
        }

        // Timeout steuert OllamaAiProvider selbst (per CancellationTokenSource), daher unbegrenzt am HttpClient.
        var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        return new OllamaAiProvider(httpClient, options);
    }
}
