using TripPlanner.Contracts.Currencies;
using TripPlanner.Contracts.Errors;

namespace TripPlanner.Api.Features.Currencies;

public static class CurrencyConversionValidator
{
    public static ApiError? Validate(CurrencyConversionRequest? request)
    {
        if (request is null)
        {
            return ApiError.ValidationFailed("Conversion details are required.");
        }

        if (request.Amount < 0m || request.Amount > CurrencyConversionLimits.MaximumAmount)
        {
            return ApiError.ValidationFailed(
                $"Enter an amount between 0 and {CurrencyConversionLimits.MaximumAmount}.",
                nameof(request.Amount));
        }

        if (!CurrencyCatalog.TryGet(request.SourceCurrencyCode, out _))
        {
            return ApiError.ValidationFailed("Select a supported source currency.", nameof(request.SourceCurrencyCode));
        }

        if (!CurrencyCatalog.TryGet(request.TargetCurrencyCode, out _))
        {
            return ApiError.ValidationFailed("Select a supported target currency.", nameof(request.TargetCurrencyCode));
        }

        return null;
    }
}

public sealed class CurrencyConversionService(ICurrencyRateProvider rateProvider)
{
    public async Task<CurrencyConversionResponse> ConvertAsync(
        CurrencyConversionRequest request,
        CancellationToken cancellationToken)
    {
        CurrencyCatalog.TryGet(request.SourceCurrencyCode, out var source);
        CurrencyCatalog.TryGet(request.TargetCurrencyCode, out var target);
        var sourceCode = source!.Code;
        var targetCode = target!.Code;

        if (string.Equals(sourceCode, targetCode, StringComparison.Ordinal))
        {
            return new CurrencyConversionResponse(
                request.Amount,
                sourceCode,
                request.Amount,
                targetCode,
                null,
                null,
                false,
                "The amount is already in the selected currency; no exchange rate was applied.");
        }

        if (request.Amount == 0m)
        {
            return new CurrencyConversionResponse(
                0m,
                sourceCode,
                0m,
                targetCode,
                null,
                null,
                false,
                "A zero amount remains zero; no exchange rate was requested.");
        }

        var quote = await rateProvider.GetRateAsync(sourceCode, targetCode, cancellationToken);
        if (!string.Equals(quote.BaseCurrencyCode, sourceCode, StringComparison.Ordinal)
            || !string.Equals(quote.QuoteCurrencyCode, targetCode, StringComparison.Ordinal)
            || quote.Rate <= 0m
            || quote.Rate > CurrencyConversionLimits.MaximumRate)
        {
            throw new CurrencyRateUnavailableException("The exchange-rate provider returned an unusable rate.");
        }

        var convertedAmount = decimal.Round(
            request.Amount * quote.Rate,
            target!.DisplayFractionDigits,
            MidpointRounding.AwayFromZero);

        return new CurrencyConversionResponse(
            request.Amount,
            sourceCode,
            convertedAmount,
            targetCode,
            quote.Rate,
            quote.RateDate,
            true,
            "Indicative exchange rate only; your bank or card provider may apply a different rate or fees.");
    }
}
