namespace TripPlanner.Web.Features.Navigation;

/// <summary>
/// What the sidebar knows and the bottom bar needs: the current path, the unread count, and the drawer state.
/// One per circuit, in memory only. <c>NavMenu</c> is the only writer of those values.
/// </summary>
public sealed class ShellNavigationState
{
    private bool _locationInitialized;

    public string CurrentPath { get; private set; } = "/";

    public int UnreadCount { get; private set; }

    public bool DrawerOpen { get; private set; }

    public bool DrawerReady { get; private set; }

    public event Action? Changed;

    public event Action? DrawerToggleRequested;

    /// <summary>Stores the path of the circuit's first location; later callers are ignored.</summary>
    public void InitializeLocation(string uri)
    {
        if (_locationInitialized) return;
        _locationInitialized = true;
        CurrentPath = new Uri(uri).AbsolutePath;
    }

    public void SetPath(string path)
    {
        _locationInitialized = true;
        if (CurrentPath == path) return;
        CurrentPath = path;
        Changed?.Invoke();
    }

    public void SetUnreadCount(int count)
    {
        var value = Math.Max(0, count);
        if (UnreadCount == value) return;
        UnreadCount = value;
        Changed?.Invoke();
    }

    public void SetDrawerOpen(bool open)
    {
        if (DrawerOpen == open) return;
        DrawerOpen = open;
        Changed?.Invoke();
    }

    public void SetDrawerReady(bool ready)
    {
        if (DrawerReady == ready) return;
        DrawerReady = ready;
        Changed?.Invoke();
    }

    public void RequestDrawerToggle() => DrawerToggleRequested?.Invoke();
}
