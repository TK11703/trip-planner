using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Timeline;
using TripPlanner.Web.Components.Timeline;
using TripPlanner.Web.Features.Trips;
using Xunit;

namespace TripPlanner.Web.Tests.Timeline;

/// <summary>Feature 049: the Today marker follows the same check as the Today shortcut, and the label column width belongs to CSS.</summary>
public class TripTimelineTodayMarkerTests : BunitContext
{
    public TripTimelineTodayMarkerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TripTimeline> RenderRange(DateOnly start, DateOnly end)
    {
        var legId = Guid.NewGuid();
        var item = new TimelineItem(Guid.NewGuid(), legId, "activity", "Walk", null, start.ToDateTime(new TimeOnly(10, 0)), "UTC",
            new DateTimeOffset(start.ToDateTime(new TimeOnly(10, 0)), TimeSpan.Zero), null, null, null, "teal", false, false, 0);
        var leg = new TimelineLeg(legId, "Paris", null, null, start.ToDateTime(new TimeOnly(8, 0)), "UTC", "UTC",
            end.ToDateTime(new TimeOnly(8, 0)), "UTC", "UTC", 0, [item]);
        var response = new TripTimelineResponse(Guid.NewGuid(), start, end, 30, [leg], []);
        Services.AddSingleton<ITripApiClient>(new NavStubTripApiClient(response));

        var cut = Render<TripTimeline>(p => p.Add(x => x.TripId, response.TripId));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".ttl-item")));
        return cut;
    }

    [Fact]
    public void RangeContainingToday_MarksExactlyThatDay()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var cut = RenderRange(today.AddDays(-1), today.AddDays(2));

        var marker = Assert.Single(cut.FindAll(".ttl-today"));
        Assert.Equal("Today", marker.TextContent);
        var day = marker.Closest(".ttl-day")!;
        Assert.Equal("date", day.GetAttribute("aria-current"));
        Assert.Single(cut.FindAll(".ttl-day[aria-current]"));
        Assert.StartsWith(today.ToString("ddd M/d"), day.QuerySelector(".ttl-day-label")!.TextContent, StringComparison.Ordinal);
        Assert.True(day.FirstElementChild!.ClassList.Contains("ttl-day-label"));
        Assert.True(marker.Closest(".ttl-day-label") is not null);
    }

    [Fact]
    public void RangeInThePastOrFuture_HasNoMarkerAndNoCurrentDate()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        foreach (var (start, end) in new[] { (today.AddDays(-10), today.AddDays(-5)), (today.AddDays(5), today.AddDays(10)) })
        {
            using var context = new BunitContext();
            context.JSInterop.Mode = JSRuntimeMode.Loose;
            var legId = Guid.NewGuid();
            var leg = new TimelineLeg(legId, "Paris", null, null, start.ToDateTime(new TimeOnly(8, 0)), "UTC", "UTC",
                end.ToDateTime(new TimeOnly(8, 0)), "UTC", "UTC", 0, []);
            var response = new TripTimelineResponse(Guid.NewGuid(), start, end, 30, [leg], []);
            context.Services.AddSingleton<ITripApiClient>(new NavStubTripApiClient(response));

            var cut = context.Render<TripTimeline>(p => p.Add(x => x.TripId, response.TripId));
            cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".ttl-day")));

            Assert.False(cut.Instance.TodayInRange);
            Assert.Empty(cut.FindAll(".ttl-today"));
            Assert.Empty(cut.FindAll(".ttl-day[aria-current]"));
        }
    }

    [Fact]
    public async Task TheMarkerAndTheTodayShortcutAgree()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var cut = RenderRange(today.AddDays(-2), today.AddDays(2));
        Assert.True(cut.Instance.TodayInRange);
        Assert.Single(cut.FindAll(".ttl-today"));

        await cut.InvokeAsync(() => cut.Instance.GoToTodayAsync());

        Assert.Equal(today, cut.Instance.CurrentDate);
        var marked = cut.Find(".ttl-day[aria-current='date']").QuerySelector(".ttl-day-label")!.TextContent;
        Assert.StartsWith(today.ToString("ddd M/d"), marked, StringComparison.Ordinal);
    }

    [Fact]
    public void TheMarkerIsHiddenFromPrint()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var cut = RenderRange(today, today.AddDays(1));

        Assert.Contains("d-print-none", cut.Find(".ttl-today").ClassList);
    }

    [Fact]
    public void TheLabelColumnWidthComesFromCss_AndTheTrackGeometryIsUnchanged()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var cut = RenderRange(today, today.AddDays(2));

        var style = cut.Find(".ttl").GetAttribute("style")!;
        Assert.DoesNotContain("--ttl-label-w", style, StringComparison.Ordinal);
        Assert.Contains("--ttl-slot-w:26px", style, StringComparison.Ordinal);
        Assert.Contains("grid-template-columns: var(--ttl-label-w) 3744px;", cut.Find(".ttl-grid").GetAttribute("style"), StringComparison.Ordinal);
        Assert.All(cut.FindAll(".ttl-day"), day => Assert.Contains("width:1248px", day.GetAttribute("style"), StringComparison.Ordinal));
    }
}
