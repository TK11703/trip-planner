using TripPlanner.Contracts.Currencies;

namespace TripPlanner.Web.Features.Currencies;

public static class TripCostConversion
{
    public const decimal MaximumAmount = 9_999_999_999.99m;

    public static bool CanApply(CurrencyConversionResponse conversion, string tripCurrencyCode)
        => CurrencyCatalog.TryGet(tripCurrencyCode, out var currency)
            && string.Equals(conversion.TargetCurrencyCode, currency!.Code, StringComparison.OrdinalIgnoreCase)
            && conversion.ConvertedAmount is >= 0m and <= MaximumAmount
            && decimal.Round(conversion.ConvertedAmount, 2) == conversion.ConvertedAmount;
}
