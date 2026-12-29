using Margeblick.Core.Models;

namespace Margeblick.Api.Data;

/// <summary>
/// Legt drei Demo-Baustellen an (Grün, Gelb, Rot), damit Dashboard und Demo sofort etwas zeigen.
/// Abschaltbar per <c>MARGEBLICK_SEED_DEMO=0</c> oder <c>Demo:SeedOnEmpty=false</c>.
/// </summary>
public static class DemoData
{
    public static void Seed(SqliteRepository repository)
    {
        if (repository.CountProjects() > 0)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;

        // Grün: 50 h × 52 € = 2.600 € + 4.200 € Material = 6.800 € von 12.800 € (53,1 %)
        var green = repository.AddProject(new Project
        {
            Name = "PV-Anlage Neubau Ost",
            Customer = "Bau GmbH Ost",
            Budget = 12800m,
            PlannedHours = 120m,
            HourlyRate = 52m,
            CreatedAt = now.AddDays(-6)
        });

        // Gelb: 48,5 h × 45 € = 2.182,50 € + 1.650 € Material = 3.832,50 € von 4.500 € (85,2 %)
        var yellow = repository.AddProject(new Project
        {
            Name = "Badsanierung Huber",
            Customer = "Familie Huber",
            Budget = 4500m,
            PlannedHours = 60m,
            HourlyRate = 45m,
            CreatedAt = now.AddDays(-4)
        });

        // Rot: 62 h × 48 € = 2.976 € + 890 € Material = 3.866 € von 3.200 € (120,8 %), 62 h statt 40 h geplant
        var red = repository.AddProject(new Project
        {
            Name = "Altbausanierung Elektro",
            Customer = "Hausverwaltung Kern",
            Budget = 3200m,
            PlannedHours = 40m,
            HourlyRate = 48m,
            CreatedAt = now.AddDays(-2)
        });

        repository.AddEntry(CostEntry.CreateTime(green.Id, "Cem", 32m, green.HourlyRate, "Unterkonstruktion", now.AddDays(-5)));
        repository.AddEntry(CostEntry.CreateMaterial(green.Id, "Cem", 4200m, "Module und Unterkonstruktion", now.AddDays(-4)));
        repository.AddEntry(CostEntry.CreateTime(green.Id, "Anna", 18m, green.HourlyRate, "Modulmontage", now.AddDays(-3)));

        repository.AddEntry(CostEntry.CreateTime(yellow.Id, "Anna", 40m, yellow.HourlyRate, "Abbruch und Rohinstallation", now.AddDays(-3)));
        repository.AddEntry(CostEntry.CreateMaterial(yellow.Id, "Anna", 1650m, "Sanitärmaterial", now.AddDays(-2)));
        repository.AddEntry(CostEntry.CreateTime(yellow.Id, "Bernd", 8.5m, yellow.HourlyRate, "Vorarbeiten Fliesen", now.AddHours(-5)));

        repository.AddEntry(CostEntry.CreateTime(red.Id, "Anna", 38m, red.HourlyRate, "Leitungen erneuern", now.AddDays(-1)));
        repository.AddEntry(CostEntry.CreateMaterial(red.Id, "Cem", 890m, "Kabel und Verteiler", now.AddHours(-7)));
        repository.AddEntry(CostEntry.CreateTime(red.Id, "Cem", 24m, red.HourlyRate, "Verteilerschrank", now.AddHours(-3)));
    }
}
