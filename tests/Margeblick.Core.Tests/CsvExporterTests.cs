using Margeblick.Core.Calculation;
using Margeblick.Core.Export;
using Margeblick.Core.Models;

namespace Margeblick.Core.Tests;

public class CsvExporterTests
{
    private static readonly DateOnly AsOf = new(2026, 12, 25);

    private static Project NewProject(
        decimal budget = 4500m, decimal plannedHours = 60m, decimal hourlyRate = 45m, long id = 1) => new()
    {
        Id = id,
        Name = "Badsanierung Huber",
        Customer = "Familie Huber",
        Budget = budget,
        PlannedHours = plannedHours,
        HourlyRate = hourlyRate,
        CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)
    };

    private static (Project Project, ProjectMetrics Metrics) ReferenceRow()
    {
        var project = NewProject();
        var entries = new[]
        {
            CostEntry.CreateTime(1, "Anna", 40m, 45m, null, DateTimeOffset.UnixEpoch),
            CostEntry.CreateMaterial(1, "Anna", 1650m, null, DateTimeOffset.UnixEpoch),
            CostEntry.CreateTime(1, "Bernd", 8.5m, 45m, null, DateTimeOffset.UnixEpoch)
        };
        return (project, MarginCalculator.Calculate(project, entries));
    }

    [Fact]
    public void ProjectCsv_StartsWithBomAndExactHeader()
    {
        var (project, metrics) = ReferenceRow();

        var csv = CsvExporter.BuildProjectCsv(project, metrics, AsOf);

        Assert.StartsWith("\uFEFF" + CsvExporter.Header + "\r\n", csv);
    }

    [Fact]
    public void ProjectCsv_FormatsReferenceRowForAustrianExcel()
    {
        var (project, metrics) = ReferenceRow();

        var csv = CsvExporter.BuildProjectCsv(project, metrics, AsOf);
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(2, lines.Length);
        Assert.Equal(
            "Badsanierung Huber;Familie Huber;4500,00;60,00;45,00;48,50;2182,50;1650,00;3832,50;667,50;667,50;14,8;Gelb;-11,50;2026-12-25",
            lines[1]);
    }

    [Fact]
    public void ProjectCsv_EscapesSemicolonAndQuotes()
    {
        var project = NewProject();
        project.Name = "Bad; \"Huber\" & Co";
        project.Customer = null;
        var metrics = MarginCalculator.Calculate(project, Array.Empty<CostEntry>());

        var csv = CsvExporter.BuildProjectCsv(project, metrics, AsOf);
        var row = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries)[1];

        Assert.StartsWith("\"Bad; \"\"Huber\"\" & Co\";;4500,00;60,00;45,00;0,00;", row);
    }

    [Fact]
    public void ProjectCsv_QuotesFieldsWithLineBreaks()
    {
        var project = NewProject();
        project.Name = "Bad\nHuber";
        var metrics = MarginCalculator.Calculate(project, Array.Empty<CostEntry>());

        var csv = CsvExporter.BuildProjectCsv(project, metrics, AsOf);

        Assert.Contains("\"Bad\nHuber\";Familie Huber;", csv);
    }

    [Fact]
    public void ProjectCsv_FormatsNegativeMarginAndRedLight()
    {
        var project = NewProject(budget: 1000m, plannedHours: 10m, hourlyRate: 50m);
        var entries = new[] { CostEntry.CreateMaterial(1, "Anna", 1250m, null, DateTimeOffset.UnixEpoch) };
        var metrics = MarginCalculator.Calculate(project, entries);

        var csv = CsvExporter.BuildProjectCsv(project, metrics, AsOf);
        var row = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries)[1];

        Assert.Equal(
            "Badsanierung Huber;Familie Huber;1000,00;10,00;50,00;0,00;0,00;1250,00;1250,00;-250,00;-250,00;-25,0;Rot;-10,00;2026-12-25",
            row);
    }

    [Fact]
    public void OverviewCsv_ContainsHeaderAndAllRowsInGivenOrder()
    {
        var (firstProject, firstMetrics) = ReferenceRow();

        var secondProject = NewProject(budget: 1000m, plannedHours: 10m, hourlyRate: 50m, id: 2);
        secondProject.Name = "Dachrinne Ost";
        secondProject.Customer = "Hausverwaltung";
        var secondMetrics = MarginCalculator.Calculate(
            secondProject,
            new[] { CostEntry.CreateMaterial(2, "Anna", 500m, null, DateTimeOffset.UnixEpoch) });

        var csv = CsvExporter.BuildOverviewCsv(
            new[] { (firstProject, firstMetrics), (secondProject, secondMetrics) }, AsOf);
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(3, lines.Length);
        Assert.StartsWith("\uFEFF" + CsvExporter.Header, lines[0]);
        Assert.StartsWith("Badsanierung Huber;Familie Huber;", lines[1]);
        Assert.Equal(
            "Dachrinne Ost;Hausverwaltung;1000,00;10,00;50,00;0,00;0,00;500,00;500,00;500,00;500,00;50,0;Grün;-10,00;2026-12-25",
            lines[2]);
    }

    [Fact]
    public void OverviewCsv_WithNoRows_ContainsOnlyHeader()
    {
        var csv = CsvExporter.BuildOverviewCsv(
            Array.Empty<(Project Project, ProjectMetrics Metrics)>(), AsOf);

        Assert.Equal("\uFEFF" + CsvExporter.Header + "\r\n", csv);
    }

    [Theory]
    [InlineData("Badsanierung Huber", "badsanierung-huber")]
    [InlineData("  Müller & Söhne – Bad 2026  ", "mueller-soehne-bad-2026")]
    [InlineData("Fassade / Größe: 120 m²", "fassade-groesse-120-m")]
    [InlineData("", "projekt")]
    [InlineData("!!!", "projekt")]
    [InlineData(null, "projekt")]
    public void Slugify_ProducesFileNameSafeSlug(string? input, string expected)
    {
        Assert.Equal(expected, CsvExporter.Slugify(input));
    }

    [Fact]
    public void Slugify_TruncatesLongNamesTo40Characters()
    {
        var slug = CsvExporter.Slugify(new string('a', 50));

        Assert.Equal(40, slug.Length);
        Assert.Equal(new string('a', 40), slug);
    }
}
