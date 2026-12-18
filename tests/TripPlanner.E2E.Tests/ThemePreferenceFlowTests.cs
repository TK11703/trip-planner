using Xunit;

namespace TripPlanner.E2E.Tests;

public class ThemePreferenceFlowTests
{
    // Account-level persistence needs authenticated test accounts; the device-level flow is
    // covered by ThemeSystemModeFlowTests and the account precedence by AccountThemeInitializerTests.
    [Fact(Skip = "Playwright flow requires running Aspire AppHost and authenticated test accounts.")]
    public void SignedInThemePreference_PersistsAcrossClients_AndFallsBackToBrowserDefault() { }

    [Fact(Skip = "Playwright flow requires running Aspire AppHost and authenticated test accounts.")]
    public void SignedInTraveler_ChoosingSystem_IsSavedAndFollowsTheDeviceOnASecondClient() { }
}
