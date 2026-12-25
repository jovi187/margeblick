using Margeblick.Core.Validation;

namespace Margeblick.Core.Tests;

public class ValidationTests
{
    // ---------------------------------------------------------------- Projekt

    [Fact]
    public void ValidProject_HasNoErrors()
    {
        var result = ProjectValidator.Validate("Badsanierung Huber", "Familie Huber", 4500m, 60m, 45m);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Project_AcceptsOptionalCustomerEmpty_AndTwoDecimals()
    {
        var result = ProjectValidator.Validate("  Bad  ", null, 4500.50m, 0.5m, 45.00m);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Project_AcceptsBoundaryValues()
    {
        var result = ProjectValidator.Validate(new string('x', 80), new string('k', 80), 10_000_000m, 100_000m, 1_000m);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Project_NameIsRequired(string? name)
    {
        var result = ProjectValidator.Validate(name, null, 100m, 10m, 45m);

        Assert.False(result.IsValid);
        Assert.Equal("Projektname ist erforderlich.", result.Errors["name"]);
    }

    [Fact]
    public void Project_NameTooShort()
    {
        var result = ProjectValidator.Validate(" A ", null, 100m, 10m, 45m);

        Assert.Equal("Projektname muss mindestens 2 Zeichen lang sein.", result.Errors["name"]);
    }

    [Fact]
    public void Project_NameTooLong()
    {
        var result = ProjectValidator.Validate(new string('x', 81), null, 100m, 10m, 45m);

        Assert.Equal("Projektname darf höchstens 80 Zeichen lang sein.", result.Errors["name"]);
    }

    [Fact]
    public void Project_CustomerTooLong()
    {
        var result = ProjectValidator.Validate("Bad", new string('k', 81), 100m, 10m, 45m);

        Assert.Equal("Kunde darf höchstens 80 Zeichen lang sein.", result.Errors["customer"]);
    }

    [Fact]
    public void Project_BudgetIsRequired()
    {
        var result = ProjectValidator.Validate("Bad", null, null, 10m, 45m);

        Assert.Equal("Angebots-Budget ist erforderlich.", result.Errors["budget"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Project_BudgetMustBePositive(int budget)
    {
        var result = ProjectValidator.Validate("Bad", null, budget, 10m, 45m);

        Assert.Equal("Angebots-Budget muss größer als 0 € sein.", result.Errors["budget"]);
    }

    [Fact]
    public void Project_BudgetTooLarge()
    {
        var result = ProjectValidator.Validate("Bad", null, 10_000_000.01m, 10m, 45m);

        Assert.Equal("Angebots-Budget darf höchstens 10.000.000 € betragen.", result.Errors["budget"]);
    }

    [Fact]
    public void Project_BudgetWithThreeDecimals()
    {
        var result = ProjectValidator.Validate("Bad", null, 100.123m, 10m, 45m);

        Assert.Equal("Angebots-Budget darf höchstens 2 Nachkommastellen haben.", result.Errors["budget"]);
    }

    [Fact]
    public void Project_PlannedHoursRequired()
    {
        var result = ProjectValidator.Validate("Bad", null, 100m, null, 45m);

        Assert.Equal("Geplante Stunden sind erforderlich.", result.Errors["plannedHours"]);
    }

    [Fact]
    public void Project_PlannedHoursMustBePositive()
    {
        var result = ProjectValidator.Validate("Bad", null, 100m, 0m, 45m);

        Assert.Equal("Geplante Stunden müssen größer als 0 sein.", result.Errors["plannedHours"]);
    }

    [Fact]
    public void Project_PlannedHoursTooLarge()
    {
        var result = ProjectValidator.Validate("Bad", null, 100m, 100_000.01m, 45m);

        Assert.Equal("Geplante Stunden dürfen höchstens 100.000 betragen.", result.Errors["plannedHours"]);
    }

    [Fact]
    public void Project_PlannedHoursWithThreeDecimals()
    {
        var result = ProjectValidator.Validate("Bad", null, 100m, 1.234m, 45m);

        Assert.Equal("Geplante Stunden dürfen höchstens 2 Nachkommastellen haben.", result.Errors["plannedHours"]);
    }

    [Fact]
    public void Project_HourlyRateRequired()
    {
        var result = ProjectValidator.Validate("Bad", null, 100m, 10m, null);

        Assert.Equal("Interner Stundensatz ist erforderlich.", result.Errors["hourlyRate"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Project_HourlyRateMustBePositive(int rate)
    {
        var result = ProjectValidator.Validate("Bad", null, 100m, 10m, rate);

        Assert.Equal("Interner Stundensatz muss größer als 0 € sein.", result.Errors["hourlyRate"]);
    }

    [Fact]
    public void Project_HourlyRateTooLarge()
    {
        var result = ProjectValidator.Validate("Bad", null, 100m, 10m, 1_000.01m);

        Assert.Equal("Interner Stundensatz darf höchstens 1.000 € betragen.", result.Errors["hourlyRate"]);
    }

    [Fact]
    public void Project_HourlyRateWithThreeDecimals()
    {
        var result = ProjectValidator.Validate("Bad", null, 100m, 10m, 45.123m);

        Assert.Equal("Interner Stundensatz darf höchstens 2 Nachkommastellen haben.", result.Errors["hourlyRate"]);
    }

    [Fact]
    public void Project_ReportsAllErrorsAtOnce()
    {
        var result = ProjectValidator.Validate(null, new string('k', 81), -5m, 0m, null);

        Assert.False(result.IsValid);
        Assert.Equal(5, result.Errors.Count);
        Assert.Contains("name", result.Errors.Keys);
        Assert.Contains("customer", result.Errors.Keys);
        Assert.Contains("budget", result.Errors.Keys);
        Assert.Contains("plannedHours", result.Errors.Keys);
        Assert.Contains("hourlyRate", result.Errors.Keys);
    }

    // ---------------------------------------------------------------- Buchungen

    [Fact]
    public void ValidTimeBooking_HasNoErrors()
    {
        var result = EntryValidator.ValidateTimeBooking("Anna", 8m, null, "Montage Bad");

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidTimeBooking_AcceptsBoundaries_WithoutNote()
    {
        Assert.True(EntryValidator.ValidateTimeBooking("Anna", 0.5m, null, null).IsValid);
        Assert.True(EntryValidator.ValidateTimeBooking("Anna", 24m, null, "   ").IsValid);
        Assert.True(EntryValidator.ValidateTimeBooking("Anna", 1.25m, null, new string('n', 140)).IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Booking_EmployeeIsRequired(string? employee)
    {
        var result = EntryValidator.ValidateTimeBooking(employee, 8m, null, null);

        Assert.Equal("Mitarbeiter ist erforderlich.", result.Errors["employee"]);
    }

    [Fact]
    public void Booking_EmployeeTooShort()
    {
        var result = EntryValidator.ValidateTimeBooking(" A ", 8m, null, null);

        Assert.Equal("Mitarbeitername muss mindestens 2 Zeichen lang sein.", result.Errors["employee"]);
    }

    [Fact]
    public void Booking_EmployeeTooLong()
    {
        var result = EntryValidator.ValidateTimeBooking(new string('e', 61), 8m, null, null);

        Assert.Equal("Mitarbeitername darf höchstens 60 Zeichen lang sein.", result.Errors["employee"]);
    }

    [Fact]
    public void TimeBooking_HoursRequired()
    {
        var result = EntryValidator.ValidateTimeBooking("Anna", null, null, null);

        Assert.Equal("Stunden sind erforderlich.", result.Errors["hours"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2.5)]
    public void TimeBooking_HoursMustBePositive(double hours)
    {
        var result = EntryValidator.ValidateTimeBooking("Anna", (decimal)hours, null, null);

        Assert.Equal("Stunden müssen größer als 0 sein.", result.Errors["hours"]);
    }

    [Fact]
    public void TimeBooking_HoursOver24()
    {
        var result = EntryValidator.ValidateTimeBooking("Anna", 24.5m, null, null);

        Assert.Equal("Pro Buchung sind höchstens 24 Stunden erlaubt.", result.Errors["hours"]);
    }

    [Fact]
    public void TimeBooking_HoursWithThreeDecimals()
    {
        var result = EntryValidator.ValidateTimeBooking("Anna", 1.234m, null, null);

        Assert.Equal("Stunden dürfen höchstens 2 Nachkommastellen haben.", result.Errors["hours"]);
    }

    [Fact]
    public void TimeBooking_AmountIsForbidden()
    {
        var result = EntryValidator.ValidateTimeBooking("Anna", 8m, 360m, null);

        Assert.False(result.IsValid);
        Assert.Contains("automatisch berechnet", result.Errors["amount"]);
    }

    [Fact]
    public void Booking_NoteTooLong()
    {
        var result = EntryValidator.ValidateTimeBooking("Anna", 8m, null, new string('n', 141));

        Assert.Equal("Notiz darf höchstens 140 Zeichen lang sein.", result.Errors["note"]);
    }

    [Fact]
    public void ValidMaterialBooking_HasNoErrors()
    {
        var result = EntryValidator.ValidateMaterialBooking("Anna", null, 1650m, "Kupferrohr");

        Assert.True(result.IsValid);
    }

    [Fact]
    public void MaterialBooking_AcceptsBoundaries()
    {
        Assert.True(EntryValidator.ValidateMaterialBooking("Anna", null, 0.01m, null).IsValid);
        Assert.True(EntryValidator.ValidateMaterialBooking("Anna", null, 1_000_000m, "Dachziegel").IsValid);
    }

    [Fact]
    public void MaterialBooking_AmountRequired()
    {
        var result = EntryValidator.ValidateMaterialBooking("Anna", null, null, null);

        Assert.Equal("Materialbetrag ist erforderlich.", result.Errors["amount"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    public void MaterialBooking_AmountMustBePositive(double amount)
    {
        var result = EntryValidator.ValidateMaterialBooking("Anna", null, (decimal)amount, null);

        Assert.Equal("Materialbetrag muss größer als 0 € sein.", result.Errors["amount"]);
    }

    [Fact]
    public void MaterialBooking_AmountTooLarge()
    {
        var result = EntryValidator.ValidateMaterialBooking("Anna", null, 1_000_000.01m, null);

        Assert.Equal("Materialbetrag darf höchstens 1.000.000 € betragen.", result.Errors["amount"]);
    }

    [Fact]
    public void MaterialBooking_AmountWithThreeDecimals()
    {
        var result = EntryValidator.ValidateMaterialBooking("Anna", null, 12.345m, null);

        Assert.Equal("Materialbetrag darf höchstens 2 Nachkommastellen haben.", result.Errors["amount"]);
    }

    [Fact]
    public void MaterialBooking_HoursAreForbidden()
    {
        var result = EntryValidator.ValidateMaterialBooking("Anna", 2m, 100m, null);

        Assert.False(result.IsValid);
        Assert.Equal("Bei Materialbuchungen dürfen keine Stunden angegeben werden.", result.Errors["hours"]);
    }
}
