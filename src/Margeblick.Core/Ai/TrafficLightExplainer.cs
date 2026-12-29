using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Margeblick.Core.Calculation;
using Margeblick.Core.Models;

namespace Margeblick.Core.Ai;

/// <summary>Alle real berechneten Kennzahlen einer Baustelle, aus denen die Ampel-Erklärung entsteht.</summary>
public sealed record ExplanationFacts
{
    public long ProjectId { get; init; }

    public string ProjectName { get; init; } = string.Empty;

    public TrafficLight TrafficLight { get; init; }

    public string TrafficLabel { get; init; } = string.Empty;

    public decimal Budget { get; init; }

    public decimal PlannedHours { get; init; }

    public decimal HourlyRate { get; init; }

    public decimal HoursLogged { get; init; }

    public decimal HoursVariance { get; init; }

    public bool OverPlannedHours { get; init; }

    public decimal LaborCost { get; init; }

    public decimal MaterialCost { get; init; }

    public decimal TotalCost { get; init; }

    public decimal CostRatioPercent { get; init; }

    public decimal MarginEuro { get; init; }

    public decimal MarginPercent { get; init; }

    /// <summary>Baut die Fakten ausschließlich aus Projekt und den vom <see cref="MarginCalculator"/> berechneten Kennzahlen.</summary>
    public static ExplanationFacts From(Project project, ProjectMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(metrics);

        return new ExplanationFacts
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            TrafficLight = metrics.TrafficLight,
            TrafficLabel = metrics.TrafficLabel,
            Budget = metrics.Budget,
            PlannedHours = project.PlannedHours,
            HourlyRate = project.HourlyRate,
            HoursLogged = metrics.HoursLogged,
            HoursVariance = metrics.HoursVariance,
            OverPlannedHours = metrics.OverPlannedHours,
            LaborCost = metrics.LaborCost,
            MaterialCost = metrics.MaterialCost,
            TotalCost = metrics.TotalCost,
            CostRatioPercent = metrics.CostRatioPercent,
            MarginEuro = metrics.MarginEuro,
            MarginPercent = metrics.MarginPercent
        };
    }

    /// <summary>Zahlen, die in einer Erklärung vorkommen dürfen: nur diese Fakten plus die Ampelschwellen 80 % und 100 %.</summary>
    public IReadOnlyList<decimal> AllowedNumbers()
    {
        var values = new List<decimal>
        {
            Budget, PlannedHours, HourlyRate, HoursLogged, HoursVariance, Math.Abs(HoursVariance),
            LaborCost, MaterialCost, TotalCost, CostRatioPercent,
            MarginEuro, Math.Abs(MarginEuro), MarginPercent, Math.Abs(MarginPercent),
            MarginCalculator.GreenMaxPercent, MarginCalculator.YellowMaxPercent
        };
        return values.Distinct().ToList();
    }
}

/// <summary>Ergebnis der Ampel-Erklärung. <see cref="FromAi"/> ist false, wenn die deterministische Vorlage verwendet wurde.</summary>
public sealed record ExplanationResult(string Text, bool FromAi, string? FallbackReason, string Provider, string Model, int DurationMs);

/// <summary>
/// Faktenbasierte Ampel-Erklärung: Das Modell bekommt nur die realen Kennzahlen. Die Antwort wird
/// geprüft (Ampelfarbe genannt, keine nicht belegten Zahlen, Länge begrenzt). Schlägt die Prüfung
/// oder der Modellaufruf fehl, wird eine deterministische Vorlage aus denselben Kennzahlen geliefert.
/// </summary>
public sealed partial class TrafficLightExplainer
{
    public const int MinLength = 20;
    public const int MaxLength = 700;

    /// <summary>De-AT-Zahlenformat (Komma dezimal, Punkt als Tausender) – plattformunabhängig festgelegt.</summary>
    internal static readonly NumberFormatInfo DeAtFormat = CreateDeAtFormat();

    private readonly IAiProvider _provider;

    public TrafficLightExplainer(IAiProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _provider = provider;
    }

    public async Task<ExplanationResult> ExplainAsync(ExplanationFacts facts, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var raw = await _provider
                .CompleteAsync(new AiPrompt(AiPrompts.ExplanationSystem, AiPrompts.BuildExplanationUser(facts), JsonMode: false), cancellationToken)
                .ConfigureAwait(false);
            var text = NormalizeAnswer(raw);
            var rejection = ValidateAnswer(text, facts);
            if (rejection is not null)
            {
                return Fallback(facts, rejection, stopwatch);
            }

            return new ExplanationResult(text, true, null, _provider.ProviderName, _provider.ModelName, (int)stopwatch.ElapsedMilliseconds);
        }
        catch (AiProviderException ex)
        {
            return Fallback(facts, ex.Message, stopwatch);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Fallback(facts, "Das KI-Modell hat nicht rechtzeitig geantwortet.", stopwatch);
        }
    }

    /// <summary>Deutsches Ampelfarb-Wort.</summary>
    public static string LightWord(TrafficLight light) => light switch
    {
        TrafficLight.Green => "Grün",
        TrafficLight.Yellow => "Gelb",
        TrafficLight.Red => "Rot",
        _ => throw new ArgumentOutOfRangeException(nameof(light), light, "Unbekannte Ampel.")
    };

    /// <summary>Deterministische Erklärung, die ausschließlich die übergebenen Kennzahlen nennt.</summary>
    public static string BuildFallback(ExplanationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var light = LightWord(facts.TrafficLight);
        var threshold = facts.TrafficLight switch
        {
            TrafficLight.Green => "Das liegt höchstens bei 80,0 % – der Auftrag ist im Budget.",
            TrafficLight.Yellow => "Das liegt über 80,0 % und höchstens bei 100,0 % – das Budget ist fast verbraucht.",
            _ => "Das liegt über 100,0 % – der Auftrag ist über Budget."
        };
        var hours = facts.OverPlannedHours
            ? $"Gebucht sind {FormatHours(facts.HoursLogged)} statt {FormatHours(facts.PlannedHours)} geplant (Stunden über Plan)."
            : $"Gebucht sind {FormatHours(facts.HoursLogged)} von {FormatHours(facts.PlannedHours)}.";

        return $"{light}: Die Kostenquote liegt bei {FormatPercent(facts.CostRatioPercent)} "
            + $"({FormatEuro(facts.TotalCost)} von {FormatEuro(facts.Budget)} Budget). {threshold} "
            + $"Marge: {FormatEuro(facts.MarginEuro)} ({FormatPercent(facts.MarginPercent)}). "
            + $"Personalkosten {FormatEuro(facts.LaborCost)}, Materialkosten {FormatEuro(facts.MaterialCost)}. {hours}";
    }

    /// <summary>Prüft eine Modell-Antwort gegen die Fakten. Liefert null, wenn alles passt, sonst den Ablehnungsgrund.</summary>
    public static string? ValidateAnswer(string? answer, ExplanationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var text = NormalizeAnswer(answer);
        if (text.Length < MinLength)
        {
            return "Die KI-Antwort war zu kurz.";
        }

        if (text.Length > MaxLength)
        {
            return "Die KI-Antwort war zu lang.";
        }

        if (!MentionsLight(text, facts.TrafficLight))
        {
            return $"Die KI-Antwort nannte die Ampelfarbe „{LightWord(facts.TrafficLight)}“ nicht.";
        }

        var unknown = FindUnknownNumbers(text, facts.AllowedNumbers());
        if (unknown.Count > 0)
        {
            return $"Die KI-Antwort enthielt nicht belegte Zahlen ({string.Join(", ", unknown.Take(3))}).";
        }

        return null;
    }

    /// <summary>Findet Zahlen in einem Text, die nicht in der erlaubten Menge enthalten sind.</summary>
    public static IReadOnlyList<string> FindUnknownNumbers(string? text, IEnumerable<decimal> allowed)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<string>();
        }

        var allowedSet = new HashSet<decimal>(allowed);
        var unknown = new List<string>();
        foreach (Match match in NumberPattern().Matches(text))
        {
            var token = match.Value;
            if (Interpretations(token).Any(allowedSet.Contains))
            {
                continue;
            }

            if (!unknown.Contains(token))
            {
                unknown.Add(token);
            }
        }

        return unknown;
    }

    internal static string NormalizeAnswer(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var text = Regex.Replace(raw.Trim(), @"\s+", " ");
        return text.Trim('"', '„', '“', '\'', ' ');
    }

    private static bool MentionsLight(string text, TrafficLight light)
    {
        var word = LightWord(light);
        return Regex.IsMatch(text, $@"\b{word}\w*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static IEnumerable<decimal> Interpretations(string token)
    {
        var value = token.Replace('−', '-').Replace('–', '-').Trim();
        if (value.Length == 0)
        {
            yield break;
        }

        var hasComma = value.Contains(',');
        var hasDot = value.Contains('.');

        if (!hasComma && !hasDot)
        {
            if (TryParse(value, out var plain))
            {
                yield return plain;
            }

            yield break;
        }

        if (hasComma && !hasDot)
        {
            if (TryParse(value.Replace(',', '.'), out var decimalComma))
            {
                yield return decimalComma;
            }

            if (TryParse(value.Replace(",", string.Empty), out var thousandsComma))
            {
                yield return thousandsComma;
            }

            yield break;
        }

        if (hasDot && !hasComma)
        {
            if (TryParse(value, out var decimalPoint))
            {
                yield return decimalPoint;
            }

            if (TryParse(value.Replace(".", string.Empty), out var thousandsPoint))
            {
                yield return thousandsPoint;
            }

            yield break;
        }

        if (TryParse(value.Replace(".", string.Empty).Replace(',', '.'), out var german))
        {
            yield return german;
        }

        if (TryParse(value.Replace(",", string.Empty), out var english))
        {
            yield return english;
        }
    }

    private static bool TryParse(string value, out decimal result) =>
        decimal.TryParse(
            value,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out result);

    private ExplanationResult Fallback(ExplanationFacts facts, string reason, Stopwatch stopwatch) => new(
        BuildFallback(facts),
        false,
        reason,
        _provider.ProviderName,
        _provider.ModelName,
        (int)stopwatch.ElapsedMilliseconds);

    private static NumberFormatInfo CreateDeAtFormat()
    {
        var format = (NumberFormatInfo)CultureInfo.GetCultureInfo("de-AT").NumberFormat.Clone();
        format.NumberDecimalSeparator = ",";
        format.NumberGroupSeparator = ".";
        return format;
    }

    internal static string FormatEuro(decimal value) => value.ToString("N2", DeAtFormat) + " €";

    internal static string FormatPercent(decimal value) => value.ToString("N1", DeAtFormat) + " %";

    internal static string FormatHours(decimal value) => value.ToString("0.##", DeAtFormat) + " h";

    [GeneratedRegex(@"(?<![\p{L}\d])[+\-−–]?\d+(?:[.,]\d+)*", RegexOptions.CultureInvariant)]
    private static partial Regex NumberPattern();
}
