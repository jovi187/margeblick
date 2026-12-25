namespace Margeblick.Core.Calculation;

/// <summary>Summen über alle Baustellen für die Kopfzeile des Dashboards.</summary>
public sealed record PortfolioSummary
{
    public int ProjectCount { get; init; }

    public decimal TotalBudget { get; init; }

    public decimal TotalCost { get; init; }

    public decimal TotalMarginEuro { get; init; }

    public decimal TotalMarginPercent { get; init; }

    public int GreenCount { get; init; }

    public int YellowCount { get; init; }

    public int RedCount { get; init; }
}
