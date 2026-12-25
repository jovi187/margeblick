using Margeblick.Api.Contracts;
using Margeblick.Api.Data;
using Margeblick.Api.Support;
using Margeblick.Core.Calculation;
using Margeblick.Core.Models;
using Margeblick.Core.Validation;

namespace Margeblick.Api.Endpoints;

/// <summary>Kernfunktion K2: 10-Sekunden-Erfassung – Stunden und Material buchen, Fehlbuchungen stornieren.</summary>
public static class EntryEndpoints
{
    public static void MapEntryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api");

        group.MapPost("/projects/{projectId:long}/entries", (long projectId, CreateEntryRequest request, SqliteRepository repository) =>
        {
            var project = repository.GetProject(projectId);
            if (project is null)
            {
                return Results.NotFound(new ApiErrorResponse($"Baustelle {projectId} wurde nicht gefunden."));
            }

            var kindRead = JsonFieldReader.ReadString(request.Kind, "Art");
            var employeeRead = JsonFieldReader.ReadString(request.Employee, "Mitarbeiter");
            var hoursRead = JsonFieldReader.ReadDecimal(request.Hours, "Stunden");
            var amountRead = JsonFieldReader.ReadDecimal(request.Amount, "Materialbetrag");
            var noteRead = JsonFieldReader.ReadString(request.Note, "Notiz");

            var errors = new Dictionary<string, string>();
            AddError(errors, "kind", kindRead.Error);
            AddError(errors, "employee", employeeRead.Error);
            AddError(errors, "hours", hoursRead.Error);
            AddError(errors, "amount", amountRead.Error);
            AddError(errors, "note", noteRead.Error);

            var kind = ParseKind(kindRead.Value, errors);

            ValidationResult? validation = kind switch
            {
                CostKind.Time => EntryValidator.ValidateTimeBooking(employeeRead.Value, hoursRead.Value, amountRead.Value, noteRead.Value),
                CostKind.Material => EntryValidator.ValidateMaterialBooking(employeeRead.Value, hoursRead.Value, amountRead.Value, noteRead.Value),
                _ => null
            };
            if (validation is not null)
            {
                foreach (var (field, message) in validation.Errors)
                {
                    errors.TryAdd(field, message);
                }
            }

            if (kind is null || errors.Count > 0)
            {
                return Results.BadRequest(new ApiErrorResponse("Bitte Eingaben prüfen.", errors));
            }

            var now = DateTimeOffset.UtcNow;
            var entry = kind == CostKind.Time
                ? CostEntry.CreateTime(project.Id, employeeRead.Value!, hoursRead.Value!.Value, project.HourlyRate, noteRead.Value, now)
                : CostEntry.CreateMaterial(project.Id, employeeRead.Value!, amountRead.Value!.Value, noteRead.Value, now);

            var saved = repository.AddEntry(entry);
            var updatedProject = ProjectResponse.From(
                project,
                MarginCalculator.Calculate(project, repository.GetEntries(project.Id)));

            return Results.Json(
                new EntryCreatedResponse(EntryResponse.From(saved), updatedProject),
                statusCode: StatusCodes.Status201Created);
        });

        group.MapDelete("/entries/{id:long}", (long id, SqliteRepository repository) =>
            repository.DeleteEntry(id)
                ? Results.NoContent()
                : Results.NotFound(new ApiErrorResponse($"Buchung {id} wurde nicht gefunden.")));
    }

    private static CostKind? ParseKind(string? raw, Dictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            errors.TryAdd("kind", "Art ist erforderlich (Time oder Material).");
            return null;
        }

        var trimmed = raw.Trim();
        if (trimmed.Equals("Time", StringComparison.OrdinalIgnoreCase))
        {
            return CostKind.Time;
        }

        if (trimmed.Equals("Material", StringComparison.OrdinalIgnoreCase))
        {
            return CostKind.Material;
        }

        errors.TryAdd("kind", "Art muss Time oder Material sein.");
        return null;
    }

    private static void AddError(Dictionary<string, string> errors, string field, string? message)
    {
        if (message is not null)
        {
            errors.TryAdd(field, message);
        }
    }
}
