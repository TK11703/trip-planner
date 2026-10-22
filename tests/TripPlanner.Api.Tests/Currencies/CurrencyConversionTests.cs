using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Api.Features.Currencies;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.Currencies;
using Xunit;

namespace TripPlanner.Api.Tests.Currencies;

public sealed class CurrencyConversionTests
{
    private static readonly DateOnly RateDate = new(2026, 10, 21);

    [Fact]
    public async Task Convert_ReturnsIndicativeRateAndRoundsToTargetPrecision()
    {
        var provider = new StubRateProvider(new CurrencyRateQuote("EUR", "USD", 1.2345m, RateDate));
        await using var factory = new CurrencyApiFactory(provider);
        var response = await ClientFor(factory).PostAsJsonAsync(
            "/api/currencies/convert",
            new CurrencyConversionRequest(10m, "eur", "usd"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var converted = (await response.Content.ReadFromJsonAsync<CurrencyConversionResponse>())!;
        Assert.Equal(10m, converted.SourceAmount);
        Assert.Equal("EUR", converted.SourceCurrencyCode);
        Assert.Equal(12.35m, converted.ConvertedAmount);
        Assert.Equal("USD", converted.TargetCurrencyCode);
        Assert.Equal(1.2345m, converted.Rate);
        Assert.Equal(RateDate, converted.RateDate);
        Assert.True(converted.IsIndicative);
        Assert.Contains("fees", converted.Notice, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, provider.CallCount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1_000_000_000_001d)]
    public async Task Convert_RejectsOutOfRangeAmounts(decimal amount)
    {
        var provider = new StubRateProvider(new CurrencyRateQuote("EUR", "USD", 1.1m, RateDate));
        await using var factory = new CurrencyApiFactory(provider);
        var response = await ClientFor(factory).PostAsJsonAsync(
            "/api/currencies/convert",
            new CurrencyConversionRequest(amount, "EUR", "USD"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, provider.CallCount);
    }

    [Fact]
    public async Task Convert_RejectsUnsupportedCurrencyWithoutCallingProvider()
    {
        var provider = new StubRateProvider(new CurrencyRateQuote("EUR", "USD", 1.1m, RateDate));
        await using var factory = new CurrencyApiFactory(provider);
        var response = await ClientFor(factory).PostAsJsonAsync(
            "/api/currencies/convert",
            new CurrencyConversionRequest(5m, "XYZ", "USD"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, provider.CallCount);
    }

    [Fact]
    public async Task Convert_SameCurrencyDoesNotRequestRate()
    {
        var provider = new StubRateProvider(new CurrencyRateQuote("EUR", "USD", 1.1m, RateDate));
        await using var factory = new CurrencyApiFactory(provider);
        var response = await ClientFor(factory).PostAsJsonAsync(
            "/api/currencies/convert",
            new CurrencyConversionRequest(5m, "eur", "EUR"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var converted = (await response.Content.ReadFromJsonAsync<CurrencyConversionResponse>())!;
        Assert.Equal(5m, converted.ConvertedAmount);
        Assert.Null(converted.Rate);
        Assert.Null(converted.RateDate);
        Assert.False(converted.IsIndicative);
        Assert.Equal(0, provider.CallCount);
    }

    [Fact]
    public async Task Convert_ZeroAmountDoesNotRequestRate()
    {
        var provider = new StubRateProvider(new CurrencyRateQuote("EUR", "USD", 1.1m, RateDate));
        await using var factory = new CurrencyApiFactory(provider);
        var response = await ClientFor(factory).PostAsJsonAsync(
            "/api/currencies/convert",
            new CurrencyConversionRequest(0m, "EUR", "USD"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var converted = (await response.Content.ReadFromJsonAsync<CurrencyConversionResponse>())!;
        Assert.Equal(0m, converted.ConvertedAmount);
        Assert.Null(converted.Rate);
        Assert.Null(converted.RateDate);
        Assert.False(converted.IsIndicative);
        Assert.Equal(0, provider.CallCount);
    }

    [Fact]
    public async Task Convert_RoundsToZeroFractionDigitsForYen()
    {
        var provider = new StubRateProvider(new CurrencyRateQuote("EUR", "JPY", 1.5m, RateDate));
        await using var factory = new CurrencyApiFactory(provider);
        var response = await ClientFor(factory).PostAsJsonAsync(
            "/api/currencies/convert",
            new CurrencyConversionRequest(1m, "EUR", "JPY"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var converted = (await response.Content.ReadFromJsonAsync<CurrencyConversionResponse>())!;
        Assert.Equal(2m, converted.ConvertedAmount);
    }

    [Fact]
    public async Task Convert_ProviderFailureReturnsServiceUnavailableInsteadOfAResult()
    {
        var provider = new StubRateProvider(new CurrencyRateUnavailableException("Unavailable."));
        await using var factory = new CurrencyApiFactory(provider);
        var response = await ClientFor(factory).PostAsJsonAsync(
            "/api/currencies/convert",
            new CurrencyConversionRequest(5m, "EUR", "USD"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("could not be retrieved", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Convert_ProviderTimeoutReturnsServiceUnavailable()
    {
        var provider = new StubRateProvider(new OperationCanceledException("Provider timeout."));
        await using var factory = new CurrencyApiFactory(provider);
        var response = await ClientFor(factory).PostAsJsonAsync(
            "/api/currencies/convert",
            new CurrencyConversionRequest(5m, "EUR", "USD"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("did not respond in time", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Convert_RequiresAuthentication()
    {
        await using var factory = new CurrencyApiFactory(new StubRateProvider(
            new CurrencyRateQuote("EUR", "USD", 1.1m, RateDate)));
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/currencies/convert",
            new CurrencyConversionRequest(5m, "EUR", "USD"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static HttpClient ClientFor(CurrencyApiFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, "currency-converter-user");
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestScopeHeader, "access_as_user");
        return client;
    }

    private sealed class CurrencyApiFactory(ICurrencyRateProvider provider) : TestApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ICurrencyRateProvider>();
                services.AddSingleton(provider);
                services.AddSingleton<ICurrencyRateProvider>(provider);
            });
        }
    }

    private sealed class StubRateProvider(CurrencyRateQuote quote) : ICurrencyRateProvider
    {
        public StubRateProvider(Exception failure) : this(new CurrencyRateQuote("EUR", "USD", 1m, RateDate))
            => Failure = failure;

        public Exception? Failure { get; }
        public int CallCount { get; private set; }

        public Task<CurrencyRateQuote> GetRateAsync(string baseCurrencyCode, string quoteCurrencyCode, CancellationToken cancellationToken)
        {
            CallCount++;
            if (Failure is not null)
            {
                throw Failure;
            }

            return Task.FromResult(quote);
        }
    }
}
