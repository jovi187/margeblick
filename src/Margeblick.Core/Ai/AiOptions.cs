using System.Globalization;

namespace Margeblick.Core.Ai;

/// <summary>
/// Konfiguration des KI-Backends. Ausschließlich lokal und kostenlos:
/// Standard ist Ollama unter <c>http://127.0.0.1:11434</c>, alternativ ein Mock für Tests/Demo.
/// </summary>
public sealed record AiOptions
{
    public const string DefaultProvider = "ollama";
    public const string DefaultModel = "llama3.2:latest";
    public const string DefaultBaseUrl = "http://127.0.0.1:11434";
    public const int DefaultTimeoutSeconds = 180;
    public const int MinTimeoutSeconds = 1;
    public const int MaxTimeoutSeconds = 600;

    public string Provider { get; init; } = DefaultProvider;

    public string Model { get; init; } = DefaultModel;

    public string BaseUrl { get; init; } = DefaultBaseUrl;

    public int TimeoutSeconds { get; init; } = DefaultTimeoutSeconds;

    public bool UseMock => Provider.Equals("mock", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Liest die Einstellungen aus Umgebungsvariablen:
    /// <c>MARGEBLICK_AI_PROVIDER</c> (<c>ollama</c>|<c>mock</c>), <c>MARGEBLICK_AI_MODEL</c>,
    /// <c>OLLAMA_BASE_URL</c>, <c>MARGEBLICK_AI_TIMEOUT_SECONDS</c>. Es werden keine Secrets benötigt.
    /// </summary>
    public static AiOptions FromEnvironment(Func<string, string?>? readVariable = null)
    {
        var read = readVariable ?? Environment.GetEnvironmentVariable;

        var provider = (read("MARGEBLICK_AI_PROVIDER") ?? DefaultProvider).Trim().ToLowerInvariant();
        if (provider.Length == 0)
        {
            provider = DefaultProvider;
        }

        var model = (read("MARGEBLICK_AI_MODEL") ?? DefaultModel).Trim();
        if (model.Length == 0)
        {
            model = DefaultModel;
        }

        var baseUrl = (read("OLLAMA_BASE_URL") ?? DefaultBaseUrl).Trim().TrimEnd('/');
        if (baseUrl.Length == 0)
        {
            baseUrl = DefaultBaseUrl;
        }

        var timeout = DefaultTimeoutSeconds;
        var timeoutRaw = read("MARGEBLICK_AI_TIMEOUT_SECONDS");
        if (int.TryParse(timeoutRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            timeout = Math.Clamp(parsed, MinTimeoutSeconds, MaxTimeoutSeconds);
        }

        return new AiOptions
        {
            Provider = provider,
            Model = model,
            BaseUrl = baseUrl,
            TimeoutSeconds = timeout
        };
    }
}
