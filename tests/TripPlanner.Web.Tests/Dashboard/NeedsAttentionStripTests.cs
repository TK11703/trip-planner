using Bunit;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Web.Components.Dashboard;
using Xunit;

namespace TripPlanner.Web.Tests.Dashboard;

public sealed class NeedsAttentionStripTests : BunitContext
{
    private IRenderedComponent<NeedsAttentionStrip> Strip(DashboardAttention attention, bool hasTrips = true, bool expanded = true)
        => Render<NeedsAttentionStrip>(p => p
            .Add(c => c.Attention, attention)
            .Add(c => c.HasTrips, hasTrips)
            .Add(c => c.InitiallyExpanded, expanded));

    private static readonly Guid FirstTrip = Guid.Parse("7a0b8d6e-0000-4000-8000-000000000001");

    // Rows.

    [Fact]
    public void OneRow_Drafts_IsAlwaysVisible_WithNoToggle()
    {
        var cut = Strip(new DashboardAttention(3, 0, 0, null, null), expanded: false);

        Assert.Equal("1", cut.Find("section.dash-attention").GetAttribute("data-rows"));
        Assert.Empty(cut.FindAll("button"));
        var row = Assert.Single(cut.FindAll("a.dash-attention-row"));
        Assert.Equal("3 drafts to review", row.TextContent.Trim());
        Assert.Equal("/inbox/drafts", row.GetAttribute("href"));
        Assert.Null(cut.Find("ul.dash-attention-rows").GetAttribute("hidden"));
    }

    [Fact]
    public void OneRow_Items_LinksToTheFirstAffectedTripsUnassignedArea()
    {
        var cut = Strip(new DashboardAttention(0, 2, 1, FirstTrip, "Tokyo spring"), expanded: false);

        var row = Assert.Single(cut.FindAll("a.dash-attention-row"));
        Assert.Equal("2 items need a leg", row.TextContent.Trim());
        Assert.Equal($"/trips/{FirstTrip:D}#unassigned-items", row.GetAttribute("href"));
        Assert.Empty(cut.FindAll("button"));
    }

    [Fact]
    public void TwoRows_ListDraftsFirst_AndEachRowIsOneLinkNamedByItsVisibleText()
    {
        var cut = Strip(new DashboardAttention(3, 2, 2, FirstTrip, "Tokyo spring"));

        var rows = cut.FindAll("a.dash-attention-row");
        Assert.Equal(2, rows.Count);
        Assert.Equal("3 drafts to review", rows[0].TextContent.Trim());
        Assert.Equal("2 items need a leg in 2 trips", rows[1].TextContent.Trim());
        Assert.All(rows, row =>
        {
            Assert.Equal("true", row.QuerySelector(".dash-attention-icon")!.GetAttribute("aria-hidden"));
            Assert.Null(row.GetAttribute("aria-label"));
        });
    }

    [Theory]
    [InlineData(1, 1, "1 draft to review", "1 item needs a leg")]
    [InlineData(99, 99, "99 drafts to review", "99 items need a leg")]
    [InlineData(100, 100, "99+ drafts to review", "99+ items need a leg")]
    public void Wording_IsSingularPluralAndCapped(int drafts, int items, string draftText, string itemText)
    {
        var cut = Strip(new DashboardAttention(drafts, items, 1, FirstTrip, "Trip"));

        var rows = cut.FindAll("a.dash-attention-row").Select(r => r.TextContent.Trim()).ToArray();
        Assert.Equal(new[] { draftText, itemText }, rows);
    }

    [Fact]
    public void TheTripCount_AppearsOnlyAboveOneTrip_AndIsCapped()
    {
        Assert.Equal("5 items need a leg in 2 trips",
            Strip(new DashboardAttention(0, 5, 2, FirstTrip, "Trip")).Find("a.dash-attention-row").TextContent.Trim());
        Assert.Equal("5 items need a leg",
            Strip(new DashboardAttention(0, 5, 1, FirstTrip, "Trip")).Find("a.dash-attention-row").TextContent.Trim());
        Assert.Equal("99+ items need a leg in 99+ trips",
            Strip(new DashboardAttention(0, 200, 150, FirstTrip, "Trip")).Find("a.dash-attention-row").TextContent.Trim());
    }

    // The collapse.

    [Fact]
    public void TwoRows_Collapsed_HideTheListWithTheHiddenAttribute_AndShowAOneLineSummary()
    {
        var cut = Strip(new DashboardAttention(3, 2, 1, FirstTrip, "Trip"), expanded: false);

        var toggle = cut.Find("button.dash-attention-toggle");
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
        Assert.Equal("dash-attention-rows", toggle.GetAttribute("aria-controls"));
        Assert.Equal("3 drafts to review · 2 items need a leg", toggle.TextContent.Trim());
        var list = cut.Find("ul#dash-attention-rows");
        Assert.NotNull(list.GetAttribute("hidden"));
    }

    [Fact]
    public void TwoRows_Expanded_ShowTheList()
    {
        var cut = Strip(new DashboardAttention(3, 2, 1, FirstTrip, "Trip"), expanded: true);

        Assert.Equal("true", cut.Find("button.dash-attention-toggle").GetAttribute("aria-expanded"));
        Assert.Null(cut.Find("ul#dash-attention-rows").GetAttribute("hidden"));
    }

    [Fact]
    public void TheToggle_FlipsAriaExpandedAndHidden_AndTheTravelersChoiceHolds()
    {
        var cut = Strip(new DashboardAttention(3, 2, 1, FirstTrip, "Trip"), expanded: false);

        cut.Find("button.dash-attention-toggle").Click();
        Assert.Equal("true", cut.Find("button.dash-attention-toggle").GetAttribute("aria-expanded"));
        Assert.Null(cut.Find("ul#dash-attention-rows").GetAttribute("hidden"));

        // A re-render with the same parameters keeps the traveler's choice.
        cut.Render();
        Assert.Equal("true", cut.Find("button.dash-attention-toggle").GetAttribute("aria-expanded"));

        cut.Find("button.dash-attention-toggle").Click();
        Assert.Equal("false", cut.Find("button.dash-attention-toggle").GetAttribute("aria-expanded"));
        Assert.NotNull(cut.Find("ul#dash-attention-rows").GetAttribute("hidden"));
    }

    // Quiet states.

    [Fact]
    public void NothingToDo_WithTrips_ShowsAllCaughtUp_UnderAVisuallyHiddenHeading()
    {
        var cut = Strip(new DashboardAttention(0, 0, 0, null, null), hasTrips: true);

        Assert.Equal("All caught up", cut.Find("p.dash-caughtup").TextContent.Trim());
        var heading = cut.Find("h2#dash-attention-heading");
        Assert.Equal("Needs attention", heading.TextContent);
        Assert.Contains("visually-hidden", heading.ClassList);
        Assert.Empty(cut.FindAll("a"));
        Assert.Empty(cut.FindAll("button"));
        Assert.Equal("0", cut.Find("section").GetAttribute("data-rows"));
    }

    [Fact]
    public void NothingToDo_WithNoTrips_RendersNothing()
    {
        var cut = Strip(new DashboardAttention(0, 0, 0, null, null), hasTrips: false);

        Assert.Empty(cut.FindAll("section"));
        Assert.True(string.IsNullOrWhiteSpace(cut.Markup.Replace("<!--!-->", string.Empty)));
    }

    [Fact]
    public void ADraftRow_AppearsEvenWithNoTrips()
    {
        var cut = Strip(new DashboardAttention(2, 0, 0, null, null), hasTrips: false);

        Assert.Equal("2 drafts to review", Assert.Single(cut.FindAll("a.dash-attention-row")).TextContent.Trim());
    }

    [Fact]
    public void Structure_IsANamedSection_WithTheH2AsItsName_AndNoNotificationText()
    {
        var cut = Strip(new DashboardAttention(3, 2, 1, FirstTrip, "Trip"));

        Assert.Equal("dash-attention-heading", cut.Find("section").GetAttribute("aria-labelledby"));
        Assert.Equal("Needs attention", cut.Find("h2#dash-attention-heading").TextContent);
        Assert.DoesNotContain("notification", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(cut.FindAll("[aria-live]"));
    }
}
