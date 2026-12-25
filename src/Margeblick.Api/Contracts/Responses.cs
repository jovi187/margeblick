using System.Text.Json.Serialization;
using Margeblick.Core.Calculation;
using Margeblick.Core.Models;

namespace Margeblick.Api.Contracts;

/// <summary>JSON-Body für POST /api/projects. Zahlen werden tolerant gelesen (Zahl oder Text mit Komma/Punkt).</summary>
public sealed class CreateProjectRequest
{
    public System.Text.Json.JsonElement Name { get; set; }

    public System.Text.Json.JsonElement Customer { get; set; }

    public System.Text.Json.JsonElement Budget { get; set; }

    public System.Text.Json.JsonElement PlannedHours { get; set; }

    public System.Text.Json.JsonElement HourlyRate { get; set; }
}

/// <summary>Baustelle inklusive Kennzahlen aus dem Kalkulations-Kern.</summary>
public sealed record ProjectResponse(
    long Id,
    string Name,
    string? Customer,
    decimal Budget,
    decimal PlannedHours,
    decimal HourlyRate,
    DateTimeOffset CreatedAt,
    ProjectMetrics Metrics)
{
    public static ProjectResponse From(Project project, ProjectMetrics metrics) =>
        new(project.Id, project.Name, project.Customer, project.Budget, project.PlannedHours, project.HourlyRate, project.CreatedAt, metrics);
}

/// <summary>Einzelne Buchung in API-Antworten.</summary>
public sealed record EntryResponse(
    long Id,
    long ProjectId,
    string Kind,
    string Employee,
    decimal? Hours,
    decimal Amount,
    string? Note,
    DateTimeOffset CreatedAt)
{
    public static EntryResponse From(CostEntry entry) =>
        new(entry.Id, entry.ProjectId, entry.Kind.ToString(), entry.Employee, entry.Hours, entry.Amount, entry.Note, entry.CreatedAt);
}

/// <summary>GET /api/projects/{id}: Baustelle mit Kennzahlen und allen Buchungen (neueste zuerst).</summary>
public sealed record ProjectDetailResponse(
    long Id,
    string Name,
    string? Customer,
    decimal Budget,
    decimal PlannedHours,
    decimal HourlyRate,
    DateTimeOffset CreatedAt,
    ProjectMetrics Metrics,
    IReadOnlyList<EntryResponse> Entries)
{
    public static ProjectDetailResponse From(Project project, ProjectMetrics metrics, IEnumerable<CostEntry> entries) =>
        new(
            project.Id,
            project.Name,
            project.Customer,
            project.Budget,
            project.PlannedHours,
            project.HourlyRate,
            project.CreatedAt,
            metrics,
            entries
                .OrderByDescending(e => e.CreatedAt)
                .ThenByDescending(e => e.Id)
                .Select(EntryResponse.From)
                .ToList());
}

/// <summary>GET /api/projects: sortierte Baustellen (Rot → Gelb → Grün, neueste zuerst) und Summen.</summary>
public sealed record ProjectListResponse(IReadOnlyList<ProjectResponse> Projects, PortfolioSummary Summary);

/// <summary>Einheitliches Fehlerformat: <c>{ "message": "...", "errors": { "feld": "Meldung" } }</c>.</summary>
public sealed record ApiErrorResponse(
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyDictionary<string, string>? Errors = null);
