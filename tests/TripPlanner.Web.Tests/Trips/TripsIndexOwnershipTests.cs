using Bunit;
using AngleSharp.Html.Dom;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components;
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
            Assert.Equal(1, api.FilteredRequestCount);
            Assert.Equal(TripListScope.Owned, api.RequestedScope);
            Assert.Contains("you own", cut.Markup, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("shared with you", cut.Markup, StringComparison.OrdinalIgnoreCase);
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
        Assert.Equal(1, api.FilteredRequestCount);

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

    [Fact]
    public void TripsIndexLoadsQueryBoundFiltersAndPreservesThemOnPagination()
    {
        var api = new StubTripApiClient
        {
            TripListResponseOverride = new TripListResponse(
                [new TripSummary(Guid.NewGuid(), "Kyoto", new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30), DateTimeOffset.UtcNow, 0)],
                2, 24, 60)
        };
        Services.AddSingleton<ITripApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo(
            "/trips?scope=shared&q=Kyoto&from=2026-04-01&to=2026-04-30&page=2&pageSize=24");

        var cut = Render<TripsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(1, api.FilteredRequestCount);
            Assert.Equal(TripListScope.Shared, api.RequestedScope);
            Assert.Equal("Kyoto", api.RequestedSearch);
            Assert.Equal(new DateOnly(2026, 4, 1), api.RequestedDateFrom);
            Assert.Equal(new DateOnly(2026, 4, 30), api.RequestedDateTo);
            Assert.Equal(2, api.RequestedPage);
            Assert.Equal(24, api.RequestedPageSize);
            Assert.Equal("Kyoto", cut.Find("#trip-search").GetAttribute("value"));
            Assert.Equal("2026-04-01", cut.Find("#trip-date-from").GetAttribute("value"));
            Assert.Equal("2026-04-30", cut.Find("#trip-date-to").GetAttribute("value"));
            Assert.Equal(
                ["/trips?page=1&pageSize=24&q=Kyoto&from=2026-04-01&to=2026-04-30&scope=shared",
                 "/trips?page=3&pageSize=24&q=Kyoto&from=2026-04-01&to=2026-04-30&scope=shared"],
                cut.FindAll("nav[aria-label='Trips pages'] a").Select(link => link.GetAttribute("href")));
            Assert.Empty(cut.FindAll(".trips-filter-placeholder"));
        });
    }

    [Fact]
    public void ApplyingFiltersResetsPaginationAndKeepsTheFilterStateInTheUrl()
    {
        var api = new StubTripApiClient();
        Services.AddSingleton<ITripApiClient>(api);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/trips?page=3&pageSize=24");

        var cut = Render<TripsIndex>();
        cut.Find("#trip-search").Change("Kyoto & Osaka");
        cut.Find("#trip-date-from").Change("2026-04-01");
        cut.Find("#trip-date-to").Change("2026-04-30");
        cut.Find("#trip-scope").Change("shared");

        cut.Find("form.trips-filter-card").Submit();

        Assert.EndsWith(
            "/trips?page=1&pageSize=24&q=Kyoto%20%26%20Osaka&from=2026-04-01&to=2026-04-30&scope=shared",
            navigation.Uri,
            StringComparison.Ordinal);
        Assert.Equal(2, api.FilteredRequestCount);
        Assert.Equal(TripListScope.Shared, api.RequestedScope);
        Assert.Equal("Kyoto & Osaka", api.RequestedSearch);
        Assert.Equal(new DateOnly(2026, 4, 1), api.RequestedDateFrom);
        Assert.Equal(new DateOnly(2026, 4, 30), api.RequestedDateTo);
    }

    [Fact]
    public void InvalidDateRangeIsShownAndDoesNotIssueAnotherRequest()
    {
        var api = new StubTripApiClient();
        Services.AddSingleton<ITripApiClient>(api);

        var cut = Render<TripsIndex>();
        cut.Find("#trip-date-from").Change("2026-04-30");
        cut.Find("#trip-date-to").Change("2026-04-01");

        cut.Find("form.trips-filter-card").Submit();

        Assert.Equal(1, api.FilteredRequestCount);
        Assert.Contains("The start date must be on or before the end date.", cut.Markup);
        Assert.Contains("Correct the filter values and submit again", cut.Markup);
    }

    [Theory]
    [InlineData("/trips")]
    [InlineData("/trips?q=Kyoto&from=2026-04-01&to=2026-04-30&scope=shared&page=2&pageSize=24")]
    public void ClearingFiltersResetsAppliedAndUnsubmittedValues(string initialUrl)
    {
        var api = new StubTripApiClient();
        Services.AddSingleton<ITripApiClient>(api);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(initialUrl);
        var cut = Render<TripsIndex>();
        cut.Find("#trip-search").Change("Osaka");
        cut.Find("#trip-date-from").Change("2027-09-13");
        cut.Find("#trip-date-to").Change("2027-09-20");
        cut.Find("#trip-scope").Change("shared");

        cut.Find("button[aria-label='Clear filters']").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("http://localhost/trips", navigation.Uri);
            Assert.Equal(string.Empty, ((IHtmlInputElement)cut.Find("#trip-search")).Value);
            Assert.Equal(string.Empty, ((IHtmlInputElement)cut.Find("#trip-date-from")).Value);
            Assert.Equal(string.Empty, ((IHtmlInputElement)cut.Find("#trip-date-to")).Value);
            Assert.Equal("owned", ((IHtmlSelectElement)cut.Find("#trip-scope")).Value);
            Assert.Null(cut.Find("#trip-date-to").GetAttribute("min"));
            Assert.Equal(2, cut.FindAll(".trips-filter-placeholder").Count);
            Assert.Equal(TripListScope.Owned, api.RequestedScope);
            Assert.Null(api.RequestedSearch);
            Assert.Null(api.RequestedDateFrom);
            Assert.Null(api.RequestedDateTo);
            Assert.Equal(1, api.RequestedPage);
            Assert.Equal(12, api.RequestedPageSize);
            Assert.NotNull(cut.Find("button[aria-label='Clear filters']"));
        });
    }

    [Fact]
    public void ClearFiltersRemainsAvailableWithNoActiveFilters()
    {
        var api = new StubTripApiClient();
        Services.AddSingleton<ITripApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/trips");
        var cut = Render<TripsIndex>();

        cut.Find("button[aria-label='Clear filters']").Click();

        Assert.NotNull(cut.Find("button[aria-label='Clear filters']"));
        Assert.Equal(2, api.FilteredRequestCount);
        Assert.Equal(TripListScope.Owned, api.RequestedScope);
        Assert.Null(api.RequestedSearch);
        Assert.Null(api.RequestedDateFrom);
        Assert.Null(api.RequestedDateTo);
    }

    [Fact]
    public void ClearFiltersIsAvailableForAnUnsubmittedSharedSelection()
    {
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient());
        Services.GetRequiredService<NavigationManager>().NavigateTo("/trips");
        var cut = Render<TripsIndex>();

        cut.Find("#trip-scope").Change("shared");
        cut.Find("button[aria-label='Clear filters']").Click();

        Assert.Equal("owned", ((IHtmlSelectElement)cut.Find("#trip-scope")).Value);
    }

    [Fact]
    public void ClearingFiltersRemovesValidationErrorsWithoutChangingTheUrl()
    {
        var api = new StubTripApiClient();
        Services.AddSingleton<ITripApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/trips");
        var cut = Render<TripsIndex>();
        cut.Find("#trip-date-from").Change("2027-09-13");
        cut.Find("#trip-date-to").Change("2027-09-12");
        cut.Find("form.trips-filter-card").Submit();
        Assert.NotEmpty(cut.FindAll("[role='alert']"));

        cut.Find("button[aria-label='Clear filters']").Click();

        Assert.Empty(cut.FindAll("[role='alert']"));
        Assert.Equal(2, api.FilteredRequestCount);
        Assert.Null(api.RequestedDateFrom);
        Assert.Null(api.RequestedDateTo);
    }

    [Theory]
    [InlineData("", "2027-09-13")]
    [InlineData("2027-09-12", "2027-09-13")]
    [InlineData("2027-09-20", "2027-09-20")]
    public void SelectingStartDateSetsTheEndDateMinimumAndKeepsAValidEndDate(string endDate, string expectedEndDate)
    {
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient());
        var cut = Render<TripsIndex>();
        cut.Find("#trip-date-to").Change(endDate);

        cut.Find("#trip-date-from").Change("2027-09-13");

        Assert.Equal("2027-09-13", cut.Find("#trip-date-to").GetAttribute("min"));
        Assert.Equal(expectedEndDate, ((IHtmlInputElement)cut.Find("#trip-date-to")).Value);

        cut.Find("#trip-date-from").Change(string.Empty);

        Assert.Null(cut.Find("#trip-date-to").GetAttribute("min"));
        Assert.Equal(expectedEndDate, ((IHtmlInputElement)cut.Find("#trip-date-to")).Value);
    }

    [Fact]
    public void InvalidDateFromQueryDoesNotSilentlyLoadAnUnfilteredList()
    {
        var api = new StubTripApiClient();
        Services.AddSingleton<ITripApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/trips?from=04-01-2026");

        var cut = Render<TripsIndex>();

        Assert.Equal(0, api.FilteredRequestCount);
        Assert.Contains("Enter valid dates for the selected range.", cut.Markup);
    }

    [Fact]
    public void InvalidSearchFromQueryDoesNotSilentlyLoadAnUnfilteredList()
    {
        var api = new StubTripApiClient();
        Services.AddSingleton<ITripApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo(
            "/trips?q=xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx");

        var cut = Render<TripsIndex>();

        Assert.Equal(0, api.FilteredRequestCount);
        Assert.Contains("Search text must be 100 characters or fewer", cut.Markup);
    }
}
