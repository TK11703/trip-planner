using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Web.Features.Profile;
using TripPlanner.Web.Features.Timezones;
using TripPlanner.Web.Tests.Auth;
using ProfilePage = TripPlanner.Web.Components.Pages.Profile;

namespace TripPlanner.Web.Tests.Profile;

public class ProfilePageSeedTests : BunitContext
{
    [Fact]
    public void SignedInUser_DisplaysAzureSeededProfileValues()
    {
        Services.AddSingleton<IProfileApiClient>(new RecordingProfileApiClient(ProfileTestData.CompleteProfile()));
        Services.AddSingleton<ITimezoneOptionsProvider, TimezoneOptionsProvider>();
        Services.AddSingleton<TripPlanner.Web.Features.Maps.IMapPreferenceProvider, TripPlanner.Web.Features.Maps.MapPreferenceProvider>();
        Services.AddSingleton<AuthenticationStateProvider>(new TestAuthenticationStateProvider(isAuthenticated: true));

        var cut = Render<ProfilePage>();

        cut.WaitForAssertion(() => Assert.Contains("Avery Traveler", cut.Markup));
        Assert.Equal(["Home", "Profile Settings"], cut.FindAll(".breadcrumb-item").Select(item => item.TextContent.Trim()));
        Assert.Equal("/", cut.Find(".entry-breadcrumb a").GetAttribute("href"));
        Assert.Equal("Profile Settings", cut.Find(".entry-breadcrumb [aria-current='page']").TextContent);
        Assert.Equal("User Data", cut.Find(".profile-page form h2").TextContent);
        Assert.NotNull(cut.Find("section.profile-page > header.entry-page-heading:first-child > nav.entry-breadcrumb"));
        Assert.Equal("Avery", cut.Find("#firstName").GetAttribute("value"));
        Assert.Equal("Traveler", cut.Find("#lastName").GetAttribute("value"));
        Assert.Equal("avery@example.test", cut.Find("#email").GetAttribute("value"));
        Assert.Equal("Coordinated Universal Time (UTC)", cut.Find("#timeZoneId").GetAttribute("value"));
    }
}
