using Margeblick.Core.Ai;
using Margeblick.Core.Models;

namespace Margeblick.Core.Tests.Ai;

public class ReceiptBookingPlannerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void PositiveItems_CreateMaterialEntries_SkipsDiscountsAndZero()
    {
        var items = new[]
        {
            new ReceiptBookingItem("Kupferrohr 15 mm", 49.00m),
            new ReceiptBookingItem("Dämmung 20 mm", 16.00m),
            new ReceiptBookingItem("Rabatt 5 %", -5.00m),
            new ReceiptBookingItem("Gratis Probe", 0m)
        };

        var plan = ReceiptBookingPlanner.Plan(7, "Anna", "Baumarkt Nord GmbH", items, Now);

        Assert.True(plan.IsValid);
        Assert.Equal(2, plan.Entries.Count);
        Assert.All(plan.Entries, entry =>
        {
            Assert.Equal(CostKind.Material, entry.Kind);
            Assert.Equal(7, entry.ProjectId);
            Assert.Equal("Anna", entry.Employee);
            Assert.Null(entry.Hours);
            Assert.Equal(Now, entry.CreatedAt);
        });
        Assert.Equal(49.00m, plan.Entries[0].Amount);
        Assert.Equal("Baumarkt Nord GmbH – Kupferrohr 15 mm", plan.Entries[0].Note);
        Assert.Equal(16.00m, plan.Entries[1].Amount);
        Assert.Equal(new[] { "Rabatt 5 %", "Gratis Probe" }, plan.Skipped);
    }

    [Fact]
    public void EntryMatchesNormalMaterialBooking()
    {
        var plan = ReceiptBookingPlanner.Plan(7, "Anna", "Baumarkt Nord GmbH", new[] { new ReceiptBookingItem("Kupferrohr 15 mm", 49.00m) }, Now);
        var direct = CostEntry.CreateMaterial(7, "Anna", 49.00m, "Baumarkt Nord GmbH – Kupferrohr 15 mm", Now);

        Assert.Equal(direct.Kind, plan.Entries[0].Kind);
        Assert.Equal(direct.Amount, plan.Entries[0].Amount);
        Assert.Equal(direct.Employee, plan.Entries[0].Employee);
        Assert.Equal(direct.Note, plan.Entries[0].Note);
        Assert.Equal(direct.CreatedAt, plan.Entries[0].CreatedAt);
    }

    [Fact]
    public void EmptyItems_ReturnsError()
    {
        var plan = ReceiptBookingPlanner.Plan(7, "Anna", "Lieferant", Array.Empty<ReceiptBookingItem>(), Now);

        Assert.False(plan.IsValid);
        Assert.Contains("items", plan.Errors.Keys);
        Assert.Empty(plan.Entries);
    }

    [Fact]
    public void OnlyNonPositiveItems_ReturnsError()
    {
        var plan = ReceiptBookingPlanner.Plan(7, "Anna", "Lieferant", new[] { new ReceiptBookingItem("Rabatt", -3m) }, Now);

        Assert.False(plan.IsValid);
        Assert.Contains("Keine buchbare Position", plan.Errors["items"]);
        Assert.Empty(plan.Entries);
        Assert.Single(plan.Skipped);
    }

    [Fact]
    public void InvalidEmployee_ReturnsError()
    {
        var plan = ReceiptBookingPlanner.Plan(7, "A", "Lieferant", new[] { new ReceiptBookingItem("Rohr", 10m) }, Now);

        Assert.False(plan.IsValid);
        Assert.Contains("employee", plan.Errors.Keys);
        Assert.Empty(plan.Entries);
    }

    [Fact]
    public void AmountWithThreeDecimals_ReturnsItemError()
    {
        var plan = ReceiptBookingPlanner.Plan(7, "Anna", "Lieferant", new[] { new ReceiptBookingItem("Rohr", 10.005m) }, Now);

        Assert.False(plan.IsValid);
        Assert.Contains("items[0].amount", plan.Errors.Keys);
        Assert.Empty(plan.Entries);
    }

    [Fact]
    public void AmountAboveLimit_ReturnsItemError()
    {
        var plan = ReceiptBookingPlanner.Plan(7, "Anna", "Lieferant", new[] { new ReceiptBookingItem("Rohr", 1_000_000.01m) }, Now);

        Assert.False(plan.IsValid);
        Assert.Contains("items[0].amount", plan.Errors.Keys);
    }

    [Fact]
    public void MissingAmount_ReturnsItemError()
    {
        var plan = ReceiptBookingPlanner.Plan(7, "Anna", "Lieferant", new[] { new ReceiptBookingItem("Rohr", null) }, Now);

        Assert.False(plan.IsValid);
        Assert.Contains("items[0].amount", plan.Errors.Keys);
    }

    [Fact]
    public void LongNote_IsTruncatedTo140Characters()
    {
        var supplier = new string('L', 100);
        var description = new string('B', 100);

        var note = ReceiptBookingPlanner.BuildNote(supplier, description);

        Assert.Equal(140, note.Length);
        Assert.EndsWith("…", note);

        var plan = ReceiptBookingPlanner.Plan(7, "Anna", supplier, new[] { new ReceiptBookingItem(description, 10m) }, Now);
        Assert.True(plan.IsValid);
        Assert.True(plan.Entries[0].Note!.Length <= 140);
    }

    [Fact]
    public void MissingSupplier_UsesDescriptionAsNote()
    {
        var plan = ReceiptBookingPlanner.Plan(7, "Anna", null, new[] { new ReceiptBookingItem("Dübel", 2.30m) }, Now);

        Assert.True(plan.IsValid);
        Assert.Equal("Dübel", plan.Entries[0].Note);
    }

    [Fact]
    public void InvalidProjectId_ReturnsError()
    {
        var plan = ReceiptBookingPlanner.Plan(0, "Anna", "Lieferant", new[] { new ReceiptBookingItem("Rohr", 10m) }, Now);

        Assert.False(plan.IsValid);
        Assert.Contains("projectId", plan.Errors.Keys);
    }
}
