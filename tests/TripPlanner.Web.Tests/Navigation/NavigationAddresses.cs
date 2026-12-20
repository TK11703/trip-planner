using TripPlanner.Web.Features.Navigation;

namespace TripPlanner.Web.Tests.Navigation;

/// <summary>
/// The address table from contracts/destinations-and-state.md section 4, shared by the route-family,
/// parity, and rendering tests so every one of them is checked against the same list.
/// </summary>
internal static class NavigationAddresses
{
    /// <summary>Paths as the matcher receives them (no query, no fragment).</summary>
    public static readonly (string Path, RouteFamily? Family, QuickTab Tab)[] Paths =
    [
        ("/", RouteFamily.Home, QuickTab.None),
        ("/trips", RouteFamily.Trips, QuickTab.Trips),
        ("/trips/", RouteFamily.Trips, QuickTab.Trips),
        ("/trips/new", RouteFamily.Trips, QuickTab.Trips),
        ("/trips/3f2a1c9e-0d4b-4e1a-9a55-5c1d6a7b8e90", RouteFamily.Trips, QuickTab.Trips),
        ("/trips/abc/edit", RouteFamily.Trips, QuickTab.Trips),
        ("/trips/abc/share", RouteFamily.Trips, QuickTab.Trips),
        ("/trips/abc/items/new", RouteFamily.Trips, QuickTab.Trips),
        ("/trips/abc/legs/new", RouteFamily.Trips, QuickTab.Trips),
        ("/Trips/abc", RouteFamily.Trips, QuickTab.Trips),
        ("/Trips", null, QuickTab.None),
        ("/inbox", RouteFamily.Inbox, QuickTab.Inbox),
        ("/inbox/drafts", RouteFamily.Inbox, QuickTab.Inbox),
        ("/inbox/drafts/new", RouteFamily.Inbox, QuickTab.Inbox),
        ("/inbox/history", RouteFamily.Inbox, QuickTab.Inbox),
        ("/inbox/drafts/abc/edit", RouteFamily.Inbox, QuickTab.Inbox),
        ("/notifications", RouteFamily.Notifications, QuickTab.Notifications),
        ("/notifications/", RouteFamily.Notifications, QuickTab.Notifications),
        ("/Notifications", RouteFamily.Notifications, QuickTab.Notifications),
        ("/notifications/x", null, QuickTab.None),
        ("/favorites", RouteFamily.Favorites, QuickTab.More),
        ("/favorites/new", RouteFamily.Favorites, QuickTab.More),
        ("/favorites/import/abc", RouteFamily.Favorites, QuickTab.More),
        ("/favorites/abc/edit", RouteFamily.Favorites, QuickTab.More),
        ("/currency-converter", RouteFamily.CurrencyConverter, QuickTab.More),
        ("/faq", RouteFamily.Faq, QuickTab.More),
        ("/about", RouteFamily.About, QuickTab.More),
        ("/profile", RouteFamily.Profile, QuickTab.More),
        ("/profile/x", null, QuickTab.None),
        ("/shared", null, QuickTab.None),
        ("/not-found", null, QuickTab.None),
        ("/Error", null, QuickTab.None),
        ("/anything-else", null, QuickTab.None)
    ];

    /// <summary>Full addresses (query and fragment included) with the tab expected on the bar.</summary>
    public static readonly (string Address, QuickTab Tab)[] Addresses =
    [
        ("/", QuickTab.None),
        ("/trips?scope=shared&page=2", QuickTab.Trips),
        ("/trips/new?returnUrl=%2Ftrips", QuickTab.Trips),
        ("/trips/abc/items/new?day=2027-01-02#form", QuickTab.Trips),
        ("/Trips/abc", QuickTab.Trips),
        ("/Trips", QuickTab.None),
        ("/inbox/drafts", QuickTab.Inbox),
        ("/inbox/history?page=2", QuickTab.Inbox),
        ("/notifications", QuickTab.Notifications),
        ("/notifications/x", QuickTab.None),
        ("/favorites/new?returnUrl=%2Ffavorites", QuickTab.More),
        ("/currency-converter", QuickTab.More),
        ("/faq", QuickTab.More),
        ("/about#top", QuickTab.More),
        ("/profile", QuickTab.More),
        ("/profile/x", QuickTab.None),
        ("/shared", QuickTab.None),
        ("/not-found", QuickTab.None)
    ];

    public static TheoryData<string, string?, string> PathData()
    {
        var data = new TheoryData<string, string?, string>();
        foreach (var (path, family, tab) in Paths)
        {
            data.Add(path, family?.ToString(), tab.ToString());
        }

        return data;
    }

    public static TheoryData<string, string> AddressData()
    {
        var data = new TheoryData<string, string>();
        foreach (var (address, tab) in Addresses)
        {
            data.Add(address, tab.ToString());
        }

        return data;
    }
}
