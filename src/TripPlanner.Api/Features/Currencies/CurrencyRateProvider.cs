using System.Globalization;
using System.Text.Json;
using TripPlanner.Contracts.Currencies;

namespace TripPlanner.Api.Features.Currencies;

public sealed record CurrencyRateQuote(
    string BaseCurrencyCode,
    string QuoteCurrencyCode,
    decimal Rate,
    DateOnly RateDate);

public interface ICurrencyRateProvider
{
    Task<CurrencyRateQuote> GetRateAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode,
        CancellationToken cancellationToken);
}

public sealed class CurrencyRateUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class FrankfurterRateProvider(HttpClient httpClient) : ICurrencyRateProvider
{
    public async Task<CurrencyRateQuote> GetRateAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode,
        CancellationToken cancellationToken)
    {
        var requestUri = $"v2/rate/{Uri.EscapeDataString(baseCurrencyCode)}/{Uri.EscapeDataString(quoteCurrencyCode)}";
        try
        {
            using var response = await httpClient.GetAsync(requestUri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new CurrencyRateUnavailableException("The exchange-rate provider did not return a rate.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            return ParseQuote(document.RootElement, baseCurrencyCode, quoteCurrencyCode);
        }
        catch (HttpRequestException ex)
        {
            throw new CurrencyRateUnavailableException("The exchange-rate provider could not be reached.", ex);
        }
        catch (JsonException ex)
        {
            throw new CurrencyRateUnavailableException("The exchange-rate provider returned an invalid response.", ex);
        }
    }

    private static CurrencyRateQuote ParseQuote(JsonElement root, string expectedBase, string expectedQuote)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("base", out var baseCode)
            || baseCode.ValueKind != JsonValueKind.String
            || !root.TryGetProperty("quote", out var quoteCode)
            || quoteCode.ValueKind != JsonValueKind.String
            || !root.TryGetProperty("rate", out var rate)
            || rate.ValueKind != JsonValueKind.Number
            || !rate.TryGetDecimal(out var rateValue)
            || !root.TryGetProperty("date", out var date)
            || date.ValueKind != JsonValueKind.String)
        {
            throw new CurrencyRateUnavailableException("The exchange-rate provider returned an incomplete response.");
        }

        var actualBase = baseCode.GetString();
        var actualQuote = quoteCode.GetString();
        if (!string.Equals(actualBase, expectedBase, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(actualQuote, expectedQuote, StringComparison.OrdinalIgnoreCase)
            || rateValue <= 0m
            || rateValue > CurrencyConversionLimits.MaximumRate
            || !DateOnly.TryParseExact(
                date.GetString(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var rateDate))
        {
            throw new CurrencyRateUnavailableException("The exchange-rate provider returned an unusable rate.");
        }

        return new CurrencyRateQuote(expectedBase, expectedQuote, rateValue, rateDate);
    }
}
