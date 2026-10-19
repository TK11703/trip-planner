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
        Assert.Equal(["Home", "Profile"], cut.FindAll(".breadcrumb-item").Select(item => item.TextContent.Trim()));
        Assert.Equal("/", cut.Find(".entry-breadcrumb a").GetAttribute("href"));
        Assert.Equal("Profile", cut.Find(".entry-breadcrumb [aria-current='page']").TextContent);
        Assert.Null(cut.Find(".entry-breadcrumb").PreviousElementSibling);
        Assert.NotNull(cut.Find("nav.entry-breadcrumb + section.profile-page"));
        Assert.Equal("Avery", cut.Find("#firstName").GetAttribute("value"));
        Assert.Equal("Traveler", cut.Find("#lastName").GetAttribute("value"));
        Assert.Equal("avery@example.test", cut.Find("#email").GetAttribute("value"));
        Assert.Equal("Coordinated Universal Time (UTC)", cut.Find("#timeZoneId").GetAttribute("value"));
    }
}
