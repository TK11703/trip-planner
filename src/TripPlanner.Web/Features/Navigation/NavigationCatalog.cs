using TripPlanner.Web.Features.EntryPages;

namespace TripPlanner.Web.Features.Navigation;

public enum DestinationKind { Link, Primary, UnreadBadge, SignIn, SignOut }

public sealed record NavigationDestination(
    string Id,
    string Label,
    string Href,
    string Icon,
    RouteFamily? Family,
    DestinationKind Kind = DestinationKind.Link);

public sealed record NavigationGroup(string Title, IReadOnlyList<NavigationDestination> Items);

/// <summary>The single list of destinations the sidebar renders and the bottom bar draws its four link tabs from.</summary>
public static class NavigationCatalog
{
    private static readonly NavigationDestination NewTrip =
        new("new-trip", "New Trip", EntryPageUrls.TripCreate("/trips"), "add", null, DestinationKind.Primary);

    private static readonly NavigationDestination Trips = new("trips", "Trips", "/trips", "trip", RouteFamily.Trips);

    private static readonly NavigationDestination Favorites = new("favorites", "Favorites", "/favorites", "favorite", RouteFamily.Favorites);

    private static readonly NavigationDestination Currency =
        new("currency", "Currency converter", "/currency-converter", "refresh", RouteFamily.CurrencyConverter);

    private static readonly NavigationDestination Inbox = new("inbox", "Inbox", "/inbox/drafts", "inbox", RouteFamily.Inbox);

    private static readonly NavigationDestination Notifications =
        new("notifications", "Notifications", "/notifications", "notification", RouteFamily.Notifications, DestinationKind.UnreadBadge);

    private static readonly NavigationDestination Faq = new("faq", "FAQ", "/faq", "help", RouteFamily.Faq);

    private static readonly NavigationDestination About = new("about", "About", "/about", "info", RouteFamily.About);

    private static readonly NavigationDestination Profile =
        new("profile", "Profile Settings", "/profile", "settings", RouteFamily.Profile);

    private static readonly NavigationDestination SignOut =
        new("sign-out", "Sign out", "MicrosoftIdentity/Account/SignOut", "sign-out", null, DestinationKind.SignOut);

    private static readonly NavigationDestination Home = new("home", "Home", "/", "home", RouteFamily.Home);

    private static readonly NavigationDestination SignIn =
        new("sign-in", "Sign in", "MicrosoftIdentity/Account/SignIn", "sign-in", null, DestinationKind.SignIn);

    public static IReadOnlyList<NavigationGroup> SignedIn { get; } =
    [
        new("Plan", [NewTrip, Trips, Favorites, Currency]),
        new("Review", [Inbox, Notifications]),
        new("Help", [Faq, About]),
        new("Account", [Profile, SignOut])
    ];

    public static IReadOnlyList<NavigationGroup> Visitor { get; } =
    [
        new("Explore", [Home]),
        new("Help", [Faq, About]),
        new("Account", [SignIn])
    ];

    public static IReadOnlyList<NavigationDestination> Quick { get; } = [Trips, Inbox, NewTrip, Notifications];
}
