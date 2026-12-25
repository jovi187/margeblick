using Margeblick.Core.Models;

namespace Margeblick.Core.Calculation;

/// <summary>Nachkalkulation einer Baustelle. Alle Werte werden im <see cref="MarginCalculator"/> berechnet.</summary>
public sealed record ProjectMetrics
{
    public decimal Budget { get; init; }

    public decimal HoursLogged { get; init; }

    /// <summary>Gebuchte Stunden minus geplante Stunden (negativ = noch offen).</summary>
    public decimal HoursVariance { get; init; }

    /// <summary>True, wenn mehr Stunden gebucht sind als geplant.</summary>
    public bool OverPlannedHours { get; init; }

    public decimal LaborCost { get; init; }

    public decimal MaterialCost { get; init; }

    public decimal TotalCost { get; init; }

    public decimal RemainingBudget { get; init; }

    /// <summary>Gesamtkosten / Budget × 100, auf 1 Nachkommastelle gerundet.</summary>
    public decimal CostRatioPercent { get; init; }

    public decimal MarginEuro { get; init; }

    /// <summary>Marge in Euro / Budget × 100, auf 1 Nachkommastelle gerundet.</summary>
    public decimal MarginPercent { get; init; }

    public TrafficLight TrafficLight { get; init; }

    /// <summary>Deutscher Anzeigetext zur Ampel, z. B. „Im Budget“.</summary>
    public string TrafficLabel { get; init; } = string.Empty;
}
