using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

public sealed class TripsScopeTests : BunitContext
{
    private IRenderedComponent<TripsIndex> RenderIndex(string url, StubTripApiClient? api = null)
    {
        api ??= new StubTripApiClient();
        Services.AddSingleton<ITripApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo(url);
        return Render<TripsIndex>();
    }

    [Theory]
    [InlineData("/trips", "My trips")]
    [InlineData("/trips?scope=shared", "Shared with me")]
    public void TheSwitchMarksTheCurrentScopeForAssistiveTechnology(string url, string current)
    {
        var cut = RenderIndex(url);

        var nav = cut.Find("[data-testid='trip-scope-switch']");
        Assert.Equal("Trip scope", nav.GetAttribute("aria-label"));
        Assert.Equal(["My trips", "Shared with me"], nav.QuerySelectorAll("a").Select(link => link.TextContent.Trim()));
        var active = Assert.Single(nav.QuerySelectorAll("a[aria-current='page']"));
        Assert.Equal(current, active.TextContent.Trim());
        Assert.Empty(cut.FindAll("#trip-scope"));
    }

    [Fact]
    public void SwitchingScopeKeepsFiltersAndResetsToPageOne()
    {
        var cut = RenderIndex("/trips?q=Kyoto&from=2026-04-01&to=2026-04-30&page=3&pageSize=24");

        var links = cut.FindAll("[data-testid='trip-scope-switch'] a");

        Assert.Equal("/trips?page=1&pageSize=24&q=Kyoto&from=2026-04-01&to=2026-04-30", links[0].GetAttribute("href"));
        Assert.Equal("/trips?page=1&pageSize=24&q=Kyoto&from=2026-04-01&to=2026-04-30&scope=shared", links[1].GetAttribute("href"));
    }

    [Fact]
    public void TheSharedScopeRequestsSharedTripsAndKeepsPagingInItsOwnLinks()
    {
        var api = new StubTripApiClient
        {
            TripListResponseOverride = new TripListResponse(
            [
                new TripSummary(Guid.NewGuid(), "Received itinerary", new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 8),
                    DateTimeOffset.UtcNow, 0, TripAccessLevel.Viewer, false)
            ], 2, 1, 3)
        };
        var cut = RenderIndex("/trips?scope=shared&page=2&pageSize=1", api);

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(TripListScope.Shared, api.RequestedScope);
            Assert.Contains("Received itinerary", cut.Markup, StringComparison.Ordinal);
            Assert.Equal(["/trips?page=1&pageSize=1&scope=shared", "/trips?page=3&pageSize=1&scope=shared"],
                cut.FindAll("nav[aria-label='Trips pages'] a").Select(link => link.GetAttribute("href")));
        });
    }

    [Fact]
    public void AnEmptySharedScopeKeepsTheSharedMessage()
    {
        var cut = RenderIndex("/trips?scope=shared");

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("No trips have been shared with you yet.", cut.Markup, StringComparison.Ordinal);
            Assert.NotNull(cut.Find(".alert.alert-info[role='status'] svg"));
            Assert.DoesNotContain("Create your first trip", cut.Markup, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void ClearingFiltersOnTheSharedScopeStaysOnTheSharedScope()
    {
        var api = new StubTripApiClient();
        var cut = RenderIndex("/trips?scope=shared&q=Kyoto", api);

        cut.Find("button[aria-label='Clear filters']").Click();

        cut.WaitForAssertion(() => Assert.Equal(TripListScope.Shared, api.RequestedScope));
    }
}

public sealed class SharedRedirectTests : BunitContext
{
    [Theory]
    [InlineData("/shared", "/trips?scope=shared")]
    [InlineData("/shared?page=2&pageSize=12", "/trips?page=2&scope=shared")]
    [InlineData("/shared?page=3&pageSize=24", "/trips?page=3&pageSize=24&scope=shared")]
    public void TheOldSharedAddressLandsOnTheSharedScopeKeepingPaging(string url, string expected)
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(url);

        Render<Shared>();

        Assert.Equal($"http://localhost{expected}", navigation.Uri);
    }

    [Fact]
    public void TheRedirectPageIsAnAuthorizedRoute()
    {
        Assert.NotEmpty(typeof(Shared).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), inherit: true));
        Assert.Contains(typeof(Shared).GetCustomAttributes(inherit: true),
            attribute => attribute is RouteAttribute route && route.Template == "/shared");
    }
}
