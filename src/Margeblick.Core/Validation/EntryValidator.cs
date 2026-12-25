namespace Margeblick.Core.Validation;

/// <summary>Prüft die Eingaben für Stunden- und Materialbuchungen (Regeln siehe docs/requirements.md, Abschnitt 5).</summary>
public static class EntryValidator
{
    public const int EmployeeMinLength = 2;
    public const int EmployeeMaxLength = 60;
    public const int NoteMaxLength = 140;
    public const decimal MaxHoursPerEntry = 24m;
    public const decimal MaxMaterialAmount = 1_000_000m;

    /// <summary>Prüft eine komplette Stundenbuchung inkl. Verbot eines eigenen Betrags.</summary>
    public static ValidationResult ValidateTimeBooking(
        string? employee, decimal? hours, decimal? amount, string? note)
    {
        var result = ValidateTime(employee, hours, note);
        if (amount is not null)
        {
            result.Add("amount", "Bei Stundenbuchungen wird der Betrag automatisch berechnet – bitte keinen Betrag senden.");
        }

        return result;
    }

    /// <summary>Prüft eine komplette Materialbuchung inkl. Verbot von Stundenangaben.</summary>
    public static ValidationResult ValidateMaterialBooking(
        string? employee, decimal? hours, decimal? amount, string? note)
    {
        var result = ValidateMaterial(employee, amount, note);
        if (hours is not null)
        {
            result.Add("hours", "Bei Materialbuchungen dürfen keine Stunden angegeben werden.");
        }

        return result;
    }

    public static ValidationResult ValidateTime(string? employee, decimal? hours, string? note)
    {
        var result = ValidateCommon(employee, note);

        if (hours is null)
        {
            result.Add("hours", "Stunden sind erforderlich.");
        }
        else if (hours.Value <= 0m)
        {
            result.Add("hours", "Stunden müssen größer als 0 sein.");
        }
        else if (hours.Value > MaxHoursPerEntry)
        {
            result.Add("hours", "Pro Buchung sind höchstens 24 Stunden erlaubt.");
        }
        else if (ProjectValidator.HasTooManyDecimals(hours.Value))
        {
            result.Add("hours", "Stunden dürfen höchstens 2 Nachkommastellen haben.");
        }

        return result;
    }

    public static ValidationResult ValidateMaterial(string? employee, decimal? amount, string? note)
    {
        var result = ValidateCommon(employee, note);

        if (amount is null)
        {
            result.Add("amount", "Materialbetrag ist erforderlich.");
        }
        else if (amount.Value <= 0m)
        {
            result.Add("amount", "Materialbetrag muss größer als 0 € sein.");
        }
        else if (amount.Value > MaxMaterialAmount)
        {
            result.Add("amount", "Materialbetrag darf höchstens 1.000.000 € betragen.");
        }
        else if (ProjectValidator.HasTooManyDecimals(amount.Value))
        {
            result.Add("amount", "Materialbetrag darf höchstens 2 Nachkommastellen haben.");
        }

        return result;
    }

    private static ValidationResult ValidateCommon(string? employee, string? note)
    {
        var result = new ValidationResult();

        var trimmedEmployee = employee?.Trim() ?? string.Empty;
        if (trimmedEmployee.Length == 0)
        {
            result.Add("employee", "Mitarbeiter ist erforderlich.");
        }
        else if (trimmedEmployee.Length < EmployeeMinLength)
        {
            result.Add("employee", "Mitarbeitername muss mindestens 2 Zeichen lang sein.");
        }
        else if (trimmedEmployee.Length > EmployeeMaxLength)
        {
            result.Add("employee", "Mitarbeitername darf höchstens 60 Zeichen lang sein.");
        }

        if (note is not null && note.Trim().Length > NoteMaxLength)
        {
            result.Add("note", "Notiz darf höchstens 140 Zeichen lang sein.");
        }

        return result;
    }
}
