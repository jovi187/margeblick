using Margeblick.Core.Calculation;
using Margeblick.Core.Models;

namespace Margeblick.Core.Tests;

public class MarginCalculatorTests
{
    private static Project NewProject(
        decimal budget = 4500m, decimal plannedHours = 60m, decimal hourlyRate = 45m, long id = 1) => new()
    {
        Id = id,
        Name = "Badsanierung Huber",
        Customer = "Familie Huber",
        Budget = budget,
        PlannedHours = plannedHours,
        HourlyRate = hourlyRate,
        CreatedAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)
    };

    private static CostEntry Time(long projectId, string employee, decimal hours, decimal rate) =>
        CostEntry.CreateTime(projectId, employee, hours, rate, null, DateTimeOffset.UnixEpoch);

    private static CostEntry Material(long projectId, string employee, decimal amount) =>
        CostEntry.CreateMaterial(projectId, employee, amount, null, DateTimeOffset.UnixEpoch);

    [Fact]
    public void EmptyProject_IsGreen_WithFullMargin()
    {
        var metrics = MarginCalculator.Calculate(NewProject(), Array.Empty<CostEntry>());

        Assert.Equal(4500m, metrics.Budget);
        Assert.Equal(0m, metrics.LaborCost);
        Assert.Equal(0m, metrics.MaterialCost);
        Assert.Equal(0m, metrics.TotalCost);
        Assert.Equal(4500m, metrics.RemainingBudget);
        Assert.Equal(4500m, metrics.MarginEuro);
        Assert.Equal(100.0m, metrics.MarginPercent);
        Assert.Equal(0m, metrics.CostRatioPercent);
        Assert.Equal(0m, metrics.HoursLogged);
        Assert.Equal(-60m, metrics.HoursVariance);
        Assert.False(metrics.OverPlannedHours);
        Assert.Equal(TrafficLight.Green, metrics.TrafficLight);
        Assert.Equal("Im Budget", metrics.TrafficLabel);
    }

    [Fact]
    public void ReferenceScenario_Step1_40Hours_IsGreen()
    {
        var metrics = MarginCalculator.Calculate(NewProject(), new[] { Time(1, "Anna", 40m, 45m) });

        Assert.Equal(1800m, metrics.LaborCost);
        Assert.Equal(0m, metrics.MaterialCost);
        Assert.Equal(1800m, metrics.TotalCost);
        Assert.Equal(40.0m, metrics.CostRatioPercent);
        Assert.Equal(2700m, metrics.MarginEuro);
        Assert.Equal(60.0m, metrics.MarginPercent);
        Assert.Equal(40m, metrics.HoursLogged);
        Assert.Equal(-20m, metrics.HoursVariance);
        Assert.Equal(TrafficLight.Green, metrics.TrafficLight);
    }

    [Fact]
    public void ReferenceScenario_Step2_MaterialBooking_IsStillGreen()
    {
        var entries = new[]
        {
            Time(1, "Anna", 40m, 45m),
            Material(1, "Anna", 1650m)
        };

        var metrics = MarginCalculator.Calculate(NewProject(), entries);

        Assert.Equal(1800m, metrics.LaborCost);
        Assert.Equal(1650m, metrics.MaterialCost);
        Assert.Equal(3450m, metrics.TotalCost);
        Assert.Equal(76.7m, metrics.CostRatioPercent);
        Assert.Equal(1050m, metrics.MarginEuro);
        Assert.Equal(23.3m, metrics.MarginPercent);
        Assert.Equal(TrafficLight.Green, metrics.TrafficLight);
        Assert.Equal("Im Budget", metrics.TrafficLabel);
    }

    [Fact]
    public void ReferenceScenario_Step3_SecondTimeBooking_IsYellow()
    {
        var entries = new[]
        {
            Time(1, "Anna", 40m, 45m),
            Material(1, "Anna", 1650m),
            Time(1, "Bernd", 8.5m, 45m)
        };

        var metrics = MarginCalculator.Calculate(NewProject(), entries);

        Assert.Equal(2182.50m, metrics.LaborCost);
        Assert.Equal(1650m, metrics.MaterialCost);
        Assert.Equal(3832.50m, metrics.TotalCost);
        Assert.Equal(85.2m, metrics.CostRatioPercent);
        Assert.Equal(667.50m, metrics.RemainingBudget);
        Assert.Equal(667.50m, metrics.MarginEuro);
        Assert.Equal(14.8m, metrics.MarginPercent);
        Assert.Equal(48.5m, metrics.HoursLogged);
        Assert.Equal(-11.5m, metrics.HoursVariance);
        Assert.False(metrics.OverPlannedHours);
        Assert.Equal(TrafficLight.Yellow, metrics.TrafficLight);
        Assert.Equal("Budget fast verbraucht", metrics.TrafficLabel);
    }

    [Fact]
    public void TimeEntry_UsesProjectRate_AndRoundsHalfAwayFromZero()
    {
        var entry = CostEntry.CreateTime(1, "Anna", 3.33m, 47.35m, null, DateTimeOffset.UnixEpoch);

        // 47,35 × 3,33 = 157,6755 → 157,68
        Assert.Equal(157.68m, entry.Amount);
        Assert.Equal(3.33m, entry.Hours);
        Assert.Equal(CostKind.Time, entry.Kind);

        var metrics = MarginCalculator.Calculate(NewProject(budget: 1000m, plannedHours: 10m, hourlyRate: 47.35m), new[] { entry });
        Assert.Equal(157.68m, metrics.LaborCost);
    }

    [Fact]
    public void Exactly80Percent_IsGreen()
    {
        var metrics = MarginCalculator.Calculate(
            NewProject(budget: 1000m, plannedHours: 10m, hourlyRate: 50m),
            new[] { Material(1, "Anna", 800m) });

        Assert.Equal(80.0m, metrics.CostRatioPercent);
        Assert.Equal(20.0m, metrics.MarginPercent);
        Assert.Equal(TrafficLight.Green, metrics.TrafficLight);
    }

    [Fact]
    public void JustAbove80Percent_IsYellow()
    {
        // 800,50 / 1000 = 80,05 % → gerundet 80,1 % → Gelb
        var metrics = MarginCalculator.Calculate(
            NewProject(budget: 1000m, plannedHours: 10m, hourlyRate: 50m),
            new[] { Material(1, "Anna", 800.50m) });

        Assert.Equal(80.1m, metrics.CostRatioPercent);
        Assert.Equal(TrafficLight.Yellow, metrics.TrafficLight);
        Assert.Equal("Budget fast verbraucht", metrics.TrafficLabel);
    }

    [Fact]
    public void BelowYellowThresholdAfterRounding_StaysGreen()
    {
        // 800,49 / 1000 = 80,049 % → gerundet 80,0 % → Grün (Anzeige und Ampel stimmen überein)
        var metrics = MarginCalculator.Calculate(
            NewProject(budget: 1000m, plannedHours: 10m, hourlyRate: 50m),
            new[] { Material(1, "Anna", 800.49m) });

        Assert.Equal(80.0m, metrics.CostRatioPercent);
        Assert.Equal(TrafficLight.Green, metrics.TrafficLight);
    }

    [Fact]
    public void Exactly100Percent_IsYellow()
    {
        var metrics = MarginCalculator.Calculate(
            NewProject(budget: 1000m, plannedHours: 10m, hourlyRate: 50m),
            new[] { Material(1, "Anna", 1000m) });

        Assert.Equal(100.0m, metrics.CostRatioPercent);
        Assert.Equal(0m, metrics.MarginEuro);
        Assert.Equal(0.0m, metrics.MarginPercent);
        Assert.Equal(TrafficLight.Yellow, metrics.TrafficLight);
    }

    [Fact]
    public void JustAbove100Percent_IsRed()
    {
        // 1000,50 / 1000 = 100,05 % → gerundet 100,1 % → Rot
        var metrics = MarginCalculator.Calculate(
            NewProject(budget: 1000m, plannedHours: 10m, hourlyRate: 50m),
            new[] { Material(1, "Anna", 1000.50m) });

        Assert.Equal(100.1m, metrics.CostRatioPercent);
        Assert.Equal(-0.50m, metrics.MarginEuro);
        Assert.Equal(-0.1m, metrics.MarginPercent);
        Assert.Equal(TrafficLight.Red, metrics.TrafficLight);
        Assert.Equal("Über Budget", metrics.TrafficLabel);
    }

    [Fact]
    public void ClearlyOverBudget_IsRed_WithNegativeMargin()
    {
        var metrics = MarginCalculator.Calculate(
            NewProject(budget: 4500m, plannedHours: 60m, hourlyRate: 45m),
            new[] { Material(1, "Anna", 5000m) });

        Assert.Equal(111.1m, metrics.CostRatioPercent);
        Assert.Equal(-500m, metrics.MarginEuro);
        Assert.Equal(-11.1m, metrics.MarginPercent);
        Assert.Equal(TrafficLight.Red, metrics.TrafficLight);
        Assert.Equal("Über Budget", metrics.TrafficLabel);
    }

    [Fact]
    public void OverPlannedHours_IsFlagged_WithoutChangingTheLight()
    {
        var metrics = MarginCalculator.Calculate(
            NewProject(),
            new[] { Time(1, "Anna", 61m, 45m) });

        Assert.Equal(61m, metrics.HoursLogged);
        Assert.Equal(1m, metrics.HoursVariance);
        Assert.True(metrics.OverPlannedHours);
        Assert.Equal(2745m, metrics.LaborCost);
        Assert.Equal(61.0m, metrics.CostRatioPercent);
        Assert.Equal(TrafficLight.Green, metrics.TrafficLight);
    }

    [Fact]
    public void Hours_AreSummedAcrossEntries_AndVarianceIsRounded()
    {
        var entries = new[]
        {
            Time(1, "Anna", 1.25m, 40m),
            Time(1, "Anna", 2.5m, 40m),
            Time(1, "Bernd", 0.75m, 40m)
        };

        var metrics = MarginCalculator.Calculate(NewProject(budget: 2000m, plannedHours: 10m, hourlyRate: 40m), entries);

        Assert.Equal(4.5m, metrics.HoursLogged);
        Assert.Equal(-5.5m, metrics.HoursVariance);
        Assert.False(metrics.OverPlannedHours);
        Assert.Equal(180m, metrics.LaborCost);
    }

    [Fact]
    public void MarginPercent_RoundsToOneDecimal()
    {
        var metrics = MarginCalculator.Calculate(
            NewProject(budget: 3000m, plannedHours: 10m, hourlyRate: 50m),
            new[] { Material(1, "Anna", 1000m) });

        Assert.Equal(33.3m, metrics.CostRatioPercent);
        Assert.Equal(2000m, metrics.MarginEuro);
        Assert.Equal(66.7m, metrics.MarginPercent);
        Assert.Equal(TrafficLight.Green, metrics.TrafficLight);
    }

    [Fact]
    public void Calculate_RejectsEntriesOfAnotherProject()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            MarginCalculator.Calculate(NewProject(id: 1), new[] { Time(2, "Anna", 8m, 45m) }));
        Assert.Contains("gehört nicht zur Baustelle", ex.Message);
    }

    [Fact]
    public void Calculate_RejectsUnknownCostKind()
    {
        var bogus = new CostEntry { Id = 99, ProjectId = 1, Kind = (CostKind)99, Employee = "Anna", Amount = 10m };

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MarginCalculator.Calculate(NewProject(id: 1), new[] { bogus }));
    }

    [Fact]
    public void Summarize_AggregatesPortfolio()
    {
        var green = MarginCalculator.Calculate(NewProject(4500m, 60m, 45m, 1), new[] { Time(1, "Anna", 40m, 45m) });
        var yellow = MarginCalculator.Calculate(NewProject(1000m, 10m, 50m, 2), new[] { Material(2, "Anna", 850m) });
        var red = MarginCalculator.Calculate(NewProject(2000m, 20m, 50m, 3), new[] { Material(3, "Anna", 2200m) });

        var summary = MarginCalculator.Summarize(new[] { green, yellow, red });

        Assert.Equal(3, summary.ProjectCount);
        Assert.Equal(7500m, summary.TotalBudget);
        Assert.Equal(4850m, summary.TotalCost);
        Assert.Equal(2650m, summary.TotalMarginEuro);
        Assert.Equal(35.3m, summary.TotalMarginPercent);
        Assert.Equal(1, summary.GreenCount);
        Assert.Equal(1, summary.YellowCount);
        Assert.Equal(1, summary.RedCount);
    }

    [Fact]
    public void Summarize_Empty_ReturnsZeros()
    {
        var summary = MarginCalculator.Summarize(Array.Empty<ProjectMetrics>());

        Assert.Equal(0, summary.ProjectCount);
        Assert.Equal(0m, summary.TotalBudget);
        Assert.Equal(0m, summary.TotalCost);
        Assert.Equal(0m, summary.TotalMarginEuro);
        Assert.Equal(0m, summary.TotalMarginPercent);
        Assert.Equal(0, summary.GreenCount);
        Assert.Equal(0, summary.YellowCount);
        Assert.Equal(0, summary.RedCount);
    }
}
