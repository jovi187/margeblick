using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Margeblick.Core.Ai;

/// <summary>
/// Spricht ein lokales Ollama-Modell über <c>POST {BaseUrl}/api/chat</c> an (kein API-Key, keine Cloud).
/// Timeout und Fehler werden in <see cref="AiProviderException"/> mit klarer Meldung übersetzt.
/// </summary>
public sealed class OllamaAiProvider : IAiProvider
{
    private readonly HttpClient _httpClient;
    private readonly Uri _chatUri;
    private readonly int _timeoutSeconds;

    public OllamaAiProvider(HttpClient httpClient, AiOptions options)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);

        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("OLLAMA_BASE_URL muss eine absolute http(s)-Adresse sein (z. B. http://127.0.0.1:11434).", nameof(options));
        }

        _httpClient = httpClient;
        _chatUri = new Uri(options.BaseUrl.TrimEnd('/') + "/api/chat", UriKind.Absolute);
        ModelName = options.Model;
        _timeoutSeconds = options.TimeoutSeconds;
    }

    public string ProviderName => "ollama";

    public string ModelName { get; }

    public async Task<string> CompleteAsync(AiPrompt prompt, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(prompt);

        var payload = new Dictionary<string, object?>
        {
            ["model"] = ModelName,
            ["stream"] = false,
            ["messages"] = new object[]
            {
                new { role = "system", content = prompt.SystemPrompt },
                new { role = "user", content = prompt.UserPrompt }
            },
            ["options"] = new { temperature = 0, num_ctx = 8192 }
        };
        if (prompt.JsonMode)
        {
            payload["format"] = "json";
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(_timeoutSeconds));

        try
        {
            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(_chatUri, content, timeoutCts.Token).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(timeoutCts.Token).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw new AiProviderException(
                    $"Das lokale KI-Modell antwortet mit HTTP {(int)response.StatusCode}. Läuft Ollama und ist das Modell „{ModelName}“ installiert?");
            }

            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("message", out var message)
                && message.ValueKind == JsonValueKind.Object
                && message.TryGetProperty("content", out var contentElement)
                && contentElement.ValueKind == JsonValueKind.String)
            {
                return contentElement.GetString() ?? string.Empty;
            }

            throw new AiProviderException("Die Antwort des KI-Modells hatte ein unerwartetes Format.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AiProviderException(
                $"Das KI-Modell hat innerhalb von {_timeoutSeconds} Sekunden nicht geantwortet. Auf CPU kann ein kleineres Modell schneller sein.");
        }
        catch (HttpRequestException ex)
        {
            throw new AiProviderException(
                $"Das lokale KI-Modell ist nicht erreichbar ({_chatUri.Host}:{_chatUri.Port}). Läuft Ollama?", ex);
        }
        catch (JsonException ex)
        {
            throw new AiProviderException("Die Antwort des KI-Modells war kein gültiges JSON.", ex);
        }
    }
}
