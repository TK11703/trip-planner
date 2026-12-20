using Bunit;
using TripPlanner.Web.Components.Dashboard;
using TripPlanner.Web.Features.Dashboard;
using Xunit;

namespace TripPlanner.Web.Tests.Dashboard;

public sealed class NowEmptyCardTests : BunitContext
{
    private IRenderedComponent<NowEmptyCard> Card(NowEmptyKind kind)
        => Render<NowEmptyCard>(p => p.Add(c => c.Kind, kind));

    [Theory]
    [InlineData(NowEmptyKind.NoTrips, "no-trips", "Plan a trip")]
    [InlineData(NowEmptyKind.NoUpcoming, "no-upcoming", "Nothing coming up")]
    public void RendersTheHeading_AndExactlyOnePrimaryPlanATripAction(NowEmptyKind kind, string data, string heading)
    {
        var cut = Card(kind);

        Assert.Equal(data, cut.Find("section.dash-now-empty").GetAttribute("data-kind"));
        var h2 = cut.Find("h2#dash-now-heading");
        Assert.Equal(heading, h2.TextContent);
        Assert.Equal("-1", h2.GetAttribute("tabindex"));
        Assert.Equal("dash-now-heading", cut.Find("section").GetAttribute("aria-labelledby"));

        var action = Assert.Single(cut.FindAll("a.btn-primary"));
        Assert.Equal("Plan a trip", action.TextContent);
        Assert.Equal("/trips/new?returnUrl=%2F", action.GetAttribute("href"));
        Assert.Single(cut.FindAll("a"));
    }

    [Theory]
    [InlineData(NowEmptyKind.NoTrips)]
    [InlineData(NowEmptyKind.NoUpcoming)]
    public void HasNoStatusProgressOrErrorContent(NowEmptyKind kind)
    {
        var cut = Card(kind);

        Assert.Empty(cut.FindAll(".dash-status"));
        Assert.Empty(cut.FindAll(".dash-progress"));
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.Empty(cut.FindAll("[role=status]"));
        Assert.Empty(cut.FindAll("ol"));
    }

    [Theory]
    [InlineData(NowEmptyKind.NoTrips)]
    [InlineData(NowEmptyKind.NoUpcoming)]
    public void TheLead_AvoidsTheOutdatedBrandTerms(NowEmptyKind kind)
    {
        var text = Card(kind).Markup;

        foreach (var term in new[] { "Journey", "Explore", "expedition", "trailhead", "Base camp", "adventure", "Scout" })
        {
            Assert.DoesNotContain(term, text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void DoesNotReuseTheTripsPagesEmptyState()
    {
        var cut = Card(NowEmptyKind.NoTrips);

        Assert.DoesNotContain("empty-trip", cut.Markup);
        Assert.DoesNotContain("No trips yet", cut.Markup);
    }
}
