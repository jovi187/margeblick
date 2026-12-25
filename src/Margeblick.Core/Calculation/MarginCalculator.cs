using Margeblick.Core.Models;

namespace Margeblick.Core.Calculation;

/// <summary>
/// Einzige Quelle für Ampel, Marge und Stundenabweichung. UI und CSV-Export verwenden dieselben Werte.
/// </summary>
/// <remarks>
/// Die Ampel wird auf Basis der auf 1 Nachkommastelle gerundeten Kostenquote bestimmt, damit Anzeige
/// und Ampelfarbe nie widersprechen: 80,0 % = Grün, 80,1 % = Gelb, 100,0 % = Gelb, 100,1 % = Rot.
/// Geldbeträge werden kaufmännisch auf 2 Nachkommastellen gerundet.
/// </remarks>
public static class MarginCalculator
{
    public const decimal GreenMaxPercent = 80.0m;
    public const decimal YellowMaxPercent = 100.0m;

    public static ProjectMetrics Calculate(Project project, IEnumerable<CostEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(entries);

        decimal hours = 0m, labor = 0m, material = 0m;
        foreach (var entry in entries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            if (project.Id != 0 && entry.ProjectId != 0 && entry.ProjectId != project.Id)
            {
                throw new ArgumentException(
                    $"Buchung {entry.Id} gehört nicht zur Baustelle {project.Id}.", nameof(entries));
            }

            switch (entry.Kind)
            {
                case CostKind.Time:
                    hours += entry.Hours ?? 0m;
                    labor += entry.Amount;
                    break;
                case CostKind.Material:
                    material += entry.Amount;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(entries), entry.Kind, "Unbekannte Buchungsart.");
            }
        }

        hours = Round2(hours);
        labor = Round2(labor);
        material = Round2(material);
        var budget = Round2(project.Budget);
        var totalCost = Round2(labor + material);
        var margin = Round2(budget - totalCost);
        var costRatioPercent = budget > 0m ? Round1(totalCost / budget * 100m) : 0m;
        var marginPercent = budget > 0m ? Round1(margin / budget * 100m) : 0m;
        var light = LightFor(costRatioPercent);

        return new ProjectMetrics
        {
            Budget = budget,
            HoursLogged = hours,
            HoursVariance = Round2(hours - project.PlannedHours),
            OverPlannedHours = hours > project.PlannedHours,
            LaborCost = labor,
            MaterialCost = material,
            TotalCost = totalCost,
            RemainingBudget = margin,
            CostRatioPercent = costRatioPercent,
            MarginEuro = margin,
            MarginPercent = marginPercent,
            TrafficLight = light,
            TrafficLabel = LabelFor(light)
        };
    }

    /// <summary>Bestimmt die Ampel aus der (gerundeten) Kostenquote in Prozent.</summary>
    public static TrafficLight LightFor(decimal costRatioPercent) =>
        costRatioPercent <= GreenMaxPercent ? TrafficLight.Green
        : costRatioPercent <= YellowMaxPercent ? TrafficLight.Yellow
        : TrafficLight.Red;

    /// <summary>Deutscher Anzeigetext zur Ampel.</summary>
    public static string LabelFor(TrafficLight light) => light switch
    {
        TrafficLight.Green => "Im Budget",
        TrafficLight.Yellow => "Budget fast verbraucht",
        TrafficLight.Red => "Über Budget",
        _ => throw new ArgumentOutOfRangeException(nameof(light), light, "Unbekannte Ampel.")
    };

    /// <summary>Summen über alle Baustellen. Eine leere Liste liefert eine Zusammenfassung mit Nullwerten.</summary>
    public static PortfolioSummary Summarize(IEnumerable<ProjectMetrics> metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        var list = metrics as IReadOnlyCollection<ProjectMetrics> ?? metrics.ToList();
        if (list.Count == 0)
        {
            return new PortfolioSummary();
        }

        var budget = Round2(list.Sum(m => m.Budget));
        var cost = Round2(list.Sum(m => m.TotalCost));
        var margin = Round2(budget - cost);

        return new PortfolioSummary
        {
            ProjectCount = list.Count,
            TotalBudget = budget,
            TotalCost = cost,
            TotalMarginEuro = margin,
            TotalMarginPercent = budget > 0m ? Round1(margin / budget * 100m) : 0m,
            GreenCount = list.Count(m => m.TrafficLight == TrafficLight.Green),
            YellowCount = list.Count(m => m.TrafficLight == TrafficLight.Yellow),
            RedCount = list.Count(m => m.TrafficLight == TrafficLight.Red)
        };
    }

    /// <summary>Kaufmännische Rundung auf 2 Nachkommastellen (Geldbeträge und Stunden).</summary>
    public static decimal Round2(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>Kaufmännische Rundung auf 1 Nachkommastelle (Prozentwerte).</summary>
    public static decimal Round1(decimal value) => decimal.Round(value, 1, MidpointRounding.AwayFromZero);
}
