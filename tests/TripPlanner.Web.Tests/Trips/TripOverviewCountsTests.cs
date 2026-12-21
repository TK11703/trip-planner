using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Features.Timezones;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Infrastructure;
using TripPlanner.Web.Tests.TripItems;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

/// <summary>Feature 049: the Overview summary shows count chips and an access chip with an icon, and the title wraps.</summary>
public class TripOverviewCountsTests : BunitContext
{
    private bool _servicesConfigured;
    private readonly StubTripApiClient _api = new();

    public TripOverviewCountsTests()
    {
        Services.AddSingleton<TripPlanner.Web.Features.Feedback.IFeedbackService, TripPlanner.Web.Features.Feedback.FeedbackService>();
        Services.AddSingleton<TripPlanner.Web.Features.Profile.IProfileApiClient>(new TripPlanner.Web.Tests.Profile.RecordingProfileApiClient(TripPlanner.Web.Tests.Profile.ProfileTestData.CompleteProfile()));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TripDetails> RenderDetails(TripDetail trip, string tab)
    {
        _api.Details[trip.TripId] = trip;
        if (!_servicesConfigured)
        {
            Services.AddSingleton<ITripApiClient>(_api);
            Services.AddSingleton<TripPlanner.Web.Features.TripUpdates.ITripUpdatesApiClient>(new StubTripUpdatesApiClient());
            Services.AddSingleton<ITimezoneOptionsProvider>(new TimezoneOptionsProvider());
            Services.AddSingleton<TripPlanner.Web.Features.Maps.IMapPreferenceProvider>(new StubMapPreferenceProvider());
            _servicesConfigured = true;
        }

        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo($"/trips/{trip.TripId:D}?tab={tab}");
        var cut = Render<TripDetails>(parameters => parameters.Add(component => component.TripId, trip.TripId));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-summary-card")));
        return cut;
    }

    private static string[] ChipTexts(IRenderedComponent<TripDetails> cut) =>
        cut.FindAll(".trip-counts .tp-count-chip").Select(chip => chip.TextContent.Trim()).ToArray();

    [Fact]
    public void Chips_ShowAnIconAndSingularOrPluralText_ForEveryCount()
    {
        var representative = TripFixtures.Representative();
        var oneItem = representative with { TrackedItems = [representative.TrackedItems[0]] };
        var twelveItems = representative with { TrackedItems = Enumerable.Repeat(representative.TrackedItems[0], 12).ToArray() };
        var oneLeg = TripFixtures.WithStayLeg();

        Assert.Equal(["0 legs", "0 items"], ChipTexts(RenderDetails(TripFixtures.Empty(), "overview")));
        Assert.Equal(["3 legs", "4 items"], ChipTexts(RenderDetails(representative, "overview")));
        Assert.Equal(["3 legs", "1 item"], ChipTexts(RenderDetails(oneItem, "overview")));
        Assert.Equal(["3 legs", "12 items"], ChipTexts(RenderDetails(twelveItems, "overview")));
        Assert.Equal(["1 leg", "0 items"], ChipTexts(RenderDetails(oneLeg, "overview")));

        var cut = RenderDetails(representative, "overview");
        Assert.All(cut.FindAll(".trip-counts .tp-count-chip"), chip => Assert.NotNull(chip.QuerySelector("svg[aria-hidden='true']")));
    }

    [Theory]
    [InlineData("overview")]
    [InlineData("details")]
    [InlineData("map")]
    public void Chips_AppearOnEverySection_AndAreHiddenFromPrint(string tab)
    {
        var cut = RenderDetails(TripFixtures.Representative(), tab);

        Assert.Equal(["3 legs", "4 items"], ChipTexts(cut));
        var list = cut.Find(".trip-counts");
        Assert.Equal("Trip size", list.GetAttribute("aria-label"));
        Assert.Contains("d-print-none", list.ClassList);
    }

    [Fact]
    public void TheSummaryCard_KeepsTwoColumns_WithTheDatesAndCountsInTheFirst()
    {
        var cut = RenderDetails(TripFixtures.Representative(), "overview");

        var row = cut.Find(".trip-summary-card .row");
        Assert.Equal(2, row.Children.Length);
        var first = row.Children[0];
        Assert.Equal("Traveling from Jul 14, 2026 to Jul 20, 2026", first.QuerySelector(".trip-travel-dates")!.TextContent);
        Assert.NotNull(first.QuerySelector(".trip-counts"));
        Assert.NotNull(row.Children[1].QuerySelector(".trip-header-actions"));
    }

    [Theory]
    [InlineData(TripAccessLevel.Viewer, "Shared - Viewer")]
    [InlineData(TripAccessLevel.Collaborator, "Shared - Collaborator")]
    public void TheAccessChip_HasAnIconAndItsText_AndAddsNoControls(TripAccessLevel access, string text)
    {
        var trip = TripFixtures.Representative() with { IsOwner = false, AccessLevel = access };
        var cut = RenderDetails(trip, "overview");

        var badge = cut.Find("p > .badge");
        Assert.Equal(text, badge.TextContent.Trim());
        Assert.NotNull(badge.QuerySelector("svg[aria-hidden='true']"));
        Assert.Empty(badge.QuerySelectorAll("a, button"));
        Assert.Empty(cut.FindAll("[data-testid='trip-more-menu']"));
        Assert.Equal(access == TripAccessLevel.Collaborator, cut.FindAll("[data-testid='trip-add-menu']").Count == 1);
    }

    [Fact]
    public void TheHeading_WrapsItsTitle_AndKeepsTheFullNameInTheTitleAttribute()
    {
        var longName = new string('W', 150);
        var cut = RenderDetails(TripFixtures.Representative() with { Name = longName }, "overview");

        var header = cut.Find("header.entry-page-heading");
        Assert.Contains("entry-page-heading-wrap", header.ClassList);
        var title = header.QuerySelector("h1")!;
        Assert.Equal(longName, title.GetAttribute("title"));
        Assert.Equal("-1", title.GetAttribute("tabindex"));
        Assert.Equal(longName, title.TextContent);
    }

    [Fact]
    public void OtherPageHeadings_DoNotGetTheWrapModifier()
    {
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient());

        var cut = Render<TripsIndex>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("header.entry-page-heading")));

        Assert.DoesNotContain("entry-page-heading-wrap", cut.Find("header.entry-page-heading").ClassList);
    }
}
