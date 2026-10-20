using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Infrastructure;

namespace TripPlanner.Web.Tests.Trips;

public sealed class SharedTripsPageTests : BunitContext
{
    [Fact]
    public void EmptyStateUsesSharedScopeAndHomeSharedBreadcrumbWithoutOwnedCopy()
    {
        var api = new StubTripApiClient();
        Services.AddSingleton<ITripApiClient>(api);

        var cut = Render<Shared>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(1, api.SharedRequestCount);
            Assert.Equal(["Home", "Shared"], cut.FindAll("nav[aria-label='Breadcrumb'] .breadcrumb-item")
                .Select(item => item.TextContent.Trim()));
            Assert.Contains("No trips have been shared with you", cut.Markup, StringComparison.OrdinalIgnoreCase);
            Assert.NotNull(cut.Find(".alert.alert-info[role='status'] svg"));
            Assert.DoesNotContain("Create your first trip", cut.Markup, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void SharedPageIsAnAuthorizedRoute()
    {
        var page = typeof(Shared).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), inherit: true);

        Assert.NotEmpty(page);
        Assert.Contains(typeof(Shared).GetCustomAttributes(inherit: true),
            attribute => attribute is Microsoft.AspNetCore.Components.RouteAttribute route && route.Template == "/shared");
    }

    [Fact]
    public void SharedPageRendersAListAndPaginationForMatchingTrips()
    {
        var api = new StubTripApiClient(
        [
            new TripSummary(Guid.NewGuid(), "Received itinerary", new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 8),
                DateTimeOffset.UtcNow, 1, TripAccessLevel.Viewer, false)
        ]);
        Services.AddSingleton<ITripApiClient>(api);

        var cut = Render<Shared>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Received itinerary", cut.Markup);
            Assert.Contains("Shared trips pages", cut.Markup);
        });
    }

    [Fact]
    public void SharedPagePreservesLoadingAndErrorStates()
    {
        var pending = new TaskCompletionSource<TripListResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var api = new StubTripApiClient
        {
            TripListHandler = (_, _, _) => pending.Task
        };
        Services.AddSingleton<ITripApiClient>(api);

        var cut = Render<Shared>();
        Assert.Contains("Loading shared trips...", cut.Markup);

        pending.SetException(new InvalidOperationException("Shared list unavailable."));
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("We couldn't load shared trips right now.", cut.Markup);
            Assert.Contains("Shared list unavailable.", cut.Markup);
        });
    }

    [Fact]
    public void SharedPageUsesCanonicalPaginationAnchors()
    {
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient
        {
            TripListResponseOverride = new TripListResponse(
            [
                new TripSummary(Guid.NewGuid(), "Shared page item", new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 8),
                    DateTimeOffset.UtcNow, 0, TripAccessLevel.Viewer, false)
            ], 2, 1, 3)
        });

        var cut = Render<Shared>();

        cut.WaitForAssertion(() =>
        {
            var links = cut.FindAll("nav[aria-label='Shared trips pages'] a");
            Assert.Equal("/shared?page=1&pageSize=1", links[0].GetAttribute("href"));
            Assert.Equal("/shared?page=3&pageSize=1", links[1].GetAttribute("href"));
            Assert.Equal("false", links[0].GetAttribute("aria-disabled"));
        });
    }
}
