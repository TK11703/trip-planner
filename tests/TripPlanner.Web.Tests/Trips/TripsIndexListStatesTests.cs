using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.EmailIngestion;
using TripPlanner.Web.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

/// <summary>
/// Feature 050: the Trips list states carry the shared state pattern (class and a decorative icon) while keeping their
/// text, role, and the card markup; the grid and pager gain their hooks. Texts and roles are also guarded by
/// <see cref="ListPagesHooksTests"/>.
/// </summary>
public sealed class TripsIndexListStatesTests : BunitContext
{
    public TripsIndexListStatesTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private static TripSummary Trip(string name) =>
        new(Guid.NewGuid(), name, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6), DateTimeOffset.UtcNow, 3, TripAccessLevel.Owner, true);

    private IRenderedComponent<TripsIndex> RenderTrips(StubTripApiClient api, string? query = null)
    {
        Services.AddSingleton<ITripApiClient>(api);
        if (query is not null)
        {
            Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/trips" + query);
        }

        return Render<TripsIndex>();
    }

    private static void AssertState(AngleSharp.Dom.IElement state, string tone, string text, string? role)
    {
        Assert.Contains("tp-list-state", state.ClassList);
        Assert.Contains($"tp-list-state-{tone}", state.ClassList);
        Assert.Equal(role, state.GetAttribute("role"));
        Assert.Contains(text, state.TextContent);
        var icon = state.FirstElementChild!;
        Assert.Equal("svg", icon.LocalName);
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.Contains("d-print-none", icon.ClassList);
        Assert.Contains("flex-shrink-0", icon.ClassList);
    }

    [Fact]
    public void Loading_IsAListState_WithoutARole()
    {
        var pending = new TaskCompletionSource<TripListResponse>();
        var cut = RenderTrips(new StubTripApiClient { TripListHandler = (_, _, _) => pending.Task });

        AssertState(cut.Find(".tp-list-state"), "info", "Loading trips...", role: null);
    }

    [Fact]
    public void LoadFailure_KeepsItsMessage_InsideAHostDivWithAWarningIcon()
    {
        var cut = RenderTrips(new StubTripApiClient { TripListFailure = new InvalidOperationException("Owned list unavailable.") });

        cut.WaitForAssertion(() =>
        {
            var state = cut.Find(".tp-list-state.tp-list-state-warning");
            Assert.Equal("div", state.LocalName);
            AssertState(state, "warning", "We couldn't load your trips right now.", role: null);
            Assert.Contains("Owned list unavailable.", state.TextContent);
            Assert.NotNull(state.QuerySelector(":scope > .alert"));
        });
    }

    [Fact]
    public void InvalidFilter_KeepsItsStatusAndAlert()
    {
        var cut = RenderTrips(new StubTripApiClient(), "?from=not-a-date");

        cut.WaitForAssertion(() =>
        {
            AssertState(cut.Find(".tp-list-state"), "info", "Correct the filter values and submit again to view trips.", role: "status");
            Assert.Equal("Enter valid dates for the selected range.", cut.Find(".alert.alert-danger[role='alert']").TextContent.Trim());
        });
    }

    [Fact]
    public void SharedEmpty_KeepsItsTextAndStatus()
    {
        var cut = RenderTrips(new StubTripApiClient(), "?scope=shared");

        cut.WaitForAssertion(() => AssertState(cut.Find(".tp-list-state"), "info", "No trips have been shared with you yet.", role: "status"));
    }

    [Fact]
    public void NoMatch_KeepsItsTextAndStatus_AndGainsAnIcon()
    {
        var cut = RenderTrips(new StubTripApiClient(), "?q=zzz");

        cut.WaitForAssertion(() =>
        {
            var state = cut.Find(".tp-list-state");
            AssertState(state, "info", "No trips match these filters. Try a different search, date range, or access type.", role: "status");
            Assert.Contains("alert-info", state.ClassList);
        });
    }

    [Fact]
    public void FirstRun_IsTheUnchangedEmptyState()
    {
        var cut = RenderTrips(new StubTripApiClient());

        cut.WaitForAssertion(() => Assert.Contains("Create your first trip", cut.Markup));
        Assert.Empty(cut.FindAll(".tp-list-state"));
        Assert.Contains("Plan your first trip", cut.Markup);
    }

    [Fact]
    public void Grid_AndPager_GainTheirHooks_AndKeepTheirExistingMarkup()
    {
        var cut = RenderTrips(new StubTripApiClient([Trip("Paris planning"), Trip("Kyoto")]));

        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("a.card.trip-card").Count));

        var grid = cut.Find(".trips-grid");
        foreach (var klass in new[] { "row", "g-3", "mb-3" })
        {
            Assert.Contains(klass, grid.ClassList);
        }

        Assert.Equal(2, grid.QuerySelectorAll(":scope > .col-md-6.col-lg-4").Length);

        var pager = cut.Find("nav.trips-pager");
        Assert.Equal("Trips pages", pager.GetAttribute("aria-label"));
        Assert.Equal("Page 1 of 1 (2 trips)", pager.QuerySelector(".text-secondary")!.TextContent.Trim());
        Assert.Equal(["true", "true"], pager.QuerySelectorAll("a.btn").Select(link => link.GetAttribute("aria-disabled")));
        Assert.Empty(cut.FindAll(".tp-list-state"));
    }

    [Fact]
    public void TripCard_MarkupIsUnchanged()
    {
        var cut = RenderTrips(new StubTripApiClient([Trip("Paris planning")]));

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("a.card.trip-card")));

        var card = cut.Find("a.card.trip-card");
        Assert.Contains("h-100", card.ClassList);
        var name = card.QuerySelector("h3.trip-card-name")!;
        Assert.Equal("Paris planning", name.GetAttribute("title"));
        Assert.Equal("Paris planning", name.TextContent);
        Assert.NotNull(card.QuerySelector(".trip-card-description"));
        Assert.Equal(["3 itinerary items", "Owned"], card.QuerySelectorAll(".badge").Select(badge => badge.TextContent.Trim()));
    }

    [Fact]
    public void FocusOrder_EqualsTheGuardBaseline()
    {
        var cut = RenderTrips(new StubTripApiClient([Trip("Paris planning"), Trip("Kyoto")]));
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("a.card.trip-card").Count));

        Assert.Equal(ListPagesHooksTests.TripsFocusOrder, ListPagesHooksTests.FocusOrder(cut));
    }
}
