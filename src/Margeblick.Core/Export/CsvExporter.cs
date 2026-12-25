using System.Globalization;
using System.Text;
using Margeblick.Core.Calculation;
using Margeblick.Core.Models;

namespace Margeblick.Core.Export;

/// <summary>
/// Erzeugt CSV-Dateien für Excel (de-AT): UTF-8 mit BOM, Trennzeichen <c>;</c>, Dezimalkomma, CRLF.
/// </summary>
public static class CsvExporter
{
    public const string Header =
        "Baustelle;Kunde;Budget EUR;Geplante Stunden;Stundensatz EUR/h;Gebuchte Stunden;Personalkosten EUR;" +
        "Materialkosten EUR;Gesamtkosten EUR;Restbudget EUR;Marge EUR;Marge Prozent;Ampel;Stundenabweichung h;Stand";

    private static readonly CultureInfo DeAt = CultureInfo.GetCultureInfo("de-AT");

    /// <summary>CSV mit Kopfzeile und einer Datenzeile für eine einzelne Baustelle.</summary>
    public static string BuildProjectCsv(Project project, ProjectMetrics metrics, DateOnly asOf) =>
        Build(new (Project Project, ProjectMetrics Metrics)[] { (project, metrics) }, asOf);

    /// <summary>CSV mit Kopfzeile und einer Datenzeile pro Baustelle – in der übergebenen Reihenfolge.</summary>
    public static string BuildOverviewCsv(
        IEnumerable<(Project Project, ProjectMetrics Metrics)> rows, DateOnly asOf) => Build(rows, asOf);

    /// <summary>Macht aus einem Projektnamen einen dateisystemsicheren Slug (a–z, 0–9, Bindestrich).</summary>
    public static string Slugify(string? value)
    {
        var input = (value ?? string.Empty).Trim().ToLowerInvariant();
        var sb = new StringBuilder(input.Length);

        foreach (var ch in input)
        {
            switch (ch)
            {
                case 'ä':
                    sb.Append("ae");
                    break;
                case 'ö':
                    sb.Append("oe");
                    break;
                case 'ü':
                    sb.Append("ue");
                    break;
                case 'ß':
                    sb.Append("ss");
                    break;
                default:
                    if (ch is >= 'a' and <= 'z' or >= '0' and <= '9')
                    {
                        sb.Append(ch);
                    }
                    else if (sb.Length > 0 && sb[^1] != '-')
                    {
                        sb.Append('-');
                    }

                    break;
            }
        }

        var slug = sb.ToString().Trim('-');
        if (slug.Length > 40)
        {
            slug = slug[..40].TrimEnd('-');
        }

        return slug.Length == 0 ? "projekt" : slug;
    }

    private static string Build(IEnumerable<(Project Project, ProjectMetrics Metrics)> rows, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var sb = new StringBuilder();
        sb.Append('\uFEFF').Append(Header).Append("\r\n");
        var date = asOf.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        foreach (var (project, m) in rows)
        {
            sb.Append(Escape(project.Name)).Append(';')
                .Append(Escape(project.Customer ?? string.Empty)).Append(';')
                .Append(Money(m.Budget)).Append(';')
                .Append(Hours(project.PlannedHours)).Append(';')
                .Append(Money(project.HourlyRate)).Append(';')
                .Append(Hours(m.HoursLogged)).Append(';')
                .Append(Money(m.LaborCost)).Append(';')
                .Append(Money(m.MaterialCost)).Append(';')
                .Append(Money(m.TotalCost)).Append(';')
                .Append(Money(m.RemainingBudget)).Append(';')
                .Append(Money(m.MarginEuro)).Append(';')
                .Append(m.MarginPercent.ToString("0.0", DeAt)).Append(';')
                .Append(LightLabel(m.TrafficLight)).Append(';')
                .Append(Hours(m.HoursVariance)).Append(';')
                .Append(date)
                .Append("\r\n");
        }

        return sb.ToString();
    }

    private static string Money(decimal value) => value.ToString("0.00", DeAt);

    private static string Hours(decimal value) => value.ToString("0.00", DeAt);

    private static string LightLabel(TrafficLight light) => light switch
    {
        TrafficLight.Green => "Grün",
        TrafficLight.Yellow => "Gelb",
        TrafficLight.Red => "Rot",
        _ => throw new ArgumentOutOfRangeException(nameof(light), light, "Unbekannte Ampel.")
    };

    private static string Escape(string value)
    {
        if (value.IndexOfAny(new[] { ';', '"', '\r', '\n' }) < 0)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
