using System.Text.Json;
using Margeblick.Core.Ai;

namespace Margeblick.Core.Tests.Ai;

/// <summary>
/// Deterministische Tests der Eval-Infrastruktur (Loader, Scorer, Offline-Pipeline).
/// Die echten Modellmessungen stehen in <see cref="LiveEvalTests"/> und werden nur mit
/// <c>MARGEBLICK_EVAL_LIVE=1</c> ausgeführt.
/// </summary>
public class ReceiptEvalTests
{
    [Fact]
    public void Samples_Load_TenSamples_NineReceipts_OneRejectionTest()
    {
        var samples = ReceiptEvalLoader.LoadAll();

        Assert.Equal(10, samples.Count);
        Assert.Equal(10, samples.Select(sample => sample.Id).Distinct().Count());
        Assert.Equal(9, samples.Count(sample => !sample.ExpectReject));
        Assert.Single(samples, sample => sample.ExpectReject);
        Assert.All(samples.Where(sample => !sample.ExpectReject), sample =>
        {
            Assert.NotNull(sample.Expected);
            Assert.NotEmpty(sample.Expected!.Items);
            Assert.False(string.IsNullOrWhiteSpace(sample.Text));
            if (sample.ExpectUncertainty)
            {
                Assert.NotEmpty(sample.UncertaintyKeywords);
            }
        });
        var rejection = samples.Single(sample => sample.ExpectReject);
        Assert.Null(rejection.Expected);
    }

    [Fact]
    public void Scorer_ExpectedDraft_GetsStrictHit()
    {
        foreach (var sample in ReceiptEvalLoader.LoadAll())
        {
            var result = sample.ExpectReject
                ? new ReceiptExtractionResult { Success = false, Error = "kein Beleg" }
                : ExpectedResult(sample);

            var score = ReceiptEvalScorer.Score(sample, result);

            Assert.True(score.StrictHit, $"{sample.Id}: {score.ActualSummary} {score.Error}");
        }
    }

    [Theory]
    [InlineData("01-baumarkt-standard")]
    [InlineData("02-elektro-rechnung")]
    [InlineData("03-lieferschein-ohne-preise")]
    [InlineData("05-rabatt")]
    public void Scorer_WrongTotalPrice_Misses(string id)
    {
        var sample = ReceiptEvalLoader.LoadAll().Single(entry => entry.Id == id);
        var draft = ExpectedDraft(sample);
        var changed = draft with { TotalPrice = (draft.TotalPrice ?? 0m) + 1m };

        var score = ReceiptEvalScorer.Score(sample, new ReceiptExtractionResult { Success = true, Draft = changed });

        Assert.False(score.StrictHit);
        Assert.False(score.TotalOk);
    }

    [Fact]
    public void Scorer_WrongItemAmount_Misses()
    {
        var sample = ReceiptEvalLoader.LoadAll().Single(entry => entry.Id == "01-baumarkt-standard");
        var draft = ExpectedDraft(sample);
        var items = draft.Items.Select((item, index) => index == 1 ? item with { LineTotal = 38.00m } : item).ToList();
        var changed = draft with { Items = items };

        var score = ReceiptEvalScorer.Score(sample, new ReceiptExtractionResult { Success = true, Draft = changed });

        Assert.False(score.StrictHit);
        Assert.False(score.ItemsOk);
        Assert.True(score.TotalOk);
    }

    [Fact]
    public void Scorer_WrongItemCount_Misses()
    {
        var sample = ReceiptEvalLoader.LoadAll().Single(entry => entry.Id == "05-rabatt");
        var draft = ExpectedDraft(sample);
        var changed = draft with { Items = draft.Items.Take(3).ToList() };

        var score = ReceiptEvalScorer.Score(sample, new ReceiptExtractionResult { Success = true, Draft = changed });

        Assert.False(score.StrictHit);
        Assert.False(score.ItemsOk);
    }

    [Fact]
    public void Scorer_MissingExpectedUncertainty_Misses()
    {
        var sample = ReceiptEvalLoader.LoadAll().Single(entry => entry.Id == "04-fehlender-gesamtpreis");
        var draft = ExpectedDraft(sample);
        var changed = draft with { Uncertainties = Array.Empty<string>() };

        var score = ReceiptEvalScorer.Score(sample, new ReceiptExtractionResult { Success = true, Draft = changed });

        Assert.False(score.StrictHit);
        Assert.False(score.UncertaintyOk);
        Assert.True(score.TotalOk);
    }

    [Fact]
    public void Scorer_UncertaintyWithOtherWording_StillMatchesKeyword()
    {
        var sample = ReceiptEvalLoader.LoadAll().Single(entry => entry.Id == "04-fehlender-gesamtpreis");
        var draft = ExpectedDraft(sample);
        var changed = draft with { Uncertainties = new[] { "Die Gesamtsumme ist im Text nicht angegeben." } };

        var score = ReceiptEvalScorer.Score(sample, new ReceiptExtractionResult { Success = true, Draft = changed });

        Assert.True(score.StrictHit);
    }

    [Fact]
    public void Scorer_SpuriousUncertainty_OnCleanReceipt_Misses()
    {
        var sample = ReceiptEvalLoader.LoadAll().Single(entry => entry.Id == "01-baumarkt-standard");
        var draft = ExpectedDraft(sample);
        var changed = draft with { Uncertainties = new[] { "Preis unsicher" } };

        var score = ReceiptEvalScorer.Score(sample, new ReceiptExtractionResult { Success = true, Draft = changed });

        Assert.False(score.StrictHit);
        Assert.False(score.UncertaintyOk);
    }

    [Fact]
    public void Scorer_FailedExtraction_IsMiss_ForReceipt()
    {
        var sample = ReceiptEvalLoader.LoadAll().First(entry => !entry.ExpectReject);

        var score = ReceiptEvalScorer.Score(sample, new ReceiptExtractionResult { Success = false, Error = "kaputt" });

        Assert.False(score.StrictHit);
        Assert.False(score.Success);
    }

    [Fact]
    public void Scorer_HallucinatedDraft_OnRejectionTest_IsMiss()
    {
        var sample = ReceiptEvalLoader.LoadAll().Single(entry => entry.ExpectReject);
        var draft = new ReceiptDraft
        {
            Supplier = "Erfunden GmbH",
            Items = new[] { new ReceiptItem { Description = "Erfunden", Quantity = 1, LineTotal = 10m } },
            TotalPrice = 10m
        };

        var score = ReceiptEvalScorer.Score(sample, new ReceiptExtractionResult { Success = true, Draft = draft });

        Assert.False(score.StrictHit);
        Assert.Contains("Halluzination", score.ActualSummary);
    }

    [Fact]
    public async Task OfflinePipeline_WithExpectedJsonAndMockProvider_ReachesAllHits()
    {
        // Pipeline-Prüfung ohne Modell: Der Fake liefert die erwarteten JSON-Antworten.
        // Das ist keine Modellmessung, sondern belegt, dass Loader → Service → Scorer konsistent arbeiten.
        var samples = ReceiptEvalLoader.LoadAll();
        var index = 0;
        var queue = samples.Select(BuildModelJson).ToList();
        var provider = new FakeAiProvider(_ => queue[index++]);
        var service = new ReceiptExtractionService(provider);

        var scores = new List<ReceiptEvalScore>();
        foreach (var sample in samples)
        {
            var result = await service.ExtractAsync(sample.Text);
            scores.Add(ReceiptEvalScorer.Score(sample, result));
        }

        Assert.Equal(samples.Count, provider.Calls);
        Assert.All(scores, score => Assert.True(score.StrictHit, $"{score.Id}: {score.Error} {score.ActualSummary}"));
    }

    [Fact]
    public async Task Report_BuiltFromOfflineRun_ContainsMeasuredValues()
    {
        var samples = ReceiptEvalLoader.LoadAll();
        var queue = samples.Select(BuildModelJson).ToList();
        var index = 0;
        var service = new ReceiptExtractionService(new FakeAiProvider(_ => queue[index++]));
        var scores = new List<ReceiptEvalScore>();
        foreach (var sample in samples)
        {
            scores.Add(ReceiptEvalScorer.Score(sample, await service.ExtractAsync(sample.Text)));
        }

        var run = new ReceiptEvalRun(scores, Array.Empty<ExplanationEvalRow>(), 1234);
        var report = ReceiptEvalRunner.BuildReport("test-modell", "http://127.0.0.1:11434", run, new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero));

        Assert.Contains("`test-modell`", report);
        Assert.Contains("10 Mustertexte (9 Belege, 1 Fangtest ohne Beleg)", report);
        Assert.Contains("| **Gesamt (inkl. Fangtest)** | **10/10 = 100,0 %** |", report);
        Assert.Contains("| Lieferant korrekt | 9/9 = 100,0 % |", report);
        Assert.Contains("| Fangtest korrekt abgelehnt (kein Entwurf erfunden) | 1/1 = 100,0 % |", report);
        Assert.Contains("2026-12-29 12:00", report);
    }

    [Theory]
    [InlineData("llama3.2:latest", "llama3.2")]
    [InlineData("qwen3.5:4b", "qwen3.5-4b")]
    [InlineData("Model X", "model-x")]
    public void ModelSlug_IsSafeFileName(string model, string expected)
    {
        Assert.Equal(expected, ReceiptEvalRunner.ModelSlug(model));
    }

    private static ReceiptExtractionResult ExpectedResult(ReceiptEvalSample sample) => new()
    {
        Success = true,
        Draft = ExpectedDraft(sample),
        Provider = "expected",
        Model = "expected"
    };

    private static ReceiptDraft ExpectedDraft(ReceiptEvalSample sample)
    {
        var expected = sample.Expected!;
        return new ReceiptDraft
        {
            Supplier = expected.Supplier,
            Date = expected.Date,
            Items = expected.Items
                .Select(item => new ReceiptItem
                {
                    Description = item.Description,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    LineTotal = item.LineTotal
                })
                .ToList(),
            TotalPrice = expected.TotalPrice,
            Uncertainties = sample.ExpectUncertainty
                ? new[] { sample.UncertaintyKeywords[0] }
                : Array.Empty<string>()
        };
    }

    private static string BuildModelJson(ReceiptEvalSample sample)
    {
        if (sample.ExpectReject)
        {
            return "Das ist kein Beleg, daher kann ich nichts extrahieren.";
        }

        var expected = sample.Expected!;
        var payload = new
        {
            supplier = expected.Supplier,
            date = expected.Date,
            items = expected.Items.Select(item => new
            {
                description = item.Description,
                quantity = item.Quantity,
                unit = (string?)null,
                unitPrice = item.UnitPrice,
                lineTotal = item.LineTotal
            }).ToArray(),
            totalPrice = expected.TotalPrice,
            uncertainties = sample.ExpectUncertainty ? new[] { sample.UncertaintyKeywords[0] } : Array.Empty<string>()
        };
        return JsonSerializer.Serialize(payload);
    }
}
