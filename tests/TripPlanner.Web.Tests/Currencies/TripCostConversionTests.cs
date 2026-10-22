using System.Globalization;
using TripPlanner.Contracts.Currencies;
using TripPlanner.Web.Features.Currencies;

namespace TripPlanner.Web.Tests.Currencies;

public sealed class TripCostConversionTests
{
    [Theory]
    [InlineData("0", true)]
    [InlineData("12.34", true)]
    [InlineData("12.340", true)]
    [InlineData("9999999999.99", true)]
    [InlineData("-0.01", false)]
    [InlineData("10000000000", false)]
    [InlineData("0.001", false)]
    public void CanApply_RequiresRepresentableTripCost(string amount, bool expected)
    {
        var conversion = Result(decimal.Parse(amount, CultureInfo.InvariantCulture), "USD");

        Assert.Equal(expected, TripCostConversion.CanApply(conversion, "USD"));
    }

    [Theory]
    [InlineData("USD", "USD", true)]
    [InlineData("EUR", "EUR", true)]
    [InlineData("JPY", "JPY", true)]
    [InlineData("usd", "USD", true)]
    [InlineData("USD", "EUR", false)]
    [InlineData("EUR", "USD", false)]
    [InlineData("XYZ", "XYZ", false)]
    [InlineData("USD", "", false)]
    public void CanApply_RequiresSupportedMatchingTripCurrency(string target, string tripCurrency, bool expected)
        => Assert.Equal(expected, TripCostConversion.CanApply(Result(12m, target), tripCurrency));

    private static CurrencyConversionResponse Result(decimal amount, string target)
        => new(10m, "EUR", amount, target, 1.2m, new DateOnly(2026, 10, 22), true, "Indicative rate.");
}
