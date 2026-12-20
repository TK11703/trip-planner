namespace TripPlanner.Web.Features.Navigation;

public enum RouteFamily { Home, Trips, Favorites, Profile, Inbox, Notifications, CurrencyConverter, Faq, About }

/// <summary>The only place a path is mapped to a navigation route family; the sidebar and the bottom bar both read it.</summary>
public static class RouteFamilies
{
    private static readonly RouteFamily[] All = Enum.GetValues<RouteFamily>();

    /// <summary>The family a path belongs to, or null when it belongs to none. Input is an absolute path without query or fragment.</summary>
    public static RouteFamily? Resolve(string path)
    {
        foreach (var family in All)
        {
            if (IsMatch(path, family)) return family;
        }

        return null;
    }

    public static bool IsMatch(string path, RouteFamily family)
    {
        var normalized = (path ?? string.Empty).TrimEnd('/');
        if (normalized.Length == 0) normalized = "/";

        return family switch
        {
            RouteFamily.Home => normalized == "/",
            // The exact Trips match is case-sensitive while its prefix match is not: preserved as the sidebar has always behaved.
            RouteFamily.Trips => normalized == "/trips" || StartsWith(normalized, "/trips/"),
            RouteFamily.Favorites => SameAs(normalized, "/favorites") || StartsWith(normalized, "/favorites/"),
            RouteFamily.Profile => SameAs(normalized, "/profile"),
            RouteFamily.Inbox => SameAs(normalized, "/inbox") || StartsWith(normalized, "/inbox/"),
            RouteFamily.Notifications => SameAs(normalized, "/notifications"),
            RouteFamily.CurrencyConverter => SameAs(normalized, "/currency-converter"),
            RouteFamily.Faq => SameAs(normalized, "/faq"),
            RouteFamily.About => SameAs(normalized, "/about"),
            _ => false
        };
    }

    private static bool SameAs(string path, string expected) => path.Equals(expected, StringComparison.OrdinalIgnoreCase);

    private static bool StartsWith(string path, string prefix) => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
}
