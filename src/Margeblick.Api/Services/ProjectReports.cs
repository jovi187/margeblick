using Margeblick.Api.Contracts;
using Margeblick.Api.Data;
using Margeblick.Core.Calculation;
using Margeblick.Core.Models;

namespace Margeblick.Api.Services;

/// <summary>
/// Lädt Baustellen mit Kennzahlen in Dashboard-Reihenfolge (Rot → Gelb → Grün, neueste zuerst).
/// Wird von Projektliste, CSV-Gesamtexport und Demo-Reset gemeinsam genutzt.
/// </summary>
public static class ProjectReports
{
    public static IReadOnlyList<(Project Project, ProjectMetrics Metrics)> LoadSorted(SqliteRepository repository)
    {
        var projects = repository.GetAllProjects();
        var entriesByProject = repository
            .GetAllEntries()
            .GroupBy(entry => entry.ProjectId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<CostEntry>)group.ToList());

        return projects
            .Select(project =>
            {
                var entries = entriesByProject.TryGetValue(project.Id, out var list) ? list : Array.Empty<CostEntry>();
                return (Project: project, Metrics: MarginCalculator.Calculate(project, entries));
            })
            .OrderBy(row => SeverityRank(row.Metrics.TrafficLight))
            .ThenByDescending(row => row.Project.CreatedAt)
            .ThenByDescending(row => row.Project.Id)
            .ToList();
    }

    public static ProjectListResponse BuildList(IReadOnlyList<(Project Project, ProjectMetrics Metrics)> rows) =>
        new(
            rows.Select(row => ProjectResponse.From(row.Project, row.Metrics)).ToList(),
            MarginCalculator.Summarize(rows.Select(row => row.Metrics)));

    public static ProjectListResponse BuildList(SqliteRepository repository) => BuildList(LoadSorted(repository));

    private static int SeverityRank(TrafficLight light) => light switch
    {
        TrafficLight.Red => 0,
        TrafficLight.Yellow => 1,
        _ => 2
    };
}
