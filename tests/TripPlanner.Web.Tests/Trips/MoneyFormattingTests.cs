using System.Globalization;
using TripPlanner.Web.Features.Trips;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

// Displayed currency must come from the trip, not the host's ambient culture.
public class MoneyFormattingTests
{
    [Theory]
    [InlineData("")]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    [InlineData("ja-JP")]
    public void ToDisplayAmount_UsesUsd_RegardlessOfAmbientCulture(string cultureName)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal("$1,234.50 USD", 1234.50m.ToDisplayAmount());
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void ToDisplayAmount_ShowsTwoDecimalsAndZero()
    {
        Assert.Equal("$0.00 USD", 0m.ToDisplayAmount());
        Assert.Equal("$5.00 USD", 5m.ToDisplayAmount());
    }

    [Theory]
    [InlineData("EUR", "€1,234.50 EUR")]
    [InlineData("JPY", "¥1,234.50 JPY")]
    [InlineData("CAD", "$1,234.50 CAD")]
    [InlineData("CHF", "1,234.50 CHF")]
    public void ToDisplayAmount_UsesExplicitNonUsdCurrency(string currencyCode, string expected)
    {
        Assert.Equal(expected, 1234.50m.ToDisplayAmount(currencyCode));
    }
}
