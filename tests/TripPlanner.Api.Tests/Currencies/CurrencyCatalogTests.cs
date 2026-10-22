using TripPlanner.Contracts.Currencies;

namespace TripPlanner.Api.Tests.Currencies;

public sealed class CurrencyCatalogTests
{
    [Fact]
    public void SupportedCurrencies_AreUniqueThreeLetterCodesWithDisplayPrecision()
    {
        var currencies = CurrencyCatalog.All;
        var codes = currencies.Select(currency => currency.Code).ToArray();

        Assert.Equal(
            """
            AED AFN ALL AMD ANG AOA ARS AUD AWG AZN BAM BBD BDT BHD BIF BMD BND BOB BRL BSD BTN BWP BYN BZD
            CAD CDF CHF CLP CMD CNH CNY COP CRC CUP CVE CZK DJF DKK DOP DZD EGP ERN ETB EUR FJD FKP GBP GEL
            GGP GHS GIP GMD GNF GTQ GYD HKD HNL HTG HUF IDR ILS IMP INR IQD IRR ISK JEP JMD JOD JPY KES KGS
            KHR KMF KPW KRW KWD KYD KZT LAK LBP LKR LRD LSL LYD MAD MDL MGA MKD MMK MNT MOP MRU MUR MVR MWK
            MXN MYR MZN NAD NGN NIO NOK NPR NZD OMR PAB PEN PGK PHP PKR PLN PYG QAR RON RSD RUB RWF SAR SBD
            SCR SDG SEK SGD SHP SLE SOS SRD SSP STN SVC SYP SZL THB TJS TMT TND TOP TRY TTD TWD TZS UAH UGX
            USD UYU UZS VES VND VUV WST XAF XAG XAU XCD XCG XDR XOF XPD XPF XPT YER ZAR ZMW ZWG
            """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries),
            codes);
        Assert.Equal(codes.Length, codes.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(165, codes.Length);
        Assert.All(currencies, currency =>
        {
            Assert.Equal(3, currency.Code.Length);
            Assert.Equal(currency.Code, currency.Code.ToUpperInvariant());
            Assert.False(string.IsNullOrWhiteSpace(currency.DisplayName));
            Assert.InRange(currency.DisplayFractionDigits, 0, 3);
        });
    }

    [Theory]
    [InlineData("USD", "USD")]
    [InlineData("eur", "EUR")]
    [InlineData("jPy", "JPY")]
    public void TryGet_ReturnsCanonicalCodeIgnoringInputCase(string input, string expectedCode)
    {
        Assert.True(CurrencyCatalog.TryGet(input, out var currency));
        Assert.Equal(expectedCode, currency!.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("ZZZ")]
    public void TryGet_RejectsUnsupportedCodes(string? input)
    {
        Assert.False(CurrencyCatalog.TryGet(input, out var currency));
        Assert.Null(currency);
    }

    [Theory]
    [InlineData("JPY", 0)]
    [InlineData("USD", 2)]
    [InlineData("EUR", 2)]
    [InlineData("BHD", 3)]
    [InlineData("KWD", 3)]
    [InlineData("CLP", 0)]
    public void DisplayPrecision_UsesSupportedCurrencyDefinition(string code, int expectedDigits)
    {
        Assert.True(CurrencyCatalog.TryGet(code, out var currency));
        Assert.Equal(expectedDigits, currency!.DisplayFractionDigits);
    }
}
