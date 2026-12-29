using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Margeblick.Core.Ai;
using Margeblick.Core.Calculation;
using Margeblick.Core.Models;

namespace Margeblick.Core.Tests.Ai;

internal sealed class ExpectedReceipt
{
    public string? Supplier { get; init; }

    public string? Date { get; init; }

    public IReadOnlyList<ExpectedReceiptItem> Items { get; init; } = Array.Empty<ExpectedReceiptItem>();

    public decimal? TotalPrice { get; init; }
}

internal sealed class ExpectedReceiptItem
{
    public string Description { get; init; } = string.Empty;

    public decimal? Quantity { get; init; }

    public decimal? UnitPrice { get; init; }

    public decimal? LineTotal { get; init; }
}

internal sealed class ReceiptEvalSample
{
    public string Id { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;

    public bool ExpectReject { get; init; }

    public bool ExpectUncertainty { get; init; }

    public IReadOnlyList<string> UncertaintyKeywords { get; init; } = Array.Empty<string>();

    public ExpectedReceipt? Expected { get; init; }
}

internal static class ReceiptEvalLoader
{
    public static IReadOnlyList<ReceiptEvalSample> LoadAll()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "Evals", "receipts");
        if (!Directory.Exists(directory))
        {
            throw new InvalidOperationException($"Eval-Ordner nicht gefunden: {directory}");
        }

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        var samples = new List<ReceiptEvalSample>();
        foreach (var file in Directory.GetFiles(directory, "*.json").OrderBy(path => path, StringComparer.Ordinal))
        {
            var raw = JsonSerializer.Deserialize<SampleFile>(File.ReadAllText(file), options)
                ?? throw new InvalidOperationException($"Leere Eval-Datei: {file}");

            samples.Add(new ReceiptEvalSample
            {
                Id = raw.Id,
                Title = raw.Title,
                Text = string.Join("\n", raw.Lines ?? Array.Empty<string>()),
                ExpectReject = raw.ExpectReject,
                ExpectUncertainty = raw.ExpectUncertainty,
                UncertaintyKeywords = raw.UncertaintyKeywords ?? Array.Empty<string>(),
                Expected = raw.Expected
            });
        }

        return samples;
    }

    private sealed class SampleFile
    {
        public string Id { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string[]? Lines { get; set; }

        public bool ExpectReject { get; set; }

        public bool ExpectUncertainty { get; set; }

        public string[]? UncertaintyKeywords { get; set; }

        public ExpectedReceipt? Expected { get; set; }
    }
}

internal sealed record ReceiptEvalScore
{
    public string Id { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public bool ExpectReject { get; init; }

    public bool Success { get; init; }

    public bool? SupplierOk { get; init; }

    public bool? DateOk { get; init; }

    public bool? TotalOk { get; init; }

    public bool? ItemsOk { get; init; }

    public bool? UncertaintyOk { get; init; }

    public bool StrictHit { get; init; }

    public int DurationMs { get; init; }

    public string? Error { get; init; }

    public string? ActualSummary { get; init; }
}

/// <summary>
/// Bewertet einen Extraktionslauf gegen die erwarteten Werte. „Strenger Treffer“ verlangt:
/// gültiges Schema, Lieferant, Datum, Gesamtpreis, alle Positionen (Beschreibung, Menge, Einzelpreis,
/// Positionssumme) und die Unklarheiten korrekt. Beim Fangtest zählt nur die Ablehnung als Treffer.
/// </summary>
internal static class ReceiptEvalScorer
{
    public static ReceiptEvalScore Score(ReceiptEvalSample sample, ReceiptExtractionResult result)
    {
        if (sample.ExpectReject)
        {
            return new ReceiptEvalScore
            {
                Id = sample.Id,
                Title = sample.Title,
                ExpectReject = true,
                Success = result.Success,
                StrictHit = !result.Success,
                DurationMs = result.DurationMs,
                Error = result.Error,
                ActualSummary = result.Success ? "Entwurf erzeugt (Halluzination)" : "abgelehnt (Fallback)"
            };
        }

        if (!result.Success || result.Draft is null)
        {
            return new ReceiptEvalScore
            {
                Id = sample.Id,
                Title = sample.Title,
                Success = false,
                SupplierOk = false,
                DateOk = false,
                TotalOk = false,
                ItemsOk = false,
                UncertaintyOk = false,
                StrictHit = false,
                DurationMs = result.DurationMs,
                Error = result.Error,
                ActualSummary = "kein gültiger Entwurf"
            };
        }

        var expected = sample.Expected ?? throw new InvalidOperationException($"Sample {sample.Id}: expected fehlt.");
        var draft = result.Draft;
        var supplierOk = TextMatches(draft.Supplier, expected.Supplier);
        var dateOk = string.Equals(draft.Date, expected.Date, StringComparison.Ordinal);
        var totalOk = draft.TotalPrice == expected.TotalPrice;
        var itemsOk = ItemsMatch(draft.Items, expected.Items);
        var uncertaintyOk = sample.ExpectUncertainty
            ? draft.Uncertainties.Any(text => sample.UncertaintyKeywords.Any(keyword => Normalize(text).Contains(Normalize(keyword), StringComparison.Ordinal)))
            : draft.Uncertainties.Count == 0;

        return new ReceiptEvalScore
        {
            Id = sample.Id,
            Title = sample.Title,
            Success = true,
            SupplierOk = supplierOk,
            DateOk = dateOk,
            TotalOk = totalOk,
            ItemsOk = itemsOk,
            UncertaintyOk = uncertaintyOk,
            StrictHit = supplierOk && dateOk && totalOk && itemsOk && uncertaintyOk,
            DurationMs = result.DurationMs,
            ActualSummary = Summarize(draft)
        };
    }

    public static string Normalize(string? text) =>
        Regex.Replace((text ?? string.Empty).ToLowerInvariant(), @"[^\p{L}\p{N}]+", " ").Trim();

    private static bool TextMatches(string? actual, string? expected)
    {
        if (expected is null)
        {
            return actual is null;
        }

        if (actual is null)
        {
            return false;
        }

        var a = Normalize(actual);
        var e = Normalize(expected);
        return a == e
            || (e.Length >= 4 && a.Contains(e, StringComparison.Ordinal))
            || (a.Length >= 4 && e.Contains(a, StringComparison.Ordinal));
    }

    private static bool ItemsMatch(IReadOnlyList<ReceiptItem> actual, IReadOnlyList<ExpectedReceiptItem> expected)
    {
        if (actual.Count != expected.Count)
        {
            return false;
        }

        for (var index = 0; index < expected.Count; index++)
        {
            var a = actual[index];
            var e = expected[index];
            if (!TextMatches(a.Description, e.Description)
                || a.Quantity != e.Quantity
                || a.UnitPrice != e.UnitPrice
                || a.LineTotal != e.LineTotal)
            {
                return false;
            }
        }

        return true;
    }

    private static string Summarize(ReceiptDraft draft)
    {
        var total = draft.TotalPrice is null ? "–" : draft.TotalPrice.Value.ToString("0.00", CultureInfo.InvariantCulture);
        return $"{draft.Supplier ?? "–"} · {draft.Date ?? "–"} · {draft.Items.Count} Pos. · Summe {total} · {draft.Uncertainties.Count} Unklarheit(en)";
    }
}

internal sealed record ExplanationEvalRow(ExplanationFacts Facts, ExplanationResult Result, bool GuardPassed);

internal sealed record ReceiptEvalRun(
    IReadOnlyList<ReceiptEvalScore> Scores,
    IReadOnlyList<ExplanationEvalRow> Explanations,
    long TotalMs);

internal static class ReceiptEvalRunner
{
    public static async Task<ReceiptEvalRun> RunAsync(IAiProvider provider)
    {
        var samples = ReceiptEvalLoader.LoadAll();
        var service = new ReceiptExtractionService(provider);
        var explainer = new TrafficLightExplainer(provider);

        var stopwatch = Stopwatch.StartNew();
        var scores = new List<ReceiptEvalScore>();
        foreach (var sample in samples)
        {
            var result = await service.ExtractAsync(sample.Text);
            scores.Add(ReceiptEvalScorer.Score(sample, result));
        }

        var rows = new List<ExplanationEvalRow>();
        foreach (var facts in DemoFacts())
        {
            var result = await explainer.ExplainAsync(facts);
            var guardPassed = TrafficLightExplainer.ValidateAnswer(result.Text, facts) is null;
            rows.Add(new ExplanationEvalRow(facts, result, guardPassed));
        }

        stopwatch.Stop();
        return new ReceiptEvalRun(scores, rows, stopwatch.ElapsedMilliseconds);
    }

    /// <summary>Die drei Demo-Baustellen (Grün, Gelb, Rot) wie im Demo-Seed, rein aus Project + CostEntry berechnet.</summary>
    public static IReadOnlyList<ExplanationFacts> DemoFacts()
    {
        var created = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
        var epoch = DateTimeOffset.UnixEpoch;

        var green = new Project { Id = 1, Name = "PV-Anlage Neubau Ost", Customer = "Bau GmbH Ost", Budget = 12800m, PlannedHours = 120m, HourlyRate = 52m, CreatedAt = created };
        var greenEntries = new[]
        {
            CostEntry.CreateTime(1, "Cem", 32m, 52m, null, epoch),
            CostEntry.CreateMaterial(1, "Cem", 4200m, null, epoch),
            CostEntry.CreateTime(1, "Anna", 18m, 52m, null, epoch)
        };

        var yellow = new Project { Id = 2, Name = "Badsanierung Huber", Customer = "Familie Huber", Budget = 4500m, PlannedHours = 60m, HourlyRate = 45m, CreatedAt = created };
        var yellowEntries = new[]
        {
            CostEntry.CreateTime(2, "Anna", 40m, 45m, null, epoch),
            CostEntry.CreateMaterial(2, "Anna", 1650m, null, epoch),
            CostEntry.CreateTime(2, "Bernd", 8.5m, 45m, null, epoch)
        };

        var red = new Project { Id = 3, Name = "Altbausanierung Elektro", Customer = "Hausverwaltung Kern", Budget = 3200m, PlannedHours = 40m, HourlyRate = 48m, CreatedAt = created };
        var redEntries = new[]
        {
            CostEntry.CreateTime(3, "Anna", 38m, 48m, null, epoch),
            CostEntry.CreateMaterial(3, "Cem", 890m, null, epoch),
            CostEntry.CreateTime(3, "Cem", 24m, 48m, null, epoch)
        };

        return new[]
        {
            ExplanationFacts.From(green, MarginCalculator.Calculate(green, greenEntries)),
            ExplanationFacts.From(yellow, MarginCalculator.Calculate(yellow, yellowEntries)),
            ExplanationFacts.From(red, MarginCalculator.Calculate(red, redEntries))
        };
    }

    public static string BuildReport(string model, string baseUrl, ReceiptEvalRun run, DateTimeOffset executedAt)
    {
        var de = CultureInfo.GetCultureInfo("de-AT");
        string Pct(int hits, int total) => total == 0 ? "–" : (100.0 * hits / total).ToString("0.0", de) + " %";
        string Ms(int ms) => (ms / 1000.0).ToString("0.0", de) + " s";
        string Mark(bool? value) => value is null ? "–" : value.Value ? "ja" : "nein";

        var receipts = run.Scores.Where(score => !score.ExpectReject).ToList();
        var rejects = run.Scores.Where(score => score.ExpectReject).ToList();
        var receiptHits = receipts.Count(score => score.StrictHit);
        var rejectHits = rejects.Count(score => score.StrictHit);
        var schemaValid = receipts.Count(score => score.Success);
        var total = run.Scores.Count;

        int FieldHits(Func<ReceiptEvalScore, bool?> selector) => receipts.Count(score => selector(score) == true);
        var durations = receipts.Select(score => score.DurationMs).OrderBy(ms => ms).ToList();
        var median = durations.Count == 0 ? 0 : durations[durations.Count / 2];

        var sb = new StringBuilder();
        sb.AppendLine("# KI-Eval – Margeblick");
        sb.AppendLine();
        sb.AppendLine("Automatisch erzeugt durch den Live-Eval-Test (`MARGEBLICK_EVAL_LIVE=1`). Alle Werte sind gemessen, nichts ist geschätzt.");
        sb.AppendLine();
        sb.AppendLine($"- **Datum (UTC):** {executedAt:yyyy-MM-dd HH:mm}");
        sb.AppendLine($"- **Modell:** `{model}` über Ollama (`{baseUrl}`), Temperatur 0, JSON-Modus bei der Extraktion");
        sb.AppendLine($"- **Stichprobe:** {total} Mustertexte ({receipts.Count} Belege, {rejects.Count} Fangtest ohne Beleg)");
        sb.AppendLine($"- **Laufzeit gesamt:** {(run.TotalMs / 1000.0).ToString("0.0", de)} s · Median pro Beleg: {Ms(median)}");
        sb.AppendLine();
        sb.AppendLine("## Beleg-Extraktion");
        sb.AppendLine();
        sb.AppendLine("| Kennzahl | Ergebnis |");
        sb.AppendLine("| :--- | :--- |");
        sb.AppendLine($"| Strenger Treffer (alle Felder und Unklarheiten korrekt) | {receiptHits}/{receipts.Count} = {Pct(receiptHits, receipts.Count)} |");
        sb.AppendLine($"| Schema-konform (gültiges JSON nach Validator) | {schemaValid}/{receipts.Count} = {Pct(schemaValid, receipts.Count)} |");
        sb.AppendLine($"| Lieferant korrekt | {FieldHits(score => score.SupplierOk)}/{receipts.Count} = {Pct(FieldHits(score => score.SupplierOk), receipts.Count)} |");
        sb.AppendLine($"| Datum korrekt | {FieldHits(score => score.DateOk)}/{receipts.Count} = {Pct(FieldHits(score => score.DateOk), receipts.Count)} |");
        sb.AppendLine($"| Gesamtpreis korrekt | {FieldHits(score => score.TotalOk)}/{receipts.Count} = {Pct(FieldHits(score => score.TotalOk), receipts.Count)} |");
        sb.AppendLine($"| Positionen korrekt (Beschreibung, Menge, Einzelpreis, Positionssumme) | {FieldHits(score => score.ItemsOk)}/{receipts.Count} = {Pct(FieldHits(score => score.ItemsOk), receipts.Count)} |");
        sb.AppendLine($"| Unklarheiten korrekt | {FieldHits(score => score.UncertaintyOk)}/{receipts.Count} = {Pct(FieldHits(score => score.UncertaintyOk), receipts.Count)} |");
        if (rejects.Count > 0)
        {
            sb.AppendLine($"| Fangtest korrekt abgelehnt (kein Entwurf erfunden) | {rejectHits}/{rejects.Count} = {Pct(rejectHits, rejects.Count)} |");
        }

        sb.AppendLine($"| **Gesamt (inkl. Fangtest)** | **{receiptHits + rejectHits}/{total} = {Pct(receiptHits + rejectHits, total)}** |");
        sb.AppendLine();
        sb.AppendLine("### Einzelergebnisse");
        sb.AppendLine();
        sb.AppendLine("| Muster | Art | Schema | Lieferant | Datum | Summe | Positionen | Unklarheiten | Treffer | Dauer | Ergebnis |");
        sb.AppendLine("| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |");
        foreach (var score in run.Scores)
        {
            var kind = score.ExpectReject ? "Fangtest" : "Beleg";
            var schemaCell = score.ExpectReject ? "–" : score.Success ? "ja" : "nein";
            var resultCell = score.Error is null ? score.ActualSummary : $"{score.ActualSummary} ({score.Error})";
            sb.AppendLine($"| {score.Id} | {kind} | {schemaCell} | {Mark(score.SupplierOk)} | {Mark(score.DateOk)} | {Mark(score.TotalOk)} | {Mark(score.ItemsOk)} | {Mark(score.UncertaintyOk)} | {(score.StrictHit ? "ja" : "nein")} | {Ms(score.DurationMs)} | {Cell(resultCell)} |");
        }

        sb.AppendLine();
        sb.AppendLine("Legende: „Strenger Treffer“ = Schema gültig, Lieferant, Datum, Gesamtpreis, alle Positionen und Unklarheiten korrekt. Beschreibungen werden ohne Groß-/Kleinschreibung und Satzzeichen verglichen; Einheiten werden nicht bewertet. Beim Fangtest zählt nur die Ablehnung (Fallback) als Treffer.");
        sb.AppendLine();
        sb.AppendLine("## Ampel-Erklärung (3 Demo-Baustellen)");
        sb.AppendLine();
        sb.AppendLine("| Baustelle | Ampel | Kostenquote | Quelle | Fakten-Guard | Dauer | Erklärung |");
        sb.AppendLine("| :--- | :--- | :--- | :--- | :--- | :--- | :--- |");
        foreach (var row in run.Explanations)
        {
            var source = row.Result.FromAi ? "KI" : $"Vorlage ({(row.Result.FallbackReason ?? "Fallback")})";
            sb.AppendLine($"| {Cell(row.Facts.ProjectName)} | {TrafficLightExplainer.LightWord(row.Facts.TrafficLight)} | {row.Facts.CostRatioPercent.ToString("N1", de)} % | {Cell(source)} | {(row.GuardPassed ? "bestanden" : "nicht bestanden")} | {Ms(row.Result.DurationMs)} | {Cell(row.Result.Text)} |");
        }

        var aiExplanations = run.Explanations.Count(row => row.Result.FromAi);
        var guardOk = run.Explanations.Count(row => row.GuardPassed);
        sb.AppendLine();
        sb.AppendLine($"- **Vom Modell formuliert und vom Fakten-Guard akzeptiert:** {aiExplanations}/{run.Explanations.Count}");
        sb.AppendLine($"- **Faktenkonform (Guard bestanden, KI oder Vorlage):** {guardOk}/{run.Explanations.Count}");
        sb.AppendLine();
        sb.AppendLine("## Einordnung");
        sb.AppendLine();
        sb.AppendLine("- Die Stichprobe ist klein (10 Mustertexte, 3 Erklärungen). Sie ist ein Regressionstest und keine statistische Studie.");
        sb.AppendLine("- Nicht gemessen: echte Papierbelege, Scans oder Bilder (v1 ist Text-Paste) und andere Sprachen als Deutsch.");
        sb.AppendLine("- Der Fakten-Guard prüft, ob die Erklärung die Ampelfarbe nennt und keine Zahlen außerhalb der berechneten Kennzahlen enthält. Er prüft nicht die sprachliche Qualität.");
        sb.AppendLine();
        sb.AppendLine("## Reproduktion");
        sb.AppendLine();
        sb.AppendLine("```bash");
        sb.AppendLine($"MARGEBLICK_EVAL_LIVE=1 MARGEBLICK_AI_MODEL={model} dotnet test tests/Margeblick.Core.Tests/Margeblick.Core.Tests.csproj --filter \"Category=LiveEval\" --logger \"console;verbosity=detailed\"");
        sb.AppendLine("```");
        return sb.ToString();
    }

    public static string WriteReport(string model, string baseUrl, ReceiptEvalRun run, DateTimeOffset executedAt)
    {
        var root = FindRepoRoot();
        var docs = Path.Combine(root, "docs");
        Directory.CreateDirectory(docs);
        var path = Path.Combine(docs, $"ki-eval-{ModelSlug(model)}.md");
        File.WriteAllText(path, BuildReport(model, baseUrl, run, executedAt), new UTF8Encoding(false));
        return path;
    }

    public static string ModelSlug(string model)
    {
        var slug = model.Trim().ToLowerInvariant();
        if (slug.EndsWith(":latest", StringComparison.Ordinal))
        {
            slug = slug[..^":latest".Length];
        }

        slug = Regex.Replace(slug, "[^a-z0-9.]+", "-").Trim('-');
        return slug.Length == 0 ? "model" : slug;
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Margeblick.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repo-Wurzel (Margeblick.sln) nicht gefunden.");
    }

    private static string Cell(string? text) =>
        (text ?? string.Empty).Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
}
