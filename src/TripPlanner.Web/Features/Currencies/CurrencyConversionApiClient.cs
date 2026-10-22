using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Contracts.Currencies;
using TripPlanner.Contracts.Errors;

namespace TripPlanner.Web.Features.Currencies;

public interface ICurrencyConversionApiClient
{
    Task<CurrencyConversionResponse> ConvertAsync(
        CurrencyConversionRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class CurrencyConversionApiException(HttpStatusCode statusCode, string message)
    : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}

public sealed class CurrencyConversionApiClient(HttpClient httpClient) : ICurrencyConversionApiClient
{
    public async Task<CurrencyConversionResponse> ConvertAsync(
        CurrencyConversionRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "/api/currencies/convert",
            request,
            cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<CurrencyConversionResponse>(
                       cancellationToken: cancellationToken)
                   ?? throw new JsonException("The currency conversion response was empty.");
        }

        var message = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => (await response.Content.ReadFromJsonAsync<ApiError>(
                cancellationToken: cancellationToken))?.Message ?? "Enter valid conversion details.",
            HttpStatusCode.ServiceUnavailable => (await response.Content.ReadFromJsonAsync<ProblemDetails>(
                cancellationToken: cancellationToken))?.Detail ?? "The exchange-rate provider is unavailable.",
            _ => "Currency conversion could not be completed."
        };
        throw new CurrencyConversionApiException(response.StatusCode, message);
    }
}
