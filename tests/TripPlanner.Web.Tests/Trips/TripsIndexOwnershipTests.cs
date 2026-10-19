using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Infrastructure;

namespace TripPlanner.Web.Tests.Trips;

public sealed class TripsIndexOwnershipTests : BunitContext
{
    [Fact]
    public void TripsIndexRequestsOwnedTripsAndDescribesAnOwnedList()
    {
        var api = new StubTripApiClient();
        Services.AddSingleton<ITripApiClient>(api);

        var cut = Render<TripsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(1, api.OwnedRequestCount);
            Assert.Contains("travel plans you own", cut.Markup, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("shared with you", cut.Markup, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task TripsIndexPreservesLoadingErrorAndPaginationForOwnedResults()
    {
        var pending = new TaskCompletionSource<TripListResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var api = new StubTripApiClient
        {
            TripListHandler = (_, _, _) => pending.Task
        };
        Services.AddSingleton<ITripApiClient>(api);

        var cut = Render<TripsIndex>();
        Assert.Contains("Loading trips...", cut.Markup);
        Assert.Equal(1, api.OwnedRequestCount);

        pending.SetResult(new TripListResponse(
        [
            new TripSummary(Guid.NewGuid(), "Owned page trip", new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 5),
                DateTimeOffset.UtcNow, 0, TripAccessLevel.Owner, true)
        ], 2, 1, 3));

        await cut.InvokeAsync(() => Task.CompletedTask);
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Owned page trip", cut.Markup);
            Assert.Equal("/trips?page=1&pageSize=1", cut.Find("nav[aria-label='Trips pages'] a").GetAttribute("href"));
            Assert.Equal("/trips?page=3&pageSize=1", cut.FindAll("nav[aria-label='Trips pages'] a")[1].GetAttribute("href"));
        });
    }

    [Fact]
    public void TripsIndexPreservesItsErrorStateForOwnedListFailures()
    {
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient
        {
            TripListFailure = new InvalidOperationException("Owned list unavailable.")
        });

        var cut = Render<TripsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("We couldn't load your trips right now.", cut.Markup);
            Assert.Contains("Owned list unavailable.", cut.Markup);
        });
    }
}
