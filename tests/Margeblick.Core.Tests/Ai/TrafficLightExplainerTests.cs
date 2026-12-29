using Margeblick.Core.Ai;
using Margeblick.Core.Calculation;
using Margeblick.Core.Models;

namespace Margeblick.Core.Tests.Ai;

public class TrafficLightExplainerTests
{
    private static (Project Project, ProjectMetrics Metrics) YellowProject()
    {
        var project = new Project
        {
            Id = 2,
            Name = "Badsanierung Huber",
            Customer = "Familie Huber",
            Budget = 4500m,
            PlannedHours = 60m,
            HourlyRate = 45m,
            CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)
        };
        var entries = new[]
        {
            CostEntry.CreateTime(2, "Anna", 40m, 45m, null, DateTimeOffset.UnixEpoch),
            CostEntry.CreateMaterial(2, "Anna", 1650m, null, DateTimeOffset.UnixEpoch),
            CostEntry.CreateTime(2, "Bernd", 8.5m, 45m, null, DateTimeOffset.UnixEpoch)
        };
        return (project, MarginCalculator.Calculate(project, entries));
    }

    private static (Project Project, ProjectMetrics Metrics) RedProject()
    {
        var project = new Project
        {
            Id = 3,
            Name = "Altbausanierung Elektro",
            Customer = null,
            Budget = 3200m,
            PlannedHours = 40m,
            HourlyRate = 48m,
            CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)
        };
        var entries = new[]
        {
            CostEntry.CreateTime(3, "Anna", 38m, 48m, null, DateTimeOffset.UnixEpoch),
            CostEntry.CreateMaterial(3, "Cem", 890m, null, DateTimeOffset.UnixEpoch),
            CostEntry.CreateTime(3, "Cem", 24m, 48m, null, DateTimeOffset.UnixEpoch)
        };
        return (project, MarginCalculator.Calculate(project, entries));
    }

    [Fact]
    public void Facts_AreBuiltFromMetricsOnly()
    {
        var (project, metrics) = YellowProject();

        var facts = ExplanationFacts.From(project, metrics);

        Assert.Equal(2, facts.ProjectId);
        Assert.Equal("Badsanierung Huber", facts.ProjectName);
        Assert.Equal(4500m, facts.Budget);
        Assert.Equal(60m, facts.PlannedHours);
        Assert.Equal(45m, facts.HourlyRate);
        Assert.Equal(48.5m, facts.HoursLogged);
        Assert.Equal(3832.50m, facts.TotalCost);
        Assert.Equal(85.2m, facts.CostRatioPercent);
        Assert.Equal(667.50m, facts.MarginEuro);
        Assert.Equal(14.8m, facts.MarginPercent);
        Assert.Equal(TrafficLight.Yellow, facts.TrafficLight);
        Assert.False(facts.OverPlannedHours);
    }

    [Fact]
    public void Fallback_ContainsOnlyRealNumbers_ForYellow()
    {
        var (project, metrics) = YellowProject();
        var facts = ExplanationFacts.From(project, metrics);

        var text = TrafficLightExplainer.BuildFallback(facts);

        Assert.Contains("Gelb", text);
        Assert.Contains("85,2 %", text);
        Assert.Contains("3.832,50 €", text);
        Assert.Contains("4.500,00 €", text);
        Assert.Contains("667,50 €", text);
        Assert.Contains("14,8 %", text);
        Assert.Contains("2.182,50 €", text);
        Assert.Contains("1.650,00 €", text);
        Assert.Contains("48,5 h von 60 h", text);
        Assert.Empty(TrafficLightExplainer.FindUnknownNumbers(text, facts.AllowedNumbers()));
        Assert.Null(TrafficLightExplainer.ValidateAnswer(text, facts));
    }

    [Fact]
    public void Fallback_ForRed_MentionsOverBudget_AndOverPlannedHours()
    {
        var (project, metrics) = RedProject();
        var facts = ExplanationFacts.From(project, metrics);

        var text = TrafficLightExplainer.BuildFallback(facts);

        Assert.Contains("Rot", text);
        Assert.Contains("120,8 %", text);
        Assert.Contains("über Budget", text);
        Assert.Contains("Stunden über Plan", text);
        Assert.Contains("62 h statt 40 h", text);
        Assert.Empty(TrafficLightExplainer.FindUnknownNumbers(text, facts.AllowedNumbers()));
    }

    [Fact]
    public async Task AiAnswer_WithFactsOnly_IsUsed()
    {
        var (project, metrics) = YellowProject();
        var facts = ExplanationFacts.From(project, metrics);
        var provider = new FakeAiProvider(_ => "Die Ampel steht auf Gelb: Die Kostenquote beträgt 85,2 % (3.832,50 € von 4.500,00 € Budget). Die Marge liegt bei 667,50 € (14,8 %).");
        var explainer = new TrafficLightExplainer(provider);

        var result = await explainer.ExplainAsync(facts);

        Assert.True(result.FromAi);
        Assert.Null(result.FallbackReason);
        Assert.Contains("Gelb", result.Text);
        Assert.Equal("fake", result.Provider);
    }

    [Fact]
    public async Task Prompt_ContainsOnlyRealNumbers()
    {
        var (project, metrics) = YellowProject();
        var facts = ExplanationFacts.From(project, metrics);
        var provider = new FakeAiProvider(_ => "Die Ampel steht auf Gelb, die Kostenquote beträgt 85,2 %.");
        var explainer = new TrafficLightExplainer(provider);

        await explainer.ExplainAsync(facts);

        var prompt = provider.LastPrompt!;
        Assert.False(prompt.JsonMode);
        Assert.Contains("ampelfarbe: Gelb", prompt.UserPrompt);
        Assert.Contains("kostenquoteProzent: 85,2 %", prompt.UserPrompt);
        Assert.Contains("gesamtkostenEuro: 3.832,50 €", prompt.UserPrompt);
        Assert.Contains("margeEuro: 667,50 €", prompt.UserPrompt);
    }

    [Fact]
    public async Task AiAnswer_WithInventedNumber_FallsBackToTemplate()
    {
        var (project, metrics) = YellowProject();
        var facts = ExplanationFacts.From(project, metrics);
        var provider = new FakeAiProvider(_ => "Die Ampel steht auf Gelb: Die Kostenquote beträgt 85,2 %, es fehlen nur noch 550,00 € bis zum Budget.");
        var explainer = new TrafficLightExplainer(provider);

        var result = await explainer.ExplainAsync(facts);

        Assert.False(result.FromAi);
        Assert.Contains("nicht belegte Zahlen", result.FallbackReason);
        Assert.Contains("550,00", result.FallbackReason);
        Assert.Equal(TrafficLightExplainer.BuildFallback(facts), result.Text);
    }

    [Fact]
    public async Task AiAnswer_WithoutLightColor_FallsBackToTemplate()
    {
        var (project, metrics) = YellowProject();
        var facts = ExplanationFacts.From(project, metrics);
        var provider = new FakeAiProvider(_ => "Die Kostenquote beträgt 85,2 % und die Marge liegt bei 667,50 €.");
        var explainer = new TrafficLightExplainer(provider);

        var result = await explainer.ExplainAsync(facts);

        Assert.False(result.FromAi);
        Assert.Contains("Ampelfarbe", result.FallbackReason);
    }

    [Fact]
    public async Task AiAnswer_Empty_FallsBackToTemplate()
    {
        var (project, metrics) = YellowProject();
        var facts = ExplanationFacts.From(project, metrics);
        var provider = new FakeAiProvider(_ => "   ");
        var explainer = new TrafficLightExplainer(provider);

        var result = await explainer.ExplainAsync(facts);

        Assert.False(result.FromAi);
        Assert.Contains("zu kurz", result.FallbackReason);
    }

    [Fact]
    public async Task ProviderError_FallsBackToTemplate()
    {
        var (project, metrics) = YellowProject();
        var facts = ExplanationFacts.From(project, metrics);
        var provider = new FakeAiProvider(_ => throw new AiProviderException("Ollama nicht erreichbar."));
        var explainer = new TrafficLightExplainer(provider);

        var result = await explainer.ExplainAsync(facts);

        Assert.False(result.FromAi);
        Assert.Equal("Ollama nicht erreichbar.", result.FallbackReason);
        Assert.Equal(TrafficLightExplainer.BuildFallback(facts), result.Text);
    }

    [Theory]
    [InlineData("Die Ampel ist Grün: 40,0 % Kostenquote, Marge 2.700,00 €.", 0)]
    [InlineData("Die Ampel ist Rot, die Marge beträgt −666,00 € (minus 20,8 %).", 0)]
    [InlineData("Die Ampel ist Gelb: 3.832,50 € von 4.500,00 €, Marge 667,50 €.", 0)]
    [InlineData("Die Ampel ist Gelb: 3,832.50 € von 4,500.00 €.", 0)]
    [InlineData("Die Ampel ist Gelb und die Kostenquote beträgt 85,2 %, also 999,00 € zu viel.", 2)]
    public void FindUnknownNumbers_AcceptsGermanFormats_AndFlagsInventedValues(string text, int unknownCountMode)
    {
        var allowed = new[] { 40.0m, 85.2m, 2700m, 3832.50m, 4500m, 667.50m, -666m, 20.8m, -20.8m, 80m, 100m };

        var unknown = TrafficLightExplainer.FindUnknownNumbers(text, allowed);

        if (unknownCountMode == 0)
        {
            Assert.Empty(unknown);
        }
        else
        {
            Assert.NotEmpty(unknown);
            Assert.Contains("999,00", unknown);
        }
    }

    [Fact]
    public void ValidateAnswer_AllowsHeadroomNumbers_FromFacts()
    {
        var (project, metrics) = YellowProject();
        var facts = ExplanationFacts.From(project, metrics);
        // 80 % von 4.500 € = 3.600 €; 3.832,50 € liegen 232,50 € darüber – diese Zahl steht nicht in den Fakten.
        const string text = "Die Ampel steht auf Gelb: Die Kostenquote liegt bei 85,2 %, also 232,50 € über der 80-Prozent-Schwelle.";

        var rejection = TrafficLightExplainer.ValidateAnswer(text, facts);

        Assert.NotNull(rejection);
        Assert.Contains("232,50", rejection);
    }

    [Fact]
    public void ValidateAnswer_RejectsTooLongAnswer()
    {
        var (project, metrics) = YellowProject();
        var facts = ExplanationFacts.From(project, metrics);
        var text = "Gelb: " + new string('x', TrafficLightExplainer.MaxLength);

        var rejection = TrafficLightExplainer.ValidateAnswer(text, facts);

        Assert.Contains("zu lang", rejection);
    }
}
