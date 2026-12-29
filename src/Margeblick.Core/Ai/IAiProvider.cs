namespace Margeblick.Core.Ai;

/// <summary>Anfrage an einen KI-Anbieter: System-Prompt, Nutzer-Prompt und optionaler JSON-Modus.</summary>
public sealed record AiPrompt(string SystemPrompt, string UserPrompt, bool JsonMode = false);

/// <summary>
/// Austauschbarer KI-Anbieter (z. B. lokales Ollama oder Mock für Tests).
/// Die Anbieter liefern Rohtext; Validierung und Fallbacks passieren in den Services.
/// </summary>
public interface IAiProvider
{
    /// <summary>Technischer Name des Anbieters, z. B. <c>ollama</c> oder <c>mock</c>.</summary>
    string ProviderName { get; }

    /// <summary>Name des verwendeten Modells, z. B. <c>llama3.2:latest</c>.</summary>
    string ModelName { get; }

    /// <summary>
    /// Schickt den Prompt an das Modell und liefert die Textantwort.
    /// Wirft <see cref="AiProviderException"/> bei Timeout, Verbindungsfehler oder ungültiger Antwort.
    /// </summary>
    Task<string> CompleteAsync(AiPrompt prompt, CancellationToken cancellationToken = default);
}

/// <summary>Fehler beim Aufruf des KI-Anbieters mit einer für Anwender lesbaren Meldung.</summary>
public sealed class AiProviderException : Exception
{
    public AiProviderException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
