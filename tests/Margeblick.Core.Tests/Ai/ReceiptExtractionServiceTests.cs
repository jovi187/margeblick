using Margeblick.Core.Ai;

namespace Margeblick.Core.Tests.Ai;

public class ReceiptExtractionServiceTests
{
    private const string SampleText = "Baumarkt Nord GmbH\nDatum: 14.03.2026\nKupferrohr 10 Stk 49,00 €\nGesamtbetrag 49,00 €";

    [Fact]
    public async Task ValidModelAnswer_ReturnsDraft_WithProviderMetadata()
    {
        var provider = new FakeAiProvider(_ => AiTestJson.ValidReceipt, "fake", "test-modell");
        var service = new ReceiptExtractionService(provider);

        var result = await service.ExtractAsync(SampleText);

        Assert.True(result.Success);
        Assert.Null(result.Error);
        Assert.Equal("Baumarkt Nord GmbH", result.Draft!.Supplier);
        Assert.Equal("fake", result.Provider);
        Assert.Equal("test-modell", result.Model);
        Assert.True(result.DurationMs >= 0);
    }

    [Fact]
    public async Task Prompt_ContainsReceiptText_Markers_AndJsonMode()
    {
        var provider = new FakeAiProvider(_ => AiTestJson.ValidReceipt);
        var service = new ReceiptExtractionService(provider);

        await service.ExtractAsync(SampleText);

        Assert.Equal(1, provider.Calls);
        Assert.True(provider.LastPrompt!.JsonMode);
        Assert.Contains("<<<BELEG>>>", provider.LastPrompt.UserPrompt);
        Assert.Contains("Kupferrohr 10 Stk 49,00 €", provider.LastPrompt.UserPrompt);
        Assert.Contains("totalPrice", provider.LastPrompt.SystemPrompt);
        Assert.Contains("uncertainties", provider.LastPrompt.SystemPrompt);
    }

    [Fact]
    public async Task InvalidJson_ReturnsFallbackFailure_WithoutDraft()
    {
        var provider = new FakeAiProvider(_ => "Entschuldigung, ich habe den Beleg nicht verstanden.");
        var service = new ReceiptExtractionService(provider);

        var result = await service.ExtractAsync(SampleText);

        Assert.False(result.Success);
        Assert.Null(result.Draft);
        Assert.NotNull(result.Error);
        Assert.Contains("verworfen", result.Error);
        Assert.Contains("nichts gebucht", result.Error);
    }

    [Fact]
    public async Task SchemaViolation_ReturnsFallbackFailure()
    {
        var provider = new FakeAiProvider(_ => "{\"supplier\":\"X\",\"items\":[]}");
        var service = new ReceiptExtractionService(provider);

        var result = await service.ExtractAsync(SampleText);

        Assert.False(result.Success);
        Assert.Null(result.Draft);
        Assert.Contains("Pflichtfeld", result.Error);
    }

    [Fact]
    public async Task ProviderError_ReturnsClearFailure()
    {
        var provider = new FakeAiProvider(_ => throw new AiProviderException("Das lokale KI-Modell ist nicht erreichbar."));
        var service = new ReceiptExtractionService(provider);

        var result = await service.ExtractAsync(SampleText);

        Assert.False(result.Success);
        Assert.Null(result.Draft);
        Assert.Equal("Das lokale KI-Modell ist nicht erreichbar.", result.Error);
    }

    [Fact]
    public async Task Timeout_ReturnsFailure()
    {
        var provider = new FakeAiProvider(_ => throw new OperationCanceledException());
        var service = new ReceiptExtractionService(provider);

        var result = await service.ExtractAsync(SampleText);

        Assert.False(result.Success);
        Assert.Contains("nicht rechtzeitig", result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EmptyText_Fails_WithoutCallingModel(string? text)
    {
        var provider = new FakeAiProvider(_ => AiTestJson.ValidReceipt);
        var service = new ReceiptExtractionService(provider);

        var result = await service.ExtractAsync(text);

        Assert.False(result.Success);
        Assert.Equal(0, provider.Calls);
    }

    [Fact]
    public async Task TooLongText_Fails_WithoutCallingModel()
    {
        var provider = new FakeAiProvider(_ => AiTestJson.ValidReceipt);
        var service = new ReceiptExtractionService(provider);

        var result = await service.ExtractAsync(new string('x', ReceiptJsonValidator.MaxTextLength + 1));

        Assert.False(result.Success);
        Assert.Equal(0, provider.Calls);
    }

    [Fact]
    public async Task MockProvider_ReturnsValidDemoDraft_Offline()
    {
        var service = new ReceiptExtractionService(new MockAiProvider());

        var result = await service.ExtractAsync(SampleText);

        Assert.True(result.Success);
        Assert.Equal("mock", result.Provider);
        Assert.Equal("Baumarkt Nord GmbH", result.Draft!.Supplier);
        Assert.Equal(3, result.Draft.Items.Count);
    }
}
