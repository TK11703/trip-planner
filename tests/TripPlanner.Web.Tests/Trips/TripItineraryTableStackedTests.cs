using Bunit;
using TripPlanner.Web.Components.Trips;
using TripPlanner.Web.Features.Trips;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

public class TripItineraryTableStackedTests : BunitContext
{
    private IRenderedComponent<TripItineraryTable> RenderGrouped()
    {
        var model = TripPrintFormatting.BuildItineraryTable(TripFixtures.Representative());
        return Render<TripItineraryTable>(parameters => parameters
            .Add(component => component.Model, model)
            .Add(component => component.GroupByLeg, true));
    }

    [Fact]
    public void Table_DeclaresExplicitRoles_SoStackedCssKeepsTableSemantics()
    {
        var cut = RenderGrouped();

        Assert.All(cut.FindAll("table.tp-itinerary-table"), table => Assert.Equal("table", table.GetAttribute("role")));
        Assert.All(cut.FindAll("thead"), head => Assert.Equal("rowgroup", head.GetAttribute("role")));
        Assert.All(cut.FindAll("tbody"), body => Assert.Equal("rowgroup", body.GetAttribute("role")));
        Assert.All(cut.FindAll("thead th"), th => Assert.Equal("columnheader", th.GetAttribute("role")));
        Assert.All(cut.FindAll("tr.tp-itinerary-item"), row => Assert.Equal("row", row.GetAttribute("role")));
    }

    [Fact]
    public void ItemCells_CarryTheirColumnLabel()
    {
        var cut = RenderGrouped();

        var row = cut.FindAll("tr.tp-itinerary-item").First();
        var labels = row.QuerySelectorAll("td").Select(td => td.GetAttribute("data-label")).ToArray();

        Assert.Equal(new[] { "Title", "Location", "Start", "End", "Confirmation", "Cost" }, labels);
        Assert.All(row.QuerySelectorAll("td"), td => Assert.Equal("cell", td.GetAttribute("role")));
    }

    [Fact]
    public void ExistingIdsAndActionsAreUnchanged()
    {
        var cut = RenderGrouped();

        Assert.NotNull(cut.Find($"#leg-{TripFixtures.ArrivalLegId}"));
        Assert.NotNull(cut.Find($"#item-{TripFixtures.WalkItemId}"));
        Assert.NotNull(cut.Find("#unassigned-items"));
    }
}
