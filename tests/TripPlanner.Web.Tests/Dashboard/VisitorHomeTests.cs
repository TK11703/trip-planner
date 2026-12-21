using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Web.Components.Dashboard;
using TripPlanner.Web.Features.Dashboard;
using TripPlanner.Web.Tests.Infrastructure;
using Xunit;
using HomePage = TripPlanner.Web.Components.Pages.Home;

namespace TripPlanner.Web.Tests.Dashboard;

public sealed class VisitorHomeTests : BunitContext
{
    private ThrowingDashboardApiClient ShowVisitorHome(out IRenderedComponent<CascadingAuthenticationState> cut)
    {
        var client = new ThrowingDashboardApiClient();
        this.AddAuthorization().SetNotAuthorized();
        Services.AddSingleton<IDashboardApiClient>(client);
        cut = Render<CascadingAuthenticationState>(p => p.AddChildContent<HomePage>());
        return client;
    }

    [Fact]
    public void WholePage_IsTheHeroThenThreeValueCards_WithOneH1_AndNoDashboard()
    {
        var client = ShowVisitorHome(out var cut);

        Assert.Equal("Plan your next great trip before you pack.", Assert.Single(cut.FindAll("h1")).TextContent);
        Assert.Empty(cut.FindAll(".entry-page-heading"));
        Assert.Empty(cut.FindAll("[data-testid=dash-skeleton], [data-testid=dash-error], .dash-now, .dash-attention, .dash-trips"));

        var children = cut.Find("section.dash-hero").ParentElement!.Children;
        Assert.Equal("dash-hero", children[0].ClassName);
        Assert.Equal("row g-3", children[1].ClassName);
        var cards = cut.FindAll(".row.g-3 .card");
        Assert.Equal(["Your trips stay yours", "See the whole route", "Plan from any device"],
            cards.Select(card => card.QuerySelector("h2")!.TextContent));
        Assert.False(client.WasCalled);
    }

    [Fact]
    public void WholePage_OffersNoSignedInDestination_AndNeverTouchesTheDashboardClient()
    {
        var client = ShowVisitorHome(out var cut);

        var hrefs = cut.FindAll("a").Select(a => a.GetAttribute("href")!).ToArray();
        Assert.Equal(["MicrosoftIdentity/Account/SignIn", "/about"], hrefs);
        Assert.DoesNotContain("Plan a trip", cut.Markup);
        Assert.DoesNotContain("All trips", cut.Markup);
        Assert.False(client.WasCalled);
    }

    [Fact]
    public void WholePage_HasNoPlanningTipsOrTransportCues()
    {
        ShowVisitorHome(out var cut);

        Assert.Empty(cut.FindAll(".planning-tip, .transport-cues, .transport-cue, img"));
        Assert.DoesNotContain("Small habits that make big trips easier", cut.Markup);
        Assert.DoesNotContain("Leave buffers between legs", cut.Markup);
    }

    [Fact]
    public void Hero_HasOneH1_WithTheUnchangedHeadline_AndOneSupportingSentence()
    {
        var cut = Render<VisitorHero>();

        var h1 = Assert.Single(cut.FindAll("h1"));
        Assert.Equal("Plan your next great trip before you pack.", h1.TextContent);
        Assert.Equal("dash-hero-heading", h1.Id);
        Assert.Equal("dash-hero-heading", cut.Find("section.dash-hero").GetAttribute("aria-labelledby"));
        Assert.Equal(
            "Bring stays, activities, reservations, and day-by-day plans into one clear trip plan built for calm, confident travel by car, train, plane, or boat.",
            Assert.Single(cut.FindAll("p.dash-hero-lead")).TextContent);
    }

    [Fact]
    public void Hero_OffersSignIn_AndSeeHowItWorks_WithTheSameHrefsAsBefore()
    {
        var cut = Render<VisitorHero>();

        var signIn = cut.Find("a.btn-primary");
        Assert.Equal("Sign in", signIn.TextContent);
        Assert.Equal("MicrosoftIdentity/Account/SignIn", signIn.GetAttribute("href"));
        var how = cut.Find("a.btn-outline-primary");
        Assert.Equal("See how it works", how.TextContent);
        Assert.Equal("/about", how.GetAttribute("href"));
        Assert.Equal(2, cut.FindAll("a").Count);
    }

    [Fact]
    public void Hero_HasNoImageEyebrowOrTransportCues()
    {
        var cut = Render<VisitorHero>();

        Assert.Empty(cut.FindAll("img"));
        Assert.Empty(cut.FindAll(".brand-eyebrow"));
        Assert.Empty(cut.FindAll(".transport-cues"));
        Assert.Empty(cut.FindAll(".transport-cue"));
        Assert.DoesNotContain("Plan trips with confidence", cut.Markup);
    }

    [Fact]
    public void Hero_UsesTheContourClasses_WithNoInlineStyleOrRawColor()
    {
        var cut = Render<VisitorHero>();

        Assert.Contains("dash-hero", cut.Find("section").ClassList);
        Assert.Empty(cut.FindAll("[style]"));
        Assert.DoesNotMatch(@"#[0-9a-fA-F]{3,8}\b|rgb\(|hsl\(", cut.Markup);
    }
}
