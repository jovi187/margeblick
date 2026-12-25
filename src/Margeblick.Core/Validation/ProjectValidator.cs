namespace Margeblick.Core.Validation;

/// <summary>Prüft die Eingaben für das Anlegen einer Baustelle (Regeln siehe docs/requirements.md, Abschnitt 4).</summary>
public static class ProjectValidator
{
    public const int NameMinLength = 2;
    public const int NameMaxLength = 80;
    public const int CustomerMaxLength = 80;
    public const decimal BudgetMax = 10_000_000m;
    public const decimal PlannedHoursMax = 100_000m;
    public const decimal HourlyRateMax = 1_000m;
    public const decimal DefaultHourlyRate = 45.00m;

    public static ValidationResult Validate(
        string? name,
        string? customer,
        decimal? budget,
        decimal? plannedHours,
        decimal? hourlyRate)
    {
        var result = new ValidationResult();

        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length == 0)
        {
            result.Add("name", "Projektname ist erforderlich.");
        }
        else if (trimmedName.Length < NameMinLength)
        {
            result.Add("name", "Projektname muss mindestens 2 Zeichen lang sein.");
        }
        else if (trimmedName.Length > NameMaxLength)
        {
            result.Add("name", "Projektname darf höchstens 80 Zeichen lang sein.");
        }

        if (customer is not null && customer.Trim().Length > CustomerMaxLength)
        {
            result.Add("customer", "Kunde darf höchstens 80 Zeichen lang sein.");
        }

        if (budget is null)
        {
            result.Add("budget", "Angebots-Budget ist erforderlich.");
        }
        else if (budget.Value <= 0m)
        {
            result.Add("budget", "Angebots-Budget muss größer als 0 € sein.");
        }
        else if (budget.Value > BudgetMax)
        {
            result.Add("budget", "Angebots-Budget darf höchstens 10.000.000 € betragen.");
        }
        else if (HasTooManyDecimals(budget.Value))
        {
            result.Add("budget", "Angebots-Budget darf höchstens 2 Nachkommastellen haben.");
        }

        if (plannedHours is null)
        {
            result.Add("plannedHours", "Geplante Stunden sind erforderlich.");
        }
        else if (plannedHours.Value <= 0m)
        {
            result.Add("plannedHours", "Geplante Stunden müssen größer als 0 sein.");
        }
        else if (plannedHours.Value > PlannedHoursMax)
        {
            result.Add("plannedHours", "Geplante Stunden dürfen höchstens 100.000 betragen.");
        }
        else if (HasTooManyDecimals(plannedHours.Value))
        {
            result.Add("plannedHours", "Geplante Stunden dürfen höchstens 2 Nachkommastellen haben.");
        }

        if (hourlyRate is null)
        {
            result.Add("hourlyRate", "Interner Stundensatz ist erforderlich.");
        }
        else if (hourlyRate.Value <= 0m)
        {
            result.Add("hourlyRate", "Interner Stundensatz muss größer als 0 € sein.");
        }
        else if (hourlyRate.Value > HourlyRateMax)
        {
            result.Add("hourlyRate", "Interner Stundensatz darf höchstens 1.000 € betragen.");
        }
        else if (HasTooManyDecimals(hourlyRate.Value))
        {
            result.Add("hourlyRate", "Interner Stundensatz darf höchstens 2 Nachkommastellen haben.");
        }

        return result;
    }

    internal static bool HasTooManyDecimals(decimal value) => decimal.Round(value, 2) != value;
}
