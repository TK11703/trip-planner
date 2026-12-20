using Microsoft.Extensions.Primitives;
using TripPlanner.Contracts.Common;

namespace TripPlanner.Api.Features.Dashboard;

/// <summary>Parses the optional <c>limit</c> query value of the dashboard summary. Failures are returned,
/// never thrown, so the endpoint can answer with the standard validation body.</summary>
public static class DashboardLimit
{
    public static bool TryParse(StringValues values, out int limit)
    {
        limit = QueryLimits.DefaultDashboardTripLimit;
        if (values.Count == 0) return true;
        if (values.Count != 1) return false;

        var text = values[0];
        if (!IsSignedWholeNumber(text)) return false;

        if (int.TryParse(text, System.Globalization.NumberStyles.AllowLeadingSign,
                System.Globalization.CultureInfo.InvariantCulture, out var parsed))
        {
            limit = QueryLimits.CoerceDashboardTripLimit(parsed);
            return true;
        }

        // Too long for an int: out of range in the direction of its sign.
        limit = QueryLimits.CoerceDashboardTripLimit(text![0] == '-' ? int.MinValue : int.MaxValue);
        return true;
    }

    private static bool IsSignedWholeNumber(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        var start = text[0] is '+' or '-' ? 1 : 0;
        if (start == text.Length) return false;
        for (var i = start; i < text.Length; i++)
        {
            if (text[i] is < '0' or > '9') return false;
        }
        return true;
    }
}
