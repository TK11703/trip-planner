using TripPlanner.Web.Features.EntryPages;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

public class EditorPanelUrlTests
{
    private static readonly Guid TripId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid RecordId = Guid.Parse("20000000-0000-0000-0000-000000000002");

    [Theory]
    [InlineData("item", PanelKind.Item)]
    [InlineData("leg", PanelKind.Leg)]
    public void ExistingRecord_IsParsedFromTheEditValue(string kind, PanelKind expected)
    {
        Assert.True(EntryPageUrls.TryParsePanel($"{kind}:{RecordId:D}", null, null, out var target));

        Assert.Equal(new PanelTarget(expected, RecordId), target);
        Assert.False(target!.IsNew);
    }

    [Fact]
    public void NewItem_CarriesTheLegAndStartFromTheTimelineSlot()
    {
        var legId = Guid.NewGuid();

        Assert.True(EntryPageUrls.TryParsePanel("item:new", legId.ToString("D"), "2026-09-14T09:30:00", out var target));

        Assert.True(target!.IsNew);
        Assert.Equal(legId, target.LegId);
        Assert.Equal(new DateTime(2026, 9, 14, 9, 30, 0), target.StartLocal);
    }

    [Fact]
    public void NewLeg_IgnoresItemPrefill()
    {
        Assert.True(EntryPageUrls.TryParsePanel("leg:new", Guid.NewGuid().ToString("D"), "not-a-time", out var target));

        Assert.Equal(PanelTarget.NewLeg(), target);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("item")]
    [InlineData("item:")]
    [InlineData("item:not-a-guid")]
    [InlineData("trip:new")]
    [InlineData("ITEM:new")]
    [InlineData("leg:20000000-0000-0000-0000-000000000002-extra")]
    [InlineData("item:20000000000000000000000000000002")]
    public void MalformedEditValues_AreIgnored(string? edit)
    {
        Assert.False(EntryPageUrls.TryParsePanel(edit, null, null, out var target));
        Assert.Null(target);
    }

    [Fact]
    public void OverlongEditValue_IsIgnored()
    {
        Assert.False(EntryPageUrls.TryParsePanel("item:" + new string('a', 200), null, null, out _));
    }

    [Theory]
    [InlineData("nope", null)]
    [InlineData(null, "2026-09-14 09:30")]
    [InlineData(null, "2026-09-14T09:30")]
    public void NewItem_WithMalformedPrefill_IsIgnored(string? legId, string? startLocal)
    {
        Assert.False(EntryPageUrls.TryParsePanel("item:new", legId, startLocal, out _));
    }

    [Fact]
    public void TripPanel_KeepsTabViewAndDate_AndRoundTripsThroughTheParser()
    {
        var target = PanelTarget.NewItem(RecordId, new DateTime(2026, 9, 14, 9, 0, 0));

        var url = EntryPageUrls.TripPanel(TripId, target, "timeline", new DateOnly(2026, 9, 14), "details");

        Assert.Equal(
            $"/trips/{TripId:D}?view=timeline&date=2026-09-14&tab=details&edit=item:new&legId={RecordId:D}&startLocal=2026-09-14T09:00:00",
            url);
        var query = System.Web.HttpUtility.ParseQueryString(new Uri("https://localhost" + url).Query);
        Assert.True(EntryPageUrls.TryParsePanel(query["edit"], query["legId"], query["startLocal"], out var parsed));
        Assert.Equal(target, parsed);
    }

    [Fact]
    public void TripPanel_WithoutViewState_StartsTheQueryWithEdit()
    {
        Assert.Equal($"/trips/{TripId:D}?edit=leg:{RecordId:D}", EntryPageUrls.TripPanel(TripId, PanelTarget.ForLeg(RecordId)));
    }

    [Fact]
    public void ReturnUrls_CannotCarryAPanelOpen()
    {
        var url = EntryPageUrls.TripPanel(TripId, PanelTarget.ForItem(RecordId), "table");

        Assert.Equal("/trips", EntryPageUrls.NormalizeReturnUrl(url));
    }
}
