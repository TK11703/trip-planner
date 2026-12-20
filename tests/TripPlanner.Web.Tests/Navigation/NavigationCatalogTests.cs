using Bunit;
using TripPlanner.Web.Components.Shared;
using TripPlanner.Web.Features.EntryPages;
using TripPlanner.Web.Features.Navigation;

namespace TripPlanner.Web.Tests.Navigation;

public sealed class NavigationCatalogTests : BunitContext
{
    [Fact]
    public void SignedInGroupsKeepTheSidebarsOrderLabelsAndTargets()
    {
        Assert.Equal(["Plan", "Review", "Help", "Account"], NavigationCatalog.SignedIn.Select(group => group.Title));
        Assert.Equal(["New Trip", "Trips", "Favorites", "Currency converter"], Labels("Plan"));
        Assert.Equal(["Inbox", "Notifications"], Labels("Review"));
        Assert.Equal(["FAQ", "About"], Labels("Help"));
        Assert.Equal(["Profile Settings", "Sign out"], Labels("Account"));

        Assert.Equal(
            ["/trips/new?returnUrl=%2Ftrips", "/trips", "/favorites", "/currency-converter", "/inbox/drafts",
             "/notifications", "/faq", "/about", "/profile", "MicrosoftIdentity/Account/SignOut"],
            NavigationCatalog.SignedIn.SelectMany(group => group.Items).Select(item => item.Href));
        Assert.Equal(
            ["add", "trip", "favorite", "refresh", "inbox", "notification", "help", "info", "settings", "sign-out"],
            NavigationCatalog.SignedIn.SelectMany(group => group.Items).Select(item => item.Icon));
    }

    [Fact]
    public void VisitorGroupsAreExploreHelpAndAccountWithNoSignedInDestination()
    {
        Assert.Equal(["Explore", "Help", "Account"], NavigationCatalog.Visitor.Select(group => group.Title));
        var items = NavigationCatalog.Visitor.SelectMany(group => group.Items).ToList();
        Assert.Equal(["Home", "FAQ", "About", "Sign in"], items.Select(item => item.Label));
        Assert.Equal(["/", "/faq", "/about", "MicrosoftIdentity/Account/SignIn"], items.Select(item => item.Href));
        Assert.Equal(DestinationKind.SignIn, items[^1].Kind);
        Assert.All(items, item => Assert.NotEqual("/trips", item.Href));
    }

    [Fact]
    public void QuickDestinationsAreTheCatalogEntriesInBarOrder()
    {
        Assert.Equal(["trips", "inbox", "new-trip", "notifications"], NavigationCatalog.Quick.Select(item => item.Id));
        var signedIn = NavigationCatalog.SignedIn.SelectMany(group => group.Items).ToList();
        foreach (var quick in NavigationCatalog.Quick)
        {
            Assert.Contains(signedIn, item => ReferenceEquals(item, quick));
        }
    }

    [Fact]
    public void NewTripTargetsTheEntryPageWithTheTripsReturnAddress()
    {
        var newTrip = NavigationCatalog.Quick.Single(item => item.Id == "new-trip");

        Assert.Equal(EntryPageUrls.TripCreate("/trips"), newTrip.Href);
        Assert.Equal(DestinationKind.Primary, newTrip.Kind);
        Assert.Null(newTrip.Family);
    }

    [Fact]
    public void IdsAreUniqueWithinEachCatalogAndFamiliesAgreeWithTheMatcher()
    {
        foreach (var groups in new[] { NavigationCatalog.SignedIn, NavigationCatalog.Visitor })
        {
            var items = groups.SelectMany(group => group.Items).ToList();
            Assert.Equal(items.Count, items.Select(item => item.Id).Distinct().Count());
        }

        foreach (var item in NavigationCatalog.SignedIn.SelectMany(group => group.Items).Where(item => item.Family is not null))
        {
            Assert.True(RouteFamilies.IsMatch(item.Href, item.Family!.Value), item.Id);
        }
    }

    [Fact]
    public void EveryIconExistsInTheActionIconSet()
    {
        var unknown = Render<ActionIcon>(parameters => parameters.Add(icon => icon.Name, "no-such-icon-for-this-test")).Markup;
        var icons = NavigationCatalog.SignedIn.Concat(NavigationCatalog.Visitor)
            .SelectMany(group => group.Items)
            .Select(item => item.Icon)
            .Concat(["menu"])
            .Distinct();

        foreach (var icon in icons)
        {
            var markup = Render<ActionIcon>(parameters => parameters.Add(component => component.Name, icon)).Markup;
            Assert.NotEqual(unknown, markup);
        }
    }

    private static string[] Labels(string group)
        => NavigationCatalog.SignedIn.Single(candidate => candidate.Title == group).Items.Select(item => item.Label).ToArray();
}
