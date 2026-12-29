using Margeblick.Core.Ai;

namespace Margeblick.Core.Tests.Ai;

public class ReceiptJsonValidatorTests
{
    [Fact]
    public void ValidJson_IsAccepted_WithAllFields()
    {
        var result = ReceiptJsonValidator.Parse(AiTestJson.ValidReceipt);

        Assert.True(result.IsValid);
        var draft = result.Draft!;
        Assert.Equal("Baumarkt Nord GmbH", draft.Supplier);
        Assert.Equal("2026-03-14", draft.Date);
        Assert.Equal(65.00m, draft.TotalPrice);
        Assert.Empty(draft.Uncertainties);
        Assert.Equal(2, draft.Items.Count);
        Assert.Equal("Kupferrohr 15 mm", draft.Items[0].Description);
        Assert.Equal(10m, draft.Items[0].Quantity);
        Assert.Equal("Stk", draft.Items[0].Unit);
        Assert.Equal(4.90m, draft.Items[0].UnitPrice);
        Assert.Equal(49.00m, draft.Items[0].LineTotal);
    }

    [Fact]
    public void JsonInMarkdownFence_IsAccepted()
    {
        var raw = "```json\n" + AiTestJson.ValidReceipt + "\n```";

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.True(result.IsValid);
        Assert.Equal("Baumarkt Nord GmbH", result.Draft!.Supplier);
    }

    [Fact]
    public void JsonWithLeadingText_IsAccepted()
    {
        var raw = "Hier ist der Beleg:\n" + AiTestJson.ValidReceipt + "\nEnde.";

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Das ist kein JSON.")]
    [InlineData("{ kaputt ]")]
    [InlineData("[]")]
    public void Garbage_OrEmpty_IsRejected(string? raw)
    {
        var result = ReceiptJsonValidator.Parse(raw);

        Assert.False(result.IsValid);
        Assert.Null(result.Draft);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Theory]
    [InlineData("supplier")]
    [InlineData("date")]
    [InlineData("totalPrice")]
    [InlineData("uncertainties")]
    public void MissingRootField_IsRejected(string field)
    {
        var result = ReceiptJsonValidator.Parse(AiTestJson.WithoutRootField(field));

        Assert.False(result.IsValid);
        Assert.Contains(field, result.Error);
        Assert.Contains("fehlt", result.Error);
    }

    [Fact]
    public void EmptyItems_IsRejected()
    {
        var raw = AiTestJson.ValidReceipt.Replace(
            """
            "items": [
                { "description": "Kupferrohr 15 mm", "quantity": 10, "unit": "Stk", "unitPrice": 4.90, "lineTotal": 49.00 },
                { "description": "Dämmung 20 mm", "quantity": 5, "unit": "m", "unitPrice": 3.20, "lineTotal": 16.00 }
              ]
            """,
            "\"items\": []");

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.False(result.IsValid);
        Assert.Contains("keine Positionen", result.Error);
    }

    [Fact]
    public void UnknownRootField_IsRejected()
    {
        var raw = AiTestJson.ValidReceipt.Replace("\"totalPrice\": 65.00,", "\"totalPrice\": 65.00,\n  \"confidence\": 0.9,");

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.False(result.IsValid);
        Assert.Contains("Unbekanntes Feld 'confidence'", result.Error);
    }

    [Fact]
    public void UnknownItemField_IsRejected()
    {
        var raw = AiTestJson.ValidReceipt.Replace("\"lineTotal\": 49.00 }", "\"lineTotal\": 49.00, \"tax\": 9.80 }");

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.False(result.IsValid);
        Assert.Contains("Unbekanntes Feld 'items[0].tax'", result.Error);
    }

    [Fact]
    public void NumberAsString_IsRejected()
    {
        var raw = AiTestJson.ValidReceipt.Replace("\"totalPrice\": 65.00", "\"totalPrice\": \"65,00\"");

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.False(result.IsValid);
        Assert.Contains("'totalPrice' muss eine Zahl", result.Error);
    }

    [Theory]
    [InlineData("14.03.2026")]
    [InlineData("2026-3-4")]
    [InlineData("2026-13-01")]
    [InlineData("2026-02-30")]
    public void InvalidDate_IsRejected(string date)
    {
        var raw = AiTestJson.ValidReceipt.Replace("\"date\": \"2026-03-14\"", $"\"date\": \"{date}\"");

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.False(result.IsValid);
        Assert.Contains("'date'", result.Error);
    }

    [Fact]
    public void PriceWithThreeDecimals_IsRejected()
    {
        var raw = AiTestJson.ValidReceipt.Replace("\"unitPrice\": 4.90", "\"unitPrice\": 4.905");

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.False(result.IsValid);
        Assert.Contains("Nachkommastellen", result.Error);
    }

    [Fact]
    public void NegativeLineTotal_ForDiscount_IsAllowed()
    {
        var raw = AiTestJson.ValidReceipt.Replace("\"lineTotal\": 49.00 }", "\"lineTotal\": -5.00 }");

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.True(result.IsValid);
        Assert.Equal(-5.00m, result.Draft!.Items[0].LineTotal);
    }

    [Fact]
    public void NegativeQuantity_IsRejected()
    {
        var raw = AiTestJson.ValidReceipt.Replace("\"quantity\": 10", "\"quantity\": -1");

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.False(result.IsValid);
        Assert.Contains("items[0].quantity", result.Error);
    }

    [Fact]
    public void MissingPricesAndTotals_AreAllowed_AndReportedAsHints()
    {
        var raw = """
            {
              "supplier": "Sanitärbedarf Muster GmbH",
              "date": "2026-03-21",
              "items": [
                { "description": "Waschtischarmatur Muster", "quantity": 4, "unit": "Stk", "unitPrice": null, "lineTotal": null }
              ],
              "totalPrice": null,
              "uncertainties": ["Keine Preise auf dem Lieferschein."]
            }
            """;

        var result = ReceiptJsonValidator.Parse(raw);

        Assert.True(result.IsValid);
        Assert.Null(result.Draft!.TotalPrice);
        Assert.Null(result.Draft.Items[0].LineTotal);
        var hints = ReceiptJsonValidator.BuildHints(result.Draft);
        Assert.Contains(hints, h => h.Contains("Gesamtpreis fehlt"));
        Assert.Contains(hints, h => h.Contains("kein Preis erkannt"));
    }

    [Fact]
    public void BuildHints_CompleteReceipt_HasNoHints()
    {
        var draft = ReceiptJsonValidator.Parse(AiTestJson.ValidReceipt).Draft!;

        var hints = ReceiptJsonValidator.BuildHints(draft);

        Assert.Empty(hints);
    }

    [Fact]
    public void MissingQuantity_ProducesHint()
    {
        var raw = AiTestJson.ValidReceipt.Replace("\"quantity\": 10", "\"quantity\": null");

        var draft = ReceiptJsonValidator.Parse(raw).Draft!;
        var hints = ReceiptJsonValidator.BuildHints(draft);

        Assert.Contains(hints, h => h.Contains("Menge fehlt"));
    }
}
