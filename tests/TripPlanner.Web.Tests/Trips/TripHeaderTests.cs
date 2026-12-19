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

public sealed class TripHeaderTests : BunitContext
{
    public TripHeaderTests()
    {
        Services.AddSingleton<IFeedbackService, FeedbackService>();
        Services.AddSingleton<TripPlanner.Web.Features.Profile.IProfileApiClient>(new TripPlanner.Web.Tests.Profile.RecordingProfileApiClient(TripPlanner.Web.Tests.Profile.ProfileTestData.CompleteProfile()));
        Services.AddSingleton<TripPlanner.Web.Features.TripUpdates.ITripUpdatesApiClient>(new StubTripUpdatesApiClient());
        Services.AddSingleton<TripPlanner.Web.Features.Timezones.ITimezoneOptionsProvider>(new TripPlanner.Web.Features.Timezones.TimezoneOptionsProvider());
        Services.AddSingleton<TripPlanner.Web.Features.Maps.IMapPreferenceProvider>(new StubMapPreferenceProvider());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TripDetails> RenderTrip(TripAccessLevel access, string query = "?tab=overview")
    {
        var trip = TripFixtures.Representative() with { IsOwner = access == TripAccessLevel.Owner, AccessLevel = access };
        var api = new StubTripApiClient();
        api.Details[trip.TripId] = trip;
        Services.AddSingleton<ITripApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/trips/{trip.TripId:D}{query}");
        var cut = Render<TripDetails>(parameters => parameters.Add(component => component.TripId, trip.TripId));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-header-actions")));
        return cut;
    }

    [Fact]
    public void OwnersSeeLabeledEditAddAndMoreControls()
    {
        var cut = RenderTrip(TripAccessLevel.Owner);

        var controls = cut.FindAll(".trip-header-actions > .btn, .trip-header-actions > .dropdown > .btn");
        Assert.Equal(["Edit trip", "Add", "More"], controls.Select(control => control.TextContent.Trim()));
        Assert.All(controls, control => Assert.NotEqual(string.Empty, control.TextContent.Trim()));

        var add = cut.Find("[data-testid='trip-add-menu']");
        Assert.Equal(["Leg", "Item"], add.QuerySelectorAll(".dropdown-item").Select(item => item.TextContent.Trim()));
        Assert.Equal("leg:new", add.QuerySelectorAll(".dropdown-item")[0].GetAttribute("data-tp-edit"));
        Assert.Equal("item:new", add.QuerySelectorAll(".dropdown-item")[1].GetAttribute("data-tp-edit"));
        Assert.Contains("/legs/new", add.QuerySelectorAll(".dropdown-item")[0].GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("/items/new", add.QuerySelectorAll(".dropdown-item")[1].GetAttribute("href"), StringComparison.Ordinal);

        var more = cut.Find("[data-testid='trip-more-menu']");
        Assert.Equal(["Share trip", "Print trip", "Delete trip"], more.QuerySelectorAll(".dropdown-item").Select(item => item.TextContent.Trim()));
        Assert.NotNull(more.QuerySelector("hr.dropdown-divider"));
        Assert.All(controls.Where(control => control.HasAttribute("data-bs-toggle")), control =>
            Assert.Equal("false", control.GetAttribute("aria-expanded")));
    }

    [Fact]
    public void CollaboratorsCanEditAndAddButCannotShareOrDelete()
    {
        var cut = RenderTrip(TripAccessLevel.Collaborator);

        Assert.Equal(["Edit trip", "Add"], cut.FindAll(".trip-header-actions > .btn, .trip-header-actions > .dropdown > .btn").Select(control => control.TextContent.Trim()));
        Assert.Empty(cut.FindAll("[data-testid='trip-more-menu']"));
    }

    [Fact]
    public void ViewersGetNoHeaderActions()
    {
        var cut = RenderTrip(TripAccessLevel.Viewer);

        Assert.Empty(cut.FindAll(".trip-header-actions a, .trip-header-actions button"));
    }

    [Fact]
    public void DeleteInTheMoreMenuStillAsksForConfirmation()
    {
        var cut = RenderTrip(TripAccessLevel.Owner);

        cut.Find("[data-testid='trip-more-menu'] .dropdown-item.text-danger").Click();

        Assert.Contains("Delete trip", cut.Find(".modal-title").TextContent);
    }

    [Fact]
    public void TheHeaderWrapsAndKeepsLargeTouchTargetsOnPhones()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "TripPlanner.Web")))
        {
            root = root.Parent;
        }
        Assert.NotNull(root);
        var css = File.ReadAllText(Path.Combine(root.FullName, "src", "TripPlanner.Web", "Components", "Pages", "Trips", "TripDetails.razor.css"));

        Assert.Contains("flex-wrap: wrap", css, StringComparison.Ordinal);
        Assert.Contains("min-height: 2.75rem", css, StringComparison.Ordinal);
        Assert.Contains("@media (max-width: 575.98px)", css, StringComparison.Ordinal);
    }
}
