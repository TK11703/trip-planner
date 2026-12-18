using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Timeline;
using TripPlanner.Web.Components.Timeline;
using TripPlanner.Web.Features.Trips;
using Xunit;

namespace TripPlanner.Web.Tests.Timeline;

public class TripTimelineChipTests : BunitContext
{
    public TripTimelineChipTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static TimelineItem Item(string title, string color, bool startsOutside = false)
        => new(
            Guid.NewGuid(),
            Guid.Empty,
            "activity",
            title,
            null,
            new DateTime(2026, 9, 1, 10, 0, 0),
            "UTC",
            new DateTimeOffset(2026, 9, 1, 10, 0, 0, TimeSpan.Zero),
            null,
            null,
            null,
            color,
            startsOutside,
            false,
            0);

    private IRenderedComponent<TripTimeline> RenderWith(params TimelineItem[] items)
    {
        var legId = Guid.NewGuid();
        var leg = new TimelineLeg(legId, "Paris", null, null,
            new DateTime(2026, 9, 1, 8, 0, 0), "UTC", "UTC",
            new DateTime(2026, 9, 2, 8, 0, 0), "UTC", "UTC", 0,
            items.Select(i => i with { TripLegId = legId }).ToArray());
        var response = new TripTimelineResponse(Guid.NewGuid(), new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 3), 30,
            new[] { leg }, Array.Empty<TimelineItem>());
        Services.AddSingleton<ITripApiClient>(new NavStubTripApiClient(response));

        var cut = Render<TripTimeline>(p => p.Add(x => x.TripId, response.TripId));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".ttl-item")));
        return cut;
    }

    [Fact]
    public void EveryColor_RendersItsChipClass_WithoutAnInlineColorProperty()
    {
        var colors = new[] { "slate", "teal", "blue", "green", "gold", "orange", "red", "purple", "pink", "indigo", "cyan", "lime", "amber", "brown", "magenta", "navy" };
        var cut = RenderWith(colors.Select(c => Item(c, c)).ToArray());

        foreach (var color in colors)
        {
            var chip = cut.FindAll(".ttl-item").Single(e => e.TextContent.Contains(color, StringComparison.Ordinal));
            Assert.Contains($"tp-item-{color}", chip.ClassList);
            Assert.DoesNotContain("--tp-item", chip.GetAttribute("style") ?? string.Empty);
        }
    }

    [Fact]
    public void UnknownColor_FallsBackToSlate()
    {
        var cut = RenderWith(Item("Mystery", "not-a-color"));

        Assert.Contains("tp-item-slate", cut.Find(".ttl-item").ClassList);
    }

    [Fact]
    public void OutsideLegItem_ExposesTheCueToAssistiveTechnology()
    {
        var cut = RenderWith(Item("Early", "blue", startsOutside: true), Item("Inside", "blue"));

        var outside = cut.FindAll(".ttl-item").Single(e => e.TextContent.Contains("Early", StringComparison.Ordinal));
        Assert.Contains("is-outside", outside.ClassList);
        Assert.Contains("(outside leg range)", outside.QuerySelector(".visually-hidden")!.TextContent);
        Assert.NotNull(outside.QuerySelector(".ttl-item-outside-icon"));

        var inside = cut.FindAll(".ttl-item").Single(e => e.TextContent.Contains("Inside", StringComparison.Ordinal));
        Assert.Null(inside.QuerySelector(".ttl-item-outside-icon"));
    }
}
