using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Contracts.Profile;
using TripPlanner.Web.Features.Profile;
using TripPlanner.Web.Features.Timezones;
using TripPlanner.Web.Tests.Auth;
using TripPlanner.Web.Tests.Navigation;
using ProfilePage = TripPlanner.Web.Components.Pages.Profile;

namespace TripPlanner.Web.Tests.Profile;

public class ProfileNotificationPreferenceTests : BunitContext
{
    public ProfileNotificationPreferenceTests()
    {
        this.AddThemeServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void ProfilePage_RendersSavedNotificationPreferences()
    {
        var preferences = new NotificationPreferences(new[]
        {
            new NotificationCategoryPreference(NotificationCategories.ItineraryChanges, "Itinerary changes", true, false, NotificationPreferenceSource.Saved),
            new NotificationCategoryPreference(NotificationCategories.TripSharing, "Trip sharing", false, true, NotificationPreferenceSource.Saved),
            new NotificationCategoryPreference(NotificationCategories.ParsedEmail, "Emailed trip items", true, false, NotificationPreferenceSource.Saved)
        });
        var profile = ProfileTestData.CompleteProfile(preferences);
        Services.AddSingleton<IProfileApiClient>(new RecordingProfileApiClient(profile));
        Services.AddSingleton<ITimezoneOptionsProvider, TimezoneOptionsProvider>();
        Services.AddSingleton<TripPlanner.Web.Features.Maps.IMapPreferenceProvider, TripPlanner.Web.Features.Maps.MapPreferenceProvider>();
        Services.AddSingleton<AuthenticationStateProvider>(new TestAuthenticationStateProvider(isAuthenticated: true));

        var cut = Render<ProfilePage>();

        cut.WaitForAssertion(() => Assert.True(cut.Find("#notif-ItineraryChanges-inapp").HasAttribute("checked")));
        Assert.False(cut.Find("#notif-ItineraryChanges-email").HasAttribute("checked"));
        Assert.False(cut.Find("#notif-TripSharing-inapp").HasAttribute("checked"));
        Assert.True(cut.Find("#notif-TripSharing-email").HasAttribute("checked"));
        Assert.True(cut.Find("#notif-ParsedEmail-inapp").HasAttribute("checked"));
        Assert.False(cut.Find("#notif-ParsedEmail-email").HasAttribute("checked"));
        var categories = cut.FindAll("fieldset.notification-category");
        Assert.Equal(3, categories.Count);
        var row = categories[0].ParentElement!.ParentElement;
        Assert.NotNull(row);
        Assert.Contains("row", row.ClassList);
        Assert.All(categories, category =>
        {
            var column = category.ParentElement!;
            Assert.Contains("col-12", column.ClassList);
            Assert.Contains("col-md-4", column.ClassList);
            Assert.Same(row, column.ParentElement);
        });
    }

    [Fact]
    public void ProfilePage_RendersSaveValidationErrors()
    {
        Services.AddSingleton<IProfileApiClient>(new ThrowingProfileApiClient(ProfileTestData.CompleteProfile()));
        Services.AddSingleton<ITimezoneOptionsProvider, TimezoneOptionsProvider>();
        Services.AddSingleton<TripPlanner.Web.Features.Maps.IMapPreferenceProvider, TripPlanner.Web.Features.Maps.MapPreferenceProvider>();
        Services.AddSingleton<AuthenticationStateProvider>(new TestAuthenticationStateProvider(isAuthenticated: true));
        var cut = Render<ProfilePage>();

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Contains("Enter a valid email address.", cut.Markup));
    }
}
