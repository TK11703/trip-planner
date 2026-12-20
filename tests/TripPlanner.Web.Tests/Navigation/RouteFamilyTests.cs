using TripPlanner.Web.Features.Navigation;

namespace TripPlanner.Web.Tests.Navigation;

public sealed class RouteFamilyTests
{
    [Theory]
    [MemberData(nameof(PathData))]
    public void PathResolvesToTheSameFamilyAndTabThatTheSidebarHasAlwaysUsed(string path, string? family, string tab)
    {
        var expected = family is null ? (RouteFamily?)null : Enum.Parse<RouteFamily>(family);

        Assert.Equal(expected, RouteFamilies.Resolve(path));
        Assert.Equal(Enum.Parse<QuickTab>(tab), QuickNavigation.CurrentTab(path));
        foreach (var candidate in Enum.GetValues<RouteFamily>())
        {
            Assert.Equal(candidate == expected, RouteFamilies.IsMatch(path, candidate));
        }
    }

    public static TheoryData<string, string?, string> PathData() => NavigationAddresses.PathData();

    [Fact]
    public void ExactTripsMatchIsCaseSensitiveWhileThePrefixMatchIsNot()
    {
        Assert.Null(RouteFamilies.Resolve("/Trips"));
        Assert.Equal(RouteFamily.Trips, RouteFamilies.Resolve("/Trips/abc"));
        Assert.Equal(RouteFamily.Trips, RouteFamilies.Resolve("/trips"));
        Assert.Null(RouteFamilies.Resolve("/profile/x"));
        Assert.Null(RouteFamilies.Resolve("/notifications/x"));
        Assert.Equal(RouteFamily.Notifications, RouteFamilies.Resolve("/Notifications"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("//")]
    public void EmptyAndRootPathsAreHome(string path)
        => Assert.Equal(RouteFamily.Home, RouteFamilies.Resolve(path));

    [Fact]
    public void NewTripIsNeverATabAndTheNewTripPageBelongsToTrips()
    {
        Assert.Equal(QuickTab.Trips, QuickNavigation.CurrentTab("/trips/new"));
        Assert.DoesNotContain("NewTrip", Enum.GetNames<QuickTab>());
    }

    [Fact]
    public void FamiliesDoNotOverlapForAnyAddressInTheTable()
    {
        foreach (var (path, _, _) in NavigationAddresses.Paths)
        {
            Assert.True(Enum.GetValues<RouteFamily>().Count(family => RouteFamilies.IsMatch(path, family)) <= 1, path);
        }
    }
}
