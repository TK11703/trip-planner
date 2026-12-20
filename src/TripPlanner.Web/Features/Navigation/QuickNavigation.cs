namespace TripPlanner.Web.Features.Navigation;

public enum QuickTab { None, Trips, Inbox, Notifications, More }

public static class QuickNavigation
{
    /// <summary>The bottom-bar tab that represents a path. There is no New Trip value: the new-trip page belongs to Trips.</summary>
    public static QuickTab CurrentTab(string path) => RouteFamilies.Resolve(path) switch
    {
        RouteFamily.Trips => QuickTab.Trips,
        RouteFamily.Inbox => QuickTab.Inbox,
        RouteFamily.Notifications => QuickTab.Notifications,
        RouteFamily.Favorites or RouteFamily.CurrencyConverter or RouteFamily.Faq
            or RouteFamily.About or RouteFamily.Profile => QuickTab.More,
        _ => QuickTab.None
    };
}
