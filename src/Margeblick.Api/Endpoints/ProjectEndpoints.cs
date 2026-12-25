using Margeblick.Api.Contracts;
using Margeblick.Api.Data;
using Margeblick.Api.Support;
using Margeblick.Core.Calculation;
using Margeblick.Core.Models;
using Margeblick.Core.Validation;

namespace Margeblick.Api.Endpoints;

/// <summary>Kernfunktion K1: Baustellen anlegen, auflisten und im Detail lesen.</summary>
public static class ProjectEndpoints
{
    public static void MapProjectEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api");

        group.MapGet("/projects", (SqliteRepository repository) =>
        {
            var projects = repository.GetAllProjects();
            var entriesByProject = repository
                .GetAllEntries()
                .GroupBy(entry => entry.ProjectId)
                .ToDictionary(group => group.Key, group => (IReadOnlyList<CostEntry>)group.ToList());

            var items = projects
                .Select(project =>
                {
                    var entries = entriesByProject.TryGetValue(project.Id, out var list) ? list : Array.Empty<CostEntry>();
                    var metrics = MarginCalculator.Calculate(project, entries);
                    return ProjectResponse.From(project, metrics);
                })
                .OrderBy(item => SeverityRank(item.Metrics.TrafficLight))
                .ThenByDescending(item => item.CreatedAt)
                .ThenByDescending(item => item.Id)
                .ToList();

            var summary = MarginCalculator.Summarize(items.Select(item => item.Metrics));
            return Results.Ok(new ProjectListResponse(items, summary));
        });

        group.MapGet("/projects/{id:long}", (long id, SqliteRepository repository) =>
        {
            var project = repository.GetProject(id);
            if (project is null)
            {
                return Results.NotFound(new ApiErrorResponse($"Baustelle {id} wurde nicht gefunden."));
            }

            var entries = repository.GetEntries(id);
            var metrics = MarginCalculator.Calculate(project, entries);
            return Results.Ok(ProjectDetailResponse.From(project, metrics, entries));
        });

        group.MapPost("/projects", (CreateProjectRequest request, SqliteRepository repository) =>
        {
            var nameRead = JsonFieldReader.ReadString(request.Name, "Projektname");
            var customerRead = JsonFieldReader.ReadString(request.Customer, "Kunde");
            var budgetRead = JsonFieldReader.ReadDecimal(request.Budget, "Angebots-Budget");
            var plannedHoursRead = JsonFieldReader.ReadDecimal(request.PlannedHours, "Geplante Stunden");
            var hourlyRateRead = JsonFieldReader.ReadDecimal(request.HourlyRate, "Interner Stundensatz");

            var errors = new Dictionary<string, string>();
            AddError(errors, "name", nameRead.Error);
            AddError(errors, "customer", customerRead.Error);
            AddError(errors, "budget", budgetRead.Error);
            AddError(errors, "plannedHours", plannedHoursRead.Error);
            AddError(errors, "hourlyRate", hourlyRateRead.Error);

            var hourlyRate = hourlyRateRead.Value;
            if (hourlyRate is null && hourlyRateRead.Error is null)
            {
                hourlyRate = ProjectValidator.DefaultHourlyRate;
            }

            var validation = ProjectValidator.Validate(
                nameRead.Value,
                customerRead.Value,
                budgetRead.Value,
                plannedHoursRead.Value,
                hourlyRate);
            foreach (var (field, message) in validation.Errors)
            {
                errors.TryAdd(field, message);
            }

            if (errors.Count > 0)
            {
                return Results.BadRequest(new ApiErrorResponse("Bitte Eingaben prüfen.", errors));
            }

            var project = new Project
            {
                Name = nameRead.Value!.Trim(),
                Customer = string.IsNullOrWhiteSpace(customerRead.Value) ? null : customerRead.Value.Trim(),
                Budget = budgetRead.Value!.Value,
                PlannedHours = plannedHoursRead.Value!.Value,
                HourlyRate = hourlyRate!.Value,
                CreatedAt = DateTimeOffset.UtcNow
            };

            var saved = repository.AddProject(project);
            var response = ProjectResponse.From(saved, MarginCalculator.Calculate(saved, Array.Empty<CostEntry>()));
            return Results.Created($"/api/projects/{saved.Id}", response);
        });
    }

    private static void AddError(Dictionary<string, string> errors, string field, string? message)
    {
        if (message is not null)
        {
            errors.TryAdd(field, message);
        }
    }

    private static int SeverityRank(TrafficLight light) => light switch
    {
        TrafficLight.Red => 0,
        TrafficLight.Yellow => 1,
        _ => 2
    };
}
