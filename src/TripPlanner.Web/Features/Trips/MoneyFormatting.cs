using System.Globalization;
using TripPlanner.Contracts.Currencies;

namespace TripPlanner.Web.Features.Trips;

/// <summary>
/// Formats amounts with an explicit currency symbol and code rather than relying on
/// ambient culture, which can resolve to a generic currency sign in a container.
/// </summary>
public static class MoneyFormatting
{
    private static readonly IReadOnlyDictionary<string, string> Symbols = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["USD"] = "$", ["CAD"] = "$", ["AUD"] = "$", ["NZD"] = "$", ["MXN"] = "$", ["HKD"] = "$", ["SGD"] = "$",
        ["EUR"] = "€", ["GBP"] = "£", ["JPY"] = "¥", ["CNY"] = "¥", ["CNH"] = "¥", ["INR"] = "₹", ["KRW"] = "₩",
        ["ILS"] = "₪", ["BRL"] = "R$", ["RUB"] = "₽", ["TRY"] = "₺", ["VND"] = "₫", ["PHP"] = "₱", ["THB"] = "฿",
        ["NGN"] = "₦", ["UAH"] = "₴", ["PLN"] = "zł", ["CZK"] = "Kč", ["SEK"] = "kr", ["NOK"] = "kr", ["DKK"] = "kr",
        ["ZAR"] = "R"
    };

    /// <summary>Formats an amount as <c>$1,234.50 USD</c> or <c>€1,234.50 EUR</c>; a currency without a known symbol omits it.</summary>
    public static string ToDisplayAmount(this decimal amount, string? currencyCode = "USD")
    {
        var code = CurrencyCatalog.TryGet(currencyCode, out var currency)
            ? currency!.Code
            : string.IsNullOrWhiteSpace(currencyCode) ? "USD" : currencyCode.Trim().ToUpperInvariant();
        var formattedAmount = amount.ToString("N2", CultureInfo.InvariantCulture);
        return Symbols.TryGetValue(code, out var symbol)
            ? $"{symbol}{formattedAmount} {code}"
            : $"{formattedAmount} {code}";
    }
}
