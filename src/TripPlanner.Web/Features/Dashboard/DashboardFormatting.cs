using System.Globalization;
using TripPlanner.Contracts.Common;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Web.Features.EntryPages;
using TripPlanner.Web.Features.Trips;

namespace TripPlanner.Web.Features.Dashboard;

/// <summary>Wording, counts, times and links for Home. Pure functions, so every sentence is unit-tested without rendering.</summary>
public static class DashboardFormatting
{
    public const int CountCap = 99;
    public const string DraftsPath = "/inbox/drafts";
    public const string AllTripsPath = "/trips";

    /// <summary>The status line of the Now card (data-model.md 4.2).</summary>
    public static string StatusText(DashboardNowTrip trip)
    {
        ArgumentNullException.ThrowIfNull(trip);
        return StatusText(trip.Phase, trip.DayNumber, trip.TotalDays, trip.DaysUntilStart);
    }

    public static string StatusText(DashboardTripPhase phase, int? dayNumber, int totalDays, int? daysUntilStart)
    {
        if (phase == DashboardTripPhase.Upcoming)
        {
            var days = daysUntilStart ?? 1;
            return days <= 1
                ? "Starts tomorrow"
                : $"{days.ToString(CultureInfo.InvariantCulture)} days to go";
        }

        var day = dayNumber ?? 1;
        var total = Math.Max(totalDays, 1);
        return day >= total
            ? $"Day {total.ToString(CultureInfo.InvariantCulture)} of {total.ToString(CultureInfo.InvariantCulture)} · Ends today"
            : $"Day {day.ToString(CultureInfo.InvariantCulture)} of {total.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>The progress fill width, as a CSS percentage with at most two decimals.</summary>
    public static string ProgressPercent(int dayNumber, int totalDays)
    {
        var total = Math.Max(totalDays, 1);
        var fraction = Math.Clamp((double)dayNumber / total, 0d, 1d) * 100d;
        return $"{fraction.ToString("0.##", CultureInfo.InvariantCulture)}%";
    }

    /// <summary>A displayed count: exact up to 99, then "99+".</summary>
    public static string CappedCount(int count)
        => count > CountCap ? $"{CountCap}+" : Math.Max(count, 0).ToString(CultureInfo.InvariantCulture);

    public static string DraftsText(int draftCount)
        => draftCount == 1 ? "1 draft to review" : $"{CappedCount(draftCount)} drafts to review";

    public static string ItemsText(int itemCount, int tripCount)
    {
        var lead = itemCount == 1 ? "1 item needs a leg" : $"{CappedCount(itemCount)} items need a leg";
        return tripCount > 1 ? $"{lead} in {CappedCount(tripCount)} trips" : lead;
    }

    public static string TypeLabel(string? typeKey) => typeKey switch
    {
        "event" => "Event",
        "reservation" => "Reservation",
        "activity" => "Activity",
        "reminder" => "Reminder",
        "flight" => "Flight",
        "train" => "Train",
        "bus" => "Bus",
        "boat" => "Boat",
        "car" => "Car",
        _ => "Item"
    };

    /// <summary>The item's local start in its own zone ("MMM d, yyyy, h:mm tt" plus the short zone name). A zone the app
    /// cannot resolve, or a blank one, gives the plain local time with no zone name. Never the device or profile zone.</summary>
    public static string FormatWhen(DateTime local, string? timeZoneId)
    {
        var stamp = local.ToString("MMM d, yyyy, h:mm tt", CultureInfo.InvariantCulture);
        var id = timeZoneId?.Trim();
        if (string.IsNullOrEmpty(id) || TimezoneOptions.FindTimeZone(id) is null)
        {
            return stamp;
        }

        var zone = TripPrintFormatting.GetShortZoneName(id, local);
        return string.IsNullOrEmpty(zone) ? stamp : $"{stamp} {zone}";
    }

    public static string TripUrl(Guid tripId) => EntryPageUrls.TripDetails(tripId);

    public static string UnassignedItemsUrl(Guid tripId) => EntryPageUrls.TripDetails(tripId, fragment: "unassigned-items");

    public static string AddItemUrl(Guid tripId) => EntryPageUrls.ItemCreate(tripId, returnUrl: "/");

    public static string PlanTripUrl() => EntryPageUrls.TripCreate("/");
}
