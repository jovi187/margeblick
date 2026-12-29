using System.Net.Http;
using Margeblick.Core.Ai;

namespace Margeblick.Core.Tests.Ai;

/// <summary>
/// Echter Eval-Lauf gegen das lokale Ollama-Modell. Wird nur ausgeführt, wenn
/// <c>MARGEBLICK_EVAL_LIVE=1</c> gesetzt ist, und schreibt den gemessenen Bericht nach
/// <c>docs/ki-eval-&lt;modell&gt;.md</c>. Ohne diese Variable ist der Test ein No-Op.
/// </summary>
public class LiveEvalTests
{
    [Fact]
    [Trait("Category", "LiveEval")]
    public async Task LiveEval_AgainstConfiguredOllamaModel_WritesReport()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("MARGEBLICK_EVAL_LIVE"), "1", StringComparison.Ordinal))
        {
            return;
        }

        var options = AiOptions.FromEnvironment();
        Assert.False(options.UseMock, "Für den Live-Eval muss MARGEBLICK_AI_PROVIDER=ollama sein.");
        Assert.StartsWith("http", options.BaseUrl, StringComparison.OrdinalIgnoreCase);

        using var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        var provider = new OllamaAiProvider(httpClient, options);
        var executedAt = DateTimeOffset.UtcNow;

        var run = await ReceiptEvalRunner.RunAsync(provider);
        var path = ReceiptEvalRunner.WriteReport(options.Model, options.BaseUrl, run, executedAt);
        var report = ReceiptEvalRunner.BuildReport(options.Model, options.BaseUrl, run, executedAt);

        Console.WriteLine(report);

        Assert.Equal(10, run.Scores.Count);
        Assert.Equal(9, run.Scores.Count(score => !score.ExpectReject));
        Assert.Equal(3, run.Explanations.Count);
        Assert.True(File.Exists(path), $"Bericht nicht gefunden: {path}");
        Assert.Contains(options.Model, File.ReadAllText(path));
    }
}
