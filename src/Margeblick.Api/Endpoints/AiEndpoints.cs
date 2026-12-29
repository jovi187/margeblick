using System.Text.Json;
using Margeblick.Api.Contracts;
using Margeblick.Api.Data;
using Margeblick.Api.Support;
using Margeblick.Core.Ai;
using Margeblick.Core.Calculation;
using Margeblick.Core.Models;

namespace Margeblick.Api.Endpoints;

/// <summary>
/// KI-Funktionen: Beleg-Entwurf (ohne Speichern), bestätigte Materialbuchung und Ampel-Erklärung.
/// Die Extraktion schreibt nie in die Datenbank; gebucht wird erst über /api/ai/receipts/confirm.
/// </summary>
public static class AiEndpoints
{
    public static void MapAiEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api");

        group.MapPost("/ai/receipts/extract", async (
            ExtractReceiptRequest request,
            ReceiptExtractionService service,
            CancellationToken cancellationToken) =>
        {
            var textRead = JsonFieldReader.ReadString(request.Text, "Beleg-Text");
            if (textRead.Error is not null)
            {
                return Results.BadRequest(new ApiErrorResponse(
                    "Bitte Eingaben prüfen.",
                    new Dictionary<string, string> { ["text"] = textRead.Error }));
            }

            var text = textRead.Value?.Trim() ?? string.Empty;
            if (text.Length == 0)
            {
                return Results.BadRequest(new ApiErrorResponse(
                    "Bitte Eingaben prüfen.",
                    new Dictionary<string, string> { ["text"] = "Bitte Beleg-Text eingeben." }));
            }

            if (text.Length > ReceiptJsonValidator.MaxTextLength)
            {
                return Results.BadRequest(new ApiErrorResponse(
                    "Bitte Eingaben prüfen.",
                    new Dictionary<string, string>
                    {
                        ["text"] = $"Der Beleg-Text darf höchstens {ReceiptJsonValidator.MaxTextLength} Zeichen lang sein."
                    }));
            }

            var result = await service.ExtractAsync(text, cancellationToken);
            if (!result.Success)
            {
                // Fallback: kein Entwurf, nichts gespeichert, klare Meldung an den Anwender.
                return Results.Json(
                    new ApiErrorResponse(result.Error ?? "Der Beleg konnte nicht gelesen werden."),
                    statusCode: StatusCodes.Status422UnprocessableEntity);
            }

            return Results.Ok(new ReceiptExtractionResponse(
                true,
                result.Draft!,
                result.Hints,
                result.Provider,
                result.Model,
                result.DurationMs));
        });

        group.MapPost("/ai/receipts/confirm", (ConfirmReceiptRequest request, SqliteRepository repository) =>
        {
            var errors = new Dictionary<string, string>();

            var projectIdRead = JsonFieldReader.ReadDecimal(request.ProjectId, "Baustelle");
            long projectId = 0;
            if (projectIdRead.Error is not null)
            {
                errors["projectId"] = projectIdRead.Error;
            }
            else if (projectIdRead.Value is null)
            {
                errors["projectId"] = "Baustelle ist erforderlich.";
            }
            else if (projectIdRead.Value.Value != decimal.Truncate(projectIdRead.Value.Value) || projectIdRead.Value.Value <= 0m)
            {
                errors["projectId"] = "Baustelle ist keine gültige ID.";
            }
            else
            {
                projectId = (long)projectIdRead.Value.Value;
            }

            var employeeRead = JsonFieldReader.ReadString(request.Employee, "Mitarbeiter");
            if (employeeRead.Error is not null)
            {
                errors["employee"] = employeeRead.Error;
            }

            var supplierRead = JsonFieldReader.ReadString(request.Supplier, "Lieferant");
            if (supplierRead.Error is not null)
            {
                errors["supplier"] = supplierRead.Error;
            }

            var items = new List<ReceiptBookingItem>();
            if (request.Items.ValueKind != JsonValueKind.Array)
            {
                errors["items"] = "Bitte mindestens eine Position angeben.";
            }
            else
            {
                var index = 0;
                foreach (var element in request.Items.EnumerateArray())
                {
                    if (element.ValueKind != JsonValueKind.Object)
                    {
                        errors[$"items[{index}]"] = "Position muss ein Objekt mit description und amount sein.";
                        index++;
                        continue;
                    }

                    var descriptionElement = element.TryGetProperty("description", out var description) ? description : default;
                    var amountElement = element.TryGetProperty("amount", out var amount) ? amount : default;
                    var descriptionRead = JsonFieldReader.ReadString(descriptionElement, "Beschreibung");
                    var amountRead = JsonFieldReader.ReadDecimal(amountElement, "Betrag");
                    if (descriptionRead.Error is not null)
                    {
                        errors[$"items[{index}].description"] = descriptionRead.Error;
                    }

                    if (amountRead.Error is not null)
                    {
                        errors[$"items[{index}].amount"] = amountRead.Error;
                    }

                    items.Add(new ReceiptBookingItem(descriptionRead.Value, amountRead.Value));
                    index++;
                }
            }

            if (errors.Count > 0)
            {
                return Results.BadRequest(new ApiErrorResponse("Bitte Eingaben prüfen.", errors));
            }

            var project = repository.GetProject(projectId);
            if (project is null)
            {
                return Results.NotFound(new ApiErrorResponse($"Baustelle {projectId} wurde nicht gefunden."));
            }

            var plan = ReceiptBookingPlanner.Plan(projectId, employeeRead.Value, supplierRead.Value, items, DateTimeOffset.UtcNow);
            if (!plan.IsValid)
            {
                return Results.BadRequest(new ApiErrorResponse("Bitte Eingaben prüfen.", plan.Errors));
            }

            var saved = repository.AddEntries(plan.Entries);
            var updatedProject = ProjectResponse.From(
                project,
                MarginCalculator.Calculate(project, repository.GetEntries(projectId)));

            return Results.Json(
                new ReceiptBookedResponse(saved.Select(EntryResponse.From).ToList(), updatedProject),
                statusCode: StatusCodes.Status201Created);
        });

        group.MapPost("/projects/{id:long}/explain", async (
            long id,
            SqliteRepository repository,
            TrafficLightExplainer explainer,
            CancellationToken cancellationToken) =>
        {
            var project = repository.GetProject(id);
            if (project is null)
            {
                return Results.NotFound(new ApiErrorResponse($"Baustelle {id} wurde nicht gefunden."));
            }

            // Ist-Zahlen kommen frisch aus SQLite und werden ausschließlich über den Kalkulations-Kern aggregiert.
            var entries = repository.GetEntries(id);
            var metrics = MarginCalculator.Calculate(project, entries);
            var facts = ExplanationFacts.From(project, metrics);
            var result = await explainer.ExplainAsync(facts, cancellationToken);

            return Results.Ok(new ExplanationResponse(
                id,
                result.Text,
                result.FromAi ? "ai" : "fallback",
                result.FallbackReason,
                result.Provider,
                result.Model,
                result.DurationMs,
                facts));
        });
    }
}
