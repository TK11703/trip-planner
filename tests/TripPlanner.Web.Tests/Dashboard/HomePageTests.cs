using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Web.Features.Dashboard;
using TripPlanner.Web.Tests.Infrastructure;
using Xunit;
using HomePage = TripPlanner.Web.Components.Pages.Home;

namespace TripPlanner.Web.Tests.Dashboard;

/// <summary>The signed-in Home page: the "Home" heading with a welcome at the end of the band, the dashboard, and none of the retired marketing content.</summary>
public sealed class HomePageTests : BunitContext
{
    private StubDashboardApiClient Arrange(StubDashboardApiClient? stub = null, string? name = null)
    {
        stub ??= new StubDashboardApiClient();
        var authorization = this.AddAuthorization();
        authorization.SetAuthorized("traveler@example.com");
        if (name is not null)
        {
            authorization.SetClaims(new System.Security.Claims.Claim("name", name));
        }
        Services.AddSingleton<IDashboardApiClient>(stub);
        JSInterop.Mode = JSRuntimeMode.Loose;
        var module = JSInterop.SetupModule("./js/dashboard.js");
        module.Mode = JSRuntimeMode.Loose;
        module.Setup<bool>("isWideViewport").SetResult(true);
        return stub;
    }

    private IRenderedComponent<CascadingAuthenticationState> ShowHome()
        => Render<CascadingAuthenticationState>(p => p.AddChildContent<HomePage>());

    [Fact]
    public void SignedIn_ShowsTheHomeHeading_ThenTheSkeleton_ThenTheDashboard()
    {
        var stub = Arrange();
        var gate = stub.ThenBlocks();

        var cut = ShowHome();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-testid=dash-skeleton]")));
        Assert.Equal("Home", Assert.Single(cut.FindAll("h1")).TextContent);

        gate.SetResult(DashboardTestData.Summary(DashboardTestData.InProgress("Tokyo spring")));

        cut.WaitForAssertion(() => Assert.Contains("Tokyo spring", cut.Markup));
        Assert.Empty(cut.FindAll("[data-testid=dash-skeleton]"));
        Assert.Equal("Home", Assert.Single(cut.FindAll("h1")).TextContent);
    }

    [Fact]
    public void SignedIn_WelcomesTheUserByName_AtTheEndOfTheHeaderBand()
    {
        Arrange(name: "Alex Rivera");

        var cut = ShowHome();

        Assert.Equal("Home", Assert.Single(cut.FindAll("h1")).TextContent);
        Assert.Equal("Welcome, Alex Rivera", cut.Find("header.entry-page-heading > .entry-page-greeting").TextContent);
        Assert.Empty(cut.FindAll(".entry-page-subtitle"));
    }

    [Fact]
    public void SignedIn_WithoutANameClaim_WelcomesWithoutAName()
    {
        Arrange();

        var cut = ShowHome();

        Assert.Equal("Welcome", cut.Find(".entry-page-greeting").TextContent);
    }

    [Fact]
    public void SignedIn_HasNoHeroTipsValueCardsRecentTripsOrBreadcrumb()
    {
        Arrange();

        var cut = ShowHome();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid=dash-skeleton]")));

        Assert.Empty(cut.FindAll(".dash-hero"));
        Assert.Empty(cut.FindAll(".hero-welcome"));
        Assert.Empty(cut.FindAll("nav[aria-label='Breadcrumb']"));
        Assert.Empty(cut.FindAll("img"));
        Assert.DoesNotContain("Recent trips", cut.Markup);
        Assert.DoesNotContain("Plan your next great trip", cut.Markup);
        Assert.DoesNotContain("Small habits that make big trips easier", cut.Markup);
        Assert.DoesNotContain("Your trips stay yours", cut.Markup);
        Assert.DoesNotContain("Sign in", cut.Markup);
    }

    [Fact]
    public void SignedIn_MakesOneRequest_WithTheDefaultLimit()
    {
        var stub = Arrange();

        var cut = ShowHome();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid=dash-skeleton]")));

        Assert.Equal(1, stub.Calls);
        Assert.Equal(new int?[] { null }, stub.Limits);
    }

    [Fact]
    public void SignedIn_WithNoTrips_ShowsThePlanATripPrompt()
    {
        Arrange();

        var cut = ShowHome();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-kind=no-trips]")));
        Assert.Equal("Plan a trip", cut.Find("a.dash-plan").TextContent);
    }

    [Fact]
    public void SignedIn_WithTrips_RendersCards_WithNameAndDescriptionAndNoTripLabel()
    {
        var trip = DashboardTestData.Trip("Paris planning", description: "Museums, cafés, and a day trip to Versailles.");
        Arrange(new StubDashboardApiClient(DashboardTestData.Summary(others: new[] { trip })));

        var cut = ShowHome();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("Paris planning", cut.Find(".trip-card-name").TextContent);
            Assert.Equal("Museums, cafés, and a day trip to Versailles.", cut.Find(".trip-card-description").TextContent);
            Assert.Empty(cut.FindAll(".trip-card .brand-eyebrow"));
        });
    }
}
