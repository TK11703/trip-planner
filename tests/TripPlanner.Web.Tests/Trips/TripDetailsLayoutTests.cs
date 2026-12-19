using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Features.Feedback;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Infrastructure;
using TripPlanner.Web.Tests.TripItems;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

public sealed class TripDetailsLayoutTests : BunitContext
{
    public TripDetailsLayoutTests()
    {
        Services.AddSingleton<IFeedbackService, FeedbackService>();
        Services.AddSingleton<TripPlanner.Web.Features.Profile.IProfileApiClient>(new TripPlanner.Web.Tests.Profile.RecordingProfileApiClient(TripPlanner.Web.Tests.Profile.ProfileTestData.CompleteProfile()));
        Services.AddSingleton<TripPlanner.Web.Features.TripUpdates.ITripUpdatesApiClient>(new StubTripUpdatesApiClient());
        Services.AddSingleton<TripPlanner.Web.Features.Timezones.ITimezoneOptionsProvider>(new TripPlanner.Web.Features.Timezones.TimezoneOptionsProvider());
        Services.AddSingleton<TripPlanner.Web.Features.Maps.IMapPreferenceProvider>(new StubMapPreferenceProvider());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TripDetails> RenderTrip(TripDetail trip, string query)
    {
        var api = new StubTripApiClient();
        api.Details[trip.TripId] = trip;
        Services.AddSingleton<ITripApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/trips/{trip.TripId:D}{query}");
        var cut = Render<TripDetails>(parameters => parameters.Add(component => component.TripId, trip.TripId));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[aria-label='Trip sections']")));
        return cut;
    }

    [Fact]
    public void TheSecondTabIsCalledItineraryAndKeepsItsOldAddress()
    {
        var cut = RenderTrip(TripFixtures.Representative(), "?tab=details");

        var tabs = cut.FindAll("[aria-label='Trip sections'] a");
        Assert.Equal(["Overview", "Itinerary", "Map"], tabs.Select(tab => tab.TextContent.Trim()));
        Assert.Contains("tab=details", tabs[1].GetAttribute("href"), StringComparison.Ordinal);
        Assert.Equal("page", tabs[1].GetAttribute("aria-current"));
    }

    [Theory]
    [InlineData("?tab=overview")]
    [InlineData("?tab=details&view=table")]
    [InlineData("?tab=details&view=timeline")]
    public void TripLevelAddActionsLiveOnlyInTheHeaderMenu(string query)
    {
        var cut = RenderTrip(TripFixtures.Representative(), query);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-testid='trip-add-menu']")));

        Assert.NotEmpty(cut.FindAll("[data-testid='trip-add-menu'] a[data-tp-edit='leg:new']"));
        Assert.Empty(cut.FindAll(".card-header a[data-tp-edit='leg:new'], .card-header a[data-tp-edit='item:new']"));
    }

    [Fact]
    public void AnEmptyTripKeepsALabeledAddLegCallToActionOnOverview()
    {
        var empty = TripFixtures.Empty();

        var overview = RenderTrip(empty, "?tab=overview");
        Assert.Equal("Add leg", overview.Find(".trip-legs-card a[data-tp-edit='leg:new']").TextContent.Trim());
    }
}
