using System.Net;
using System.Text;
using TripPlanner.Api.Features.Currencies;
using Xunit;

namespace TripPlanner.Api.Tests.Currencies;

public sealed class FrankfurterRateProviderTests
{
    [Fact]
    public async Task GetRateAsync_ParsesRequestedPairRateAndEffectiveDate()
    {
        var handler = new StubHandler(_ => JsonResponse(
            """{"date":"2026-10-21","base":"EUR","quote":"USD","rate":1.125}"""));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.frankfurter.dev/") };
        var provider = new FrankfurterRateProvider(client);

        var quote = await provider.GetRateAsync("EUR", "USD", CancellationToken.None);

        Assert.Equal(new Uri("https://api.frankfurter.dev/v2/rate/EUR/USD"), handler.RequestUri);
        Assert.Equal("EUR", quote.BaseCurrencyCode);
        Assert.Equal("USD", quote.QuoteCurrencyCode);
        Assert.Equal(1.125m, quote.Rate);
        Assert.Equal(new DateOnly(2026, 10, 21), quote.RateDate);
    }

    [Fact]
    public async Task GetRateAsync_RejectsProviderResponseForDifferentPair()
    {
        var handler = new StubHandler(_ => JsonResponse(
            """{"date":"2026-10-21","base":"GBP","quote":"USD","rate":1.125}"""));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.frankfurter.dev/") };
        var provider = new FrankfurterRateProvider(client);

        await Assert.ThrowsAsync<CurrencyRateUnavailableException>(
            () => provider.GetRateAsync("EUR", "USD", CancellationToken.None));
    }

    [Theory]
    [InlineData("""{"date":"2026-10-21","base":"EUR","quote":"USD","rate":0}""")]
    [InlineData("""{"date":"not-a-date","base":"EUR","quote":"USD","rate":1.1}""")]
    [InlineData("""{"base":"EUR","quote":"USD","rate":1.1}""")]
    public async Task GetRateAsync_RejectsInvalidProviderData(string json)
    {
        var handler = new StubHandler(_ => JsonResponse(json));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.frankfurter.dev/") };
        var provider = new FrankfurterRateProvider(client);

        await Assert.ThrowsAsync<CurrencyRateUnavailableException>(
            () => provider.GetRateAsync("EUR", "USD", CancellationToken.None));
    }

    [Fact]
    public async Task GetRateAsync_RejectsMalformedJson()
    {
        var handler = new StubHandler(_ => JsonResponse("{"));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.frankfurter.dev/") };
        var provider = new FrankfurterRateProvider(client);

        await Assert.ThrowsAsync<CurrencyRateUnavailableException>(
            () => provider.GetRateAsync("EUR", "USD", CancellationToken.None));
    }

    [Fact]
    public async Task GetRateAsync_RejectsProviderErrorStatus()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.frankfurter.dev/") };
        var provider = new FrankfurterRateProvider(client);

        await Assert.ThrowsAsync<CurrencyRateUnavailableException>(
            () => provider.GetRateAsync("EUR", "USD", CancellationToken.None));
    }

    private static HttpResponseMessage JsonResponse(string json)
        => new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(respond(request));
        }
    }
}
