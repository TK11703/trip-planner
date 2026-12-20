using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Timeline;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages;
using TripPlanner.Web.Features.Dashboard;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Auth;
using TripPlanner.Web.Tests.Infrastructure;
using Xunit;
using HomePage = TripPlanner.Web.Components.Pages.Home;

namespace TripPlanner.Web.Tests.PublicContent;

public class PublicPageTests : BunitContext
{
    [Fact]
    public void FaqPage_RendersHeader()
    {
        var cut = Render<Faq>();
        Assert.Contains("Frequently asked questions", cut.Markup);
        AssertBreadcrumbs(cut, "FAQ");
    }

    [Fact]
    public void AboutPage_RendersPurpose()
    {
        var cut = Render<About>();
        Assert.Contains("Trip Planner", cut.Markup);
        AssertBreadcrumbs(cut, "About");
    }

    [Fact]
    public void AboutPage_ShowsEmailImportAsFourthFeatureWithoutHeroImage()
    {
        var cut = Render<About>();

        Assert.Empty(cut.FindAll(".hero-welcome, img"));
        var cards = cut.FindAll(".row > .col-md-6 > .card.h-100.modern-card");
        Assert.Equal(4, cards.Count);
        Assert.Equal("Share trips with your travel companions", cards[2].QuerySelector("h2")!.TextContent);
        var importBody = cards[3].QuerySelector(".card-body")!;
        Assert.Equal("Import trip details from forwarded emails", importBody.QuerySelector("h2")!.TextContent);
        Assert.Contains("Forward booking confirmation emails to your trip inbox", importBody.TextContent);
        Assert.Contains("Review and edit the details", importBody.TextContent);
        Assert.Contains("confirm the items", importBody.TextContent);
        Assert.Contains("discard", importBody.TextContent);

        var terms = cut.Find("#about-terms-heading");
        var termsSection = cut.Find(".row > .col-12:last-child > section[aria-labelledby='about-terms-heading']");
        Assert.Equal("Terms and Conditions", terms.TextContent);
        Assert.Equal("Terms and Conditions", termsSection.QuerySelector("h2")?.TextContent);
        Assert.Equal(5, termsSection.ParentElement!.ParentElement!.Children.Length);
        Assert.All(cards, card => Assert.Null(card.QuerySelector("#about-terms-heading")));
        Assert.Contains("responsible for reviewing trip details", termsSection.TextContent);
        Assert.Contains("confirming, changing, or canceling bookings directly", termsSection.TextContent);
        Assert.Contains("Information extracted from forwarded emails may be incomplete or inaccurate", termsSection.TextContent);
        Assert.Contains("You are responsible for who you invite to shared trips", termsSection.TextContent);
        Assert.Contains("Keep your account credentials secure", termsSection.TextContent);
        Assert.NotNull(termsSection.QuerySelector("svg[aria-hidden='true']"));
        Assert.Contains("Bookings and services remain subject to the provider's own terms and conditions", termsSection.TextContent);
    }

    [Fact]
    public void NotFoundPage_RendersTheSameHeaderAndHomeBreadcrumb()
    {
        var cut = Render<TripPlanner.Web.Components.Pages.NotFound>();
        AssertBreadcrumbs(cut, "Not Found");
    }

    [Fact]
    public void ErrorPage_RendersTheSameHeaderAndHomeBreadcrumb()
    {
        var cut = Render<Error>();
        AssertBreadcrumbs(cut, "Error");
    }

    private static void AssertBreadcrumbs<TComponent>(IRenderedComponent<TComponent> cut, string currentPage)
        where TComponent : Microsoft.AspNetCore.Components.IComponent
    {
        var breadcrumb = Assert.Single(cut.FindAll("nav[aria-label='Breadcrumb']"));
        Assert.Equal(["Home", currentPage],
            breadcrumb.QuerySelectorAll(".breadcrumb-item").Select(item => item.TextContent.Trim()));
        var home = Assert.Single(breadcrumb.QuerySelectorAll("a"));
        Assert.Equal("Home", home.TextContent);
        Assert.Equal("/", home.GetAttribute("href"));
        var current = Assert.Single(breadcrumb.QuerySelectorAll("[aria-current='page']"));
        Assert.Equal(currentPage, current.TextContent);
        Assert.Null(current.QuerySelector("a"));
        Assert.Equal("HEADER", breadcrumb.ParentElement?.TagName);
        Assert.Equal(currentPage, cut.Find("h1").TextContent);
        Assert.Single(cut.FindAll("h1"));
        Assert.NotNull(cut.Find("header.entry-page-heading .entry-page-icon svg[aria-hidden='true']"));
    }

    [Fact]
    public void AnonymousHome_RendersPublicContentWithoutCallingProtectedTrips()
    {
        var client = new ThrowingTripApiClient();
        var dashboard = new ThrowingDashboardApiClient();
        this.AddAuthorization().SetNotAuthorized();
        Services.AddSingleton<ITripApiClient>(client);
        Services.AddSingleton<IDashboardApiClient>(dashboard);

        var cut = Render<CascadingAuthenticationState>(parameters => parameters.AddChildContent<HomePage>());

        Assert.Contains("Sign in", cut.Markup);
        Assert.DoesNotContain("Recent trips", cut.Markup);
        Assert.False(client.WasCalled);
        Assert.False(dashboard.WasCalled);
        Assert.Equal("Plan your next great trip before you pack.", Assert.Single(cut.FindAll("h1")).TextContent);
        Assert.NotNull(cut.Find(".dash-hero h1"));
        Assert.Empty(cut.FindAll("nav[aria-label='Breadcrumb']"));
    }

    private sealed class ThrowingTripApiClient : ITripApiClient
    {
        public bool WasCalled { get; private set; }
        public Task<TripListResponse> GetTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default) { WasCalled = true; throw new InvalidOperationException("Public pages must not load protected trip data."); }
        public Task<IReadOnlyList<TripSummary>> GetRecentAsync(int? limit = null, CancellationToken ct = default) { WasCalled = true; throw new InvalidOperationException("Public pages must not load protected trip data."); }
        public Task<TripDetail?> GetDetailAsync(Guid tripId, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task<CreateTripResponse> CreateAsync(CreateTripRequest request, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task<CreateTripResponse> UpdateAsync(Guid tripId, UpdateTripRequest request, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task DeleteTripAsync(Guid tripId, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task CreateLegAsync(Guid tripId, CreateTripLegRequest request, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task UpdateLegAsync(Guid tripId, Guid tripLegId, UpdateTripLegRequest request, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task DeleteLegAsync(Guid tripId, Guid tripLegId, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task<TripLegDefaultsResponse?> GetLegDefaultsAsync(Guid tripId, CancellationToken ct = default) => Task.FromResult<TripLegDefaultsResponse?>(null);
        public Task CreateItemAsync(Guid tripId, CreateTrackedItemRequest request, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task UpdateItemAsync(Guid tripId, Guid trackedItemId, UpdateTrackedItemRequest request, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task DeleteItemAsync(Guid tripId, Guid trackedItemId, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task<TripTimelineResponse?> GetTimelineAsync(Guid tripId, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task<IReadOnlyList<TripShareMember>> GetSharesAsync(Guid tripId, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task<IReadOnlyList<DirectoryUserResult>> SearchDirectoryUsersAsync(Guid tripId, string query, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task<TripShareMember> UpsertShareAsync(Guid tripId, UpsertTripShareRequest request, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task<TripShareMember> UpdateShareAccessAsync(Guid tripId, string userId, UpdateTripShareAccessRequest request, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task RemoveShareAsync(Guid tripId, string userId, CancellationToken ct = default) { WasCalled = true; throw new NotSupportedException(); }
        public Task<IReadOnlyList<TripPlanner.Contracts.Places.PlaceSuggestion>> SuggestPlacesAsync(string query, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<TripPlanner.Contracts.Places.PlaceSuggestion>>(Array.Empty<TripPlanner.Contracts.Places.PlaceSuggestion>());
        public Task<TripPlanner.Contracts.Trips.TripMapResponse> GetTripMapAsync(Guid tripId, CancellationToken ct = default) => Task.FromResult(new TripPlanner.Contracts.Trips.TripMapResponse(Array.Empty<TripPlanner.Contracts.Trips.TripMapLocation>()));
    }
}
