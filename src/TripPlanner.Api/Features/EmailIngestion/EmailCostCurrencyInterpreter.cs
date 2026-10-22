using TripPlanner.Contracts.Currencies;

namespace TripPlanner.Api.Features.EmailIngestion;

public static class EmailCostCurrencyInterpreter
{
    public static decimal? NormalizeAmount(decimal? value)
    {
        if (value is not { } amount || amount < 0m)
        {
            return null;
        }

        var rounded = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        return rounded is >= 0 and <= 9_999_999_999.99m ? rounded : null;
    }

    public static string? Normalize(string? value)
        => CurrencyCatalog.TryGet(value, out var currency) ? currency!.Code : null;
}
