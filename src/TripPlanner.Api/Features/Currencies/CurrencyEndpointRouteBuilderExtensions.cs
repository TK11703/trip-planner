using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TripPlanner.Api.Extensions;
using TripPlanner.Contracts.Currencies;
using TripPlanner.Contracts.Errors;

namespace TripPlanner.Api.Features.Currencies;

public static class CurrencyEndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapCurrencyConversionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/currencies")
            .RequireAuthorization(WebApplicationBuilderExtensions.AuthenticatedUserPolicy)
            .WithTags("Currencies");

        group.MapPost("/convert", HandleAsync).WithName("ConvertCurrency");
        return endpoints;
    }

    private static async Task<Results<Ok<CurrencyConversionResponse>, BadRequest<ApiError>, ProblemHttpResult>> HandleAsync(
        CurrencyConversionRequest? request,
        CurrencyConversionService conversionService,
        ILogger<CurrencyConversionService> logger,
        CancellationToken cancellationToken)
    {
        var error = CurrencyConversionValidator.Validate(request);
        if (error is not null)
        {
            return TypedResults.BadRequest(error);
        }

        try
        {
            var response = await conversionService.ConvertAsync(request!, cancellationToken);
            return TypedResults.Ok(response);
        }
        catch (CurrencyRateUnavailableException ex)
        {
            logger.LogWarning(ex, "Currency conversion rate is unavailable.");
            return TypedResults.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Currency conversion unavailable",
                detail: "An exchange rate could not be retrieved. Try again later.");
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Currency conversion request timed out.");
            return TypedResults.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Currency conversion timed out",
                detail: "The exchange-rate provider did not respond in time. Try again later.");
        }
    }
}
