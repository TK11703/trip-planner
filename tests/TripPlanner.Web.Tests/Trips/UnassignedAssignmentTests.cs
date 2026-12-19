using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Features.Feedback;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Infrastructure;
using TripPlanner.Web.Tests.TripItems;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

public sealed class UnassignedAssignmentTests : BunitContext
{
    private static readonly Guid StayLegId = Guid.Parse("20000000-0000-0000-0000-0000000000a1");

    public UnassignedAssignmentTests()
    {
        Services.AddSingleton<IFeedbackService, FeedbackService>();
        Services.AddSingleton<TripPlanner.Web.Features.Profile.IProfileApiClient>(new TripPlanner.Web.Tests.Profile.RecordingProfileApiClient(TripPlanner.Web.Tests.Profile.ProfileTestData.CompleteProfile()));
        Services.AddSingleton<TripPlanner.Web.Features.TripUpdates.ITripUpdatesApiClient>(new StubTripUpdatesApiClient());
        Services.AddSingleton<TripPlanner.Web.Features.Timezones.ITimezoneOptionsProvider>(new TripPlanner.Web.Features.Timezones.TimezoneOptionsProvider());
        Services.AddSingleton<TripPlanner.Web.Features.Maps.IMapPreferenceProvider>(new StubMapPreferenceProvider());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    /// <summary>The representative trip plus a stay that covers the unassigned "Pack" item.</summary>
    private static TripDetail TripWithCoveringStay(TripAccessLevel access = TripAccessLevel.Owner)
    {
        var trip = TripFixtures.Representative();
        var stay = new TripLegDto(StayLegId, trip.TripId, "Hotel Kabuki", null, null,
            new DateTime(2026, 7, 10, 12, 0, 0), "America/New_York", null,
            new DateTime(2026, 7, 13, 23, 0, 0), "America/New_York", null, null, 9, TripLegKinds.Stay);
        return trip with { Legs = [.. trip.Legs, stay], IsOwner = access == TripAccessLevel.Owner, AccessLevel = access };
    }

    private (IRenderedComponent<TripDetails> Cut, StubTripApiClient Api) RenderTrip(TripDetail trip)
    {
        var api = new StubTripApiClient();
        api.Details[trip.TripId] = trip;
        Services.AddSingleton<ITripApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/trips/{trip.TripId:D}?tab=details&view=table");
        var cut = Render<TripDetails>(parameters => parameters.Add(component => component.TripId, trip.TripId));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-testid='unassigned-list']")));
        return (cut, api);
    }

    [Fact]
    public void ACoveringLegIsOfferedAndAssigningSendsTheWholeItemWithOnlyTheLegChanged()
    {
        var trip = TripWithCoveringStay();
        var (cut, api) = RenderTrip(trip);
        api.ItemMutation = () =>
        {
            api.Details[trip.TripId] = trip with
            {
                TrackedItems = [.. trip.TrackedItems.Select(item => item.TrackedItemId == TripFixtures.UnassignedItemId ? item with { TripLegId = StayLegId } : item)]
            };
            return Task.CompletedTask;
        };

        var row = cut.FindAll("[data-testid='unassigned-item']").Single(item => item.TextContent.Contains("Pack"));
        var select = row.QuerySelector("[data-testid='unassigned-leg-select']")!;
        Assert.Equal(["Choose a leg", "Hotel Kabuki"], select.QuerySelectorAll("option").Select(option => option.TextContent.Trim()));
        Assert.True(row.QuerySelector("[data-testid='unassigned-assign']")!.HasAttribute("disabled"));

        select.Change(StayLegId.ToString());
        row.QuerySelector("[data-testid='unassigned-assign']")!.Click();

        cut.WaitForAssertion(() =>
        {
            var update = Assert.Single(api.ItemUpdates);
            var original = trip.TrackedItems.Single(item => item.TrackedItemId == TripFixtures.UnassignedItemId);
            Assert.Equal(TripFixtures.UnassignedItemId, update.TrackedItemId);
            Assert.Equal(TrackedItemUpdateMapper.ToUpdateRequest(original, StayLegId), update.Request);
            Assert.Single(cut.FindAll("[data-testid='unassigned-item']"));
        });
        var notice = Assert.Single(Services.GetRequiredService<IFeedbackService>().Notices);
        Assert.Equal("Item assigned to Hotel Kabuki", notice.Message);
        Assert.Equal(FeedbackKind.Success, notice.Kind);
    }

    [Fact]
    public void ARefusedAssignmentShowsTheReasonNextToTheItemAndChangesNothing()
    {
        var trip = TripWithCoveringStay();
        var (cut, api) = RenderTrip(trip);
        api.ItemMutation = () => Task.FromException(new InvalidOperationException("That leg does not cover the item."));

        var row = cut.FindAll("[data-testid='unassigned-item']").Single(item => item.TextContent.Contains("Pack"));
        row.QuerySelector("[data-testid='unassigned-leg-select']")!.Change(StayLegId.ToString());
        row.QuerySelector("[data-testid='unassigned-assign']")!.Click();

        cut.WaitForAssertion(() =>
        {
            var current = cut.FindAll("[data-testid='unassigned-item']").Single(item => item.TextContent.Contains("Pack"));
            Assert.Equal("That leg does not cover the item.", current.QuerySelector("[data-testid='unassigned-error']")!.TextContent.Trim());
        });
        Assert.Empty(Services.GetRequiredService<IFeedbackService>().Notices);
        Assert.Equal(2, cut.FindAll("[data-testid='unassigned-item']").Count);
    }

    [Fact]
    public void AnItemNoLegCoversExplainsWhyAndLinksToAddALeg()
    {
        var (cut, _) = RenderTrip(TripWithCoveringStay());

        var missingLeg = cut.FindAll("[data-testid='unassigned-item']").Single(item => item.TextContent.Contains("Review transfer"));

        Assert.Equal(2, cut.FindAll("[data-testid='unassigned-item']").Count);
        Assert.Contains("No leg covers this date.", missingLeg.TextContent, StringComparison.Ordinal);
        Assert.Contains("/legs/new", missingLeg.QuerySelector("a[data-tp-edit='leg:new']")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Empty(missingLeg.QuerySelectorAll("[data-testid='unassigned-assign']"));
    }

    [Fact]
    public void TheTableRowOffersTheSameControl()
    {
        var (cut, _) = RenderTrip(TripWithCoveringStay());

        var tableRow = cut.Find($"tr#item-{TripFixtures.UnassignedItemId}");

        Assert.NotNull(tableRow.QuerySelector("[data-testid='unassigned-leg-select']"));
        Assert.NotNull(tableRow.QuerySelector("[data-testid='unassigned-assign']"));
    }

    [Fact]
    public void ViewersSeeTheUnassignedItemsButNoAssignmentControls()
    {
        var (cut, _) = RenderTrip(TripWithCoveringStay(TripAccessLevel.Viewer));

        Assert.Equal(2, cut.FindAll("[data-testid='unassigned-item']").Count);
        Assert.Empty(cut.FindAll("[data-testid='unassigned-leg-select'], [data-testid='unassigned-assign']"));
    }
}
