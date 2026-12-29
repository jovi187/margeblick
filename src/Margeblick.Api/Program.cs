using System.Text.Json.Serialization;
using Margeblick.Api.Data;
using Margeblick.Api.Endpoints;
using Margeblick.Core.Ai;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var databasePath = Environment.GetEnvironmentVariable("MARGEBLICK_DB")
    ?? builder.Configuration["Database:Path"]
    ?? Path.Combine("data", "margeblick.db");
if (!Path.IsPathRooted(databasePath))
{
    databasePath = Path.Combine(builder.Environment.ContentRootPath, databasePath);
}

var database = new Database(databasePath);
database.Initialize();

var repository = new SqliteRepository(database);

var seedSetting = Environment.GetEnvironmentVariable("MARGEBLICK_SEED_DEMO");
var seedConfig = builder.Configuration["Demo:SeedOnEmpty"] ?? "true";
var seedDemo = !IsFalse(seedSetting) && !IsFalse(seedConfig);
if (seedDemo && repository.CountProjects() == 0)
{
    DemoData.Seed(repository);
}

builder.Services.AddSingleton(database);
builder.Services.AddSingleton(repository);
builder.Services.AddSingleton(new DemoOptions(seedDemo));

// KI-Backend: lokal und kostenlos (Ollama oder Mock), Konfiguration nur über Umgebungsvariablen.
var aiOptions = AiOptions.FromEnvironment();
builder.Services.AddSingleton(aiOptions);
builder.Services.AddSingleton<IAiProvider>(_ => AiProviderFactory.Create(aiOptions));
builder.Services.AddSingleton<ReceiptExtractionService>();
builder.Services.AddSingleton<TrafficLightExplainer>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapProjectEndpoints();
app.MapEntryEndpoints();
app.MapExportEndpoints();
app.MapAiEndpoints();

app.Run();

static bool IsFalse(string? value) =>
    value is not null
    && (value.Equals("0", StringComparison.OrdinalIgnoreCase)
        || value.Equals("false", StringComparison.OrdinalIgnoreCase)
        || value.Equals("no", StringComparison.OrdinalIgnoreCase)
        || value.Equals("off", StringComparison.OrdinalIgnoreCase));

/// <summary>Merkt sich, ob Demo-Daten beim Start erlaubt sind (ENV <c>MARGEBLICK_SEED_DEMO=0</c> schaltet sie ab).</summary>
public sealed record DemoOptions(bool Enabled);

public partial class Program;
