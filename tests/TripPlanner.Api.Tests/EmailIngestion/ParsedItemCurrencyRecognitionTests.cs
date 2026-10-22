using System.Globalization;
using TripPlanner.Api.Features.EmailIngestion;

namespace TripPlanner.Api.Tests.EmailIngestion;

public sealed class ParsedItemCurrencyRecognitionTests
{
    [Theory]
    [InlineData("12.345", "12.35")]
    [InlineData("0", "0")]
    public void ExplicitItemEstimateIsNormalizedToStoredPrecision(string amount, string expected)
        => Assert.Equal(
            decimal.Parse(expected, CultureInfo.InvariantCulture),
            EmailCostCurrencyInterpreter.NormalizeAmount(decimal.Parse(amount, CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData(null)]
    [InlineData("-1")]
    [InlineData("10000000000")]
    public void InvalidItemEstimateIsNotSuggested(string? amount)
        => Assert.Null(EmailCostCurrencyInterpreter.NormalizeAmount(
            amount is null ? null : decimal.Parse(amount, CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData("EUR", "EUR")]
    [InlineData("usd", "USD")]
    [InlineData(" jpy ", "JPY")]
    public void ExplicitSupportedCodeIsNormalized(string input, string expected)
        => Assert.Equal(expected, EmailCostCurrencyInterpreter.Normalize(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("€")]
    [InlineData("US")]
    [InlineData("XYZ")]
    public void MissingMalformedOrUnsupportedCodeRemainsUnknown(string? input)
        => Assert.Null(EmailCostCurrencyInterpreter.Normalize(input));
}
