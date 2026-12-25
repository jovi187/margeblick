namespace Margeblick.Core.Models;

/// <summary>Ein Auftrag bzw. eine Baustelle mit Angebots-Budget und geplanten Stunden.</summary>
public sealed class Project
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Customer { get; set; }

    /// <summary>Angebots-Budget in Euro (netto).</summary>
    public decimal Budget { get; set; }

    /// <summary>Im Angebot einkalkulierte Arbeitsstunden.</summary>
    public decimal PlannedHours { get; set; }

    /// <summary>Interner Stundensatz (Kostenverrechnungssatz) in Euro pro Stunde.</summary>
    public decimal HourlyRate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
