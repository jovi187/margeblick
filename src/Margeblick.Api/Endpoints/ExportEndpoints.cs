using System.Text;
using Margeblick.Api.Contracts;
using Margeblick.Api.Data;
using Margeblick.Api.Services;
using Margeblick.Core.Calculation;
using Margeblick.Core.Export;

namespace Margeblick.Api.Endpoints;

/// <summary>Kernfunktion K3: CSV-Export für Excel (de-AT) und Demo-Reset.</summary>
public static class ExportEndpoints
{
    public static void MapExportEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api");

        group.MapGet("/projects/{id:long}/export.csv", (long id, SqliteRepository repository) =>
        {
            var project = repository.GetProject(id);
            if (project is null)
            {
                return Results.NotFound(new ApiErrorResponse($"Baustelle {id} wurde nicht gefunden."));
            }

            var today = DateOnly.FromDateTime(DateTime.Now);
            var metrics = MarginCalculator.Calculate(project, repository.GetEntries(id));
            var csv = CsvExporter.BuildProjectCsv(project, metrics, today);
            return CsvFile(csv, $"margeblick_{CsvExporter.Slugify(project.Name)}_{today:yyyy-MM-dd}.csv");
        });

        group.MapGet("/export.csv", (SqliteRepository repository) =>
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var rows = ProjectReports.LoadSorted(repository).Select(row => (row.Project, row.Metrics));
            var csv = CsvExporter.BuildOverviewCsv(rows, today);
            return CsvFile(csv, $"margeblick_uebersicht_{today:yyyy-MM-dd}.csv");
        });

        group.MapPost("/demo/reset", (SqliteRepository repository, DemoOptions options) =>
        {
            if (!options.Enabled)
            {
                return Results.Json(
                    new ApiErrorResponse("Demo-Reset ist nur im Demo-Modus erlaubt (MARGEBLICK_SEED_DEMO=0 ist gesetzt)."),
                    statusCode: StatusCodes.Status403Forbidden);
            }

            repository.DeleteAllData();
            DemoData.Seed(repository);
            return Results.Ok(ProjectReports.BuildList(repository));
        });
    }

    private static IResult CsvFile(string csv, string fileName) =>
        Results.File(Encoding.UTF8.GetBytes(csv), "text/csv; charset=utf-8", fileName);
}
