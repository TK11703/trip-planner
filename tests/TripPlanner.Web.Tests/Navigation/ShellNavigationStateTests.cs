using TripPlanner.Web.Features.Navigation;

namespace TripPlanner.Web.Tests.Navigation;

public sealed class ShellNavigationStateTests
{
    [Fact]
    public void DefaultsArePathRootZeroUnreadAndDrawerClosedAndNotReady()
    {
        var state = new ShellNavigationState();

        Assert.Equal("/", state.CurrentPath);
        Assert.Equal(0, state.UnreadCount);
        Assert.False(state.DrawerOpen);
        Assert.False(state.DrawerReady);
    }

    [Fact]
    public void ChangedFiresOnlyWhenAValueActuallyChanges()
    {
        var state = new ShellNavigationState();
        var raised = 0;
        state.Changed += () => raised++;

        state.SetPath("/trips");
        state.SetPath("/trips");
        state.SetUnreadCount(3);
        state.SetUnreadCount(3);
        state.SetDrawerOpen(true);
        state.SetDrawerOpen(true);
        state.SetDrawerReady(true);
        state.SetDrawerReady(true);

        Assert.Equal(4, raised);
        Assert.Equal("/trips", state.CurrentPath);
        Assert.Equal(3, state.UnreadCount);
        Assert.True(state.DrawerOpen);
        Assert.True(state.DrawerReady);
    }

    [Fact]
    public void InitializeLocationFirstWriterWinsAndIgnoresQueryAndFragment()
    {
        var state = new ShellNavigationState();

        state.InitializeLocation("https://localhost/trips/abc?scope=shared#top");
        state.InitializeLocation("https://localhost/inbox/drafts");

        Assert.Equal("/trips/abc", state.CurrentPath);
    }

    [Fact]
    public void InitializeLocationDoesNotOverrideAPathTheSidebarAlreadyPublished()
    {
        var state = new ShellNavigationState();

        state.SetPath("/favorites");
        state.InitializeLocation("https://localhost/trips");

        Assert.Equal("/favorites", state.CurrentPath);
    }

    [Fact]
    public void NegativeUnreadCountIsStoredAsZero()
    {
        var state = new ShellNavigationState();
        state.SetUnreadCount(5);

        state.SetUnreadCount(-1);

        Assert.Equal(0, state.UnreadCount);
    }

    [Fact]
    public void ToggleRequestRaisesOnlyItsOwnEvent()
    {
        var state = new ShellNavigationState();
        var changed = 0;
        var requested = 0;
        state.Changed += () => changed++;
        state.DrawerToggleRequested += () => requested++;

        state.RequestDrawerToggle();

        Assert.Equal(0, changed);
        Assert.Equal(1, requested);
    }

    [Fact]
    public void HandlersCanUnsubscribe()
    {
        var state = new ShellNavigationState();
        var raised = 0;
        void Handler() => raised++;
        state.Changed += Handler;
        state.SetUnreadCount(1);

        state.Changed -= Handler;
        state.SetUnreadCount(2);

        Assert.Equal(1, raised);
    }
}
