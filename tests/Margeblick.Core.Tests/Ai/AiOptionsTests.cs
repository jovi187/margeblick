using Margeblick.Core.Ai;

namespace Margeblick.Core.Tests.Ai;

public class AiOptionsTests
{
    private static Func<string, string?> Env(params (string Key, string? Value)[] values)
    {
        var map = values.ToDictionary(entry => entry.Key, entry => entry.Value);
        return key => map.TryGetValue(key, out var value) ? value : null;
    }

    [Fact]
    public void Defaults_AreLocalOllama_WithLlama32_AndNoSecrets()
    {
        var options = AiOptions.FromEnvironment(Env());

        Assert.Equal("ollama", options.Provider);
        Assert.Equal("llama3.2:latest", options.Model);
        Assert.Equal("http://127.0.0.1:11434", options.BaseUrl);
        Assert.Equal(AiOptions.DefaultTimeoutSeconds, options.TimeoutSeconds);
        Assert.False(options.UseMock);
    }

    [Fact]
    public void EnvironmentValues_AreRead()
    {
        var values = new Dictionary<string, string?>
        {
            ["MARGEBLICK_AI_PROVIDER"] = " Mock ",
            ["MARGEBLICK_AI_MODEL"] = "qwen3.5:4b",
            ["OLLAMA_BASE_URL"] = "http://localhost:11435/",
            ["MARGEBLICK_AI_TIMEOUT_SECONDS"] = "240"
        };

        var options = AiOptions.FromEnvironment(key => values.GetValueOrDefault(key));

        Assert.True(options.UseMock);
        Assert.Equal("mock", options.Provider);
        Assert.Equal("qwen3.5:4b", options.Model);
        Assert.Equal("http://localhost:11435", options.BaseUrl);
        Assert.Equal(240, options.TimeoutSeconds);
    }

    [Theory]
    [InlineData("0", AiOptions.MinTimeoutSeconds)]
    [InlineData("-5", AiOptions.MinTimeoutSeconds)]
    [InlineData("9999", AiOptions.MaxTimeoutSeconds)]
    [InlineData("abc", AiOptions.DefaultTimeoutSeconds)]
    [InlineData(null, AiOptions.DefaultTimeoutSeconds)]
    public void Timeout_IsClampedOrFallsBackToDefault(string? raw, int expected)
    {
        var options = AiOptions.FromEnvironment(Env(
            ("MARGEBLICK_AI_TIMEOUT_SECONDS", raw),
            ("MARGEBLICK_AI_PROVIDER", "ollama")));

        Assert.Equal(expected, options.TimeoutSeconds);
    }

    [Fact]
    public void BlankValues_FallBackToDefaults()
    {
        var options = AiOptions.FromEnvironment(Env(
            ("MARGEBLICK_AI_PROVIDER", "  "),
            ("MARGEBLICK_AI_MODEL", " "),
            ("OLLAMA_BASE_URL", " ")));

        Assert.Equal("ollama", options.Provider);
        Assert.Equal("llama3.2:latest", options.Model);
        Assert.Equal("http://127.0.0.1:11434", options.BaseUrl);
    }
}
