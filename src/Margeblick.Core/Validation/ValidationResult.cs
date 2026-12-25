namespace Margeblick.Core.Validation;

/// <summary>Sammelt Feldfehler (Feldname → deutsche Meldung).</summary>
public sealed class ValidationResult
{
    private readonly Dictionary<string, string> _errors = new();

    public bool IsValid => _errors.Count == 0;

    public IReadOnlyDictionary<string, string> Errors => _errors;

    /// <summary>Fügt einen Fehler hinzu. Pro Feld wird nur die erste Meldung behalten.</summary>
    public void Add(string field, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        _errors.TryAdd(field, message);
    }
}
