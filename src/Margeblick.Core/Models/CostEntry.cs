namespace Margeblick.Core.Models;

/// <summary>Eine Stunden- oder Materialbuchung auf einer Baustelle.</summary>
public sealed class CostEntry
{
    public long Id { get; set; }

    public long ProjectId { get; set; }

    public CostKind Kind { get; set; }

    public string Employee { get; set; } = string.Empty;

    /// <summary>Gebuchte Stunden – nur bei <see cref="CostKind.Time"/> gesetzt.</summary>
    public decimal? Hours { get; set; }

    /// <summary>Kostenbetrag in Euro. Bei Stundenbuchungen: Stunden × Stundensatz der Baustelle.</summary>
    public decimal Amount { get; set; }

    public string? Note { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Legt eine Stundenbuchung an. Der Betrag wird mit dem übergebenen Stundensatz fixiert und
    /// kaufmännisch auf 2 Nachkommastellen gerundet.
    /// </summary>
    public static CostEntry CreateTime(
        long projectId,
        string employee,
        decimal hours,
        decimal hourlyRate,
        string? note,
        DateTimeOffset createdAt) => new()
    {
        ProjectId = projectId,
        Kind = CostKind.Time,
        Employee = employee.Trim(),
        Hours = hours,
        Amount = Math.Round(hours * hourlyRate, 2, MidpointRounding.AwayFromZero),
        Note = NormalizeNote(note),
        CreatedAt = createdAt
    };

    /// <summary>Legt eine Materialbuchung mit Einkaufskosten (netto) an.</summary>
    public static CostEntry CreateMaterial(
        long projectId,
        string employee,
        decimal amount,
        string? note,
        DateTimeOffset createdAt) => new()
    {
        ProjectId = projectId,
        Kind = CostKind.Material,
        Employee = employee.Trim(),
        Hours = null,
        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero),
        Note = NormalizeNote(note),
        CreatedAt = createdAt
    };

    private static string? NormalizeNote(string? note) =>
        string.IsNullOrWhiteSpace(note) ? null : note.Trim();
}
