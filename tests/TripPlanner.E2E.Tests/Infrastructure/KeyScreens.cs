namespace TripPlanner.E2E.Tests.Infrastructure;

/// <summary>A route covered by the accessibility and condition tests.</summary>
public sealed record KeyScreen(string Name, string Path, bool RequiresSignIn);

/// <summary>
/// One list shared by the scans and the condition tests so coverage cannot drift.
/// <see cref="Public"/> screens run for everyone; the signed-in screens run only when a storage state was supplied
/// (see <see cref="E2EEnvironment.SignedInSkipReason"/>), as <see cref="SignedIn"/> in the accessibility scan.
/// </summary>
public static class KeyScreens
{
    public static readonly IReadOnlyList<KeyScreen> All =
    [
        new("Home", "/", false),
        new("Home (signed in)", "/", true),
        new("FAQ", "/faq", false),
        new("About", "/about", false),
        new("Trips", "/trips", true),
        new("New trip", "/trips/new", true),
        new("Profile", "/profile", true),
        new("Notifications", "/notifications", true),
        new("Favorites", "/favorites", true),
        new("Inbox", "/inbox/drafts", true)
    ];

    public static IEnumerable<KeyScreen> Public => All.Where(s => !s.RequiresSignIn);

    public static IEnumerable<KeyScreen> SignedIn => All.Where(s => s.RequiresSignIn);

    public static TheoryData<string, string> PublicRoutes()
    {
        var data = new TheoryData<string, string>();
        foreach (var screen in Public)
        {
            data.Add(screen.Name, screen.Path);
        }

        return data;
    }
}
