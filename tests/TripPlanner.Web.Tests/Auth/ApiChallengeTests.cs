using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;
using TripPlanner.Web.Components.Dashboard;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Features.Authentication;
using TripPlanner.Web.Features.Dashboard;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.Web.Tests.Auth;

/// <summary>
/// The token cache is per-process while the auth cookie outlives the process, so a deployment or a
/// scale-to-zero leaves a signed-in user with no access token. Entra answers that with a challenge,
/// which is a redirect instruction rather than a failure worth showing anyone.
/// </summary>
public class ApiChallengeTests : BunitContext
{
    public ApiChallengeTests()
    {
        Services.AddSingleton<TripPlanner.Web.Features.Feedback.IFeedbackService, TripPlanner.Web.Features.Feedback.FeedbackService>();
        Services.AddSingleton<TripPlanner.Web.Features.Profile.IProfileApiClient>(new TripPlanner.Web.Tests.Profile.RecordingProfileApiClient(TripPlanner.Web.Tests.Profile.ProfileTestData.CompleteProfile()));
    }

    [Fact]
    public void ChallengeIsHandedToTheChallengeHandlerRatherThanRendered()
    {
        var challenge = NewChallenge();
        var handler = new FakeChallengeHandler(handles: true);
        Arrange(challenge, handler);

        var cut = Render<DashboardView>();

        cut.WaitForAssertion(() => Assert.Same(challenge, handler.Received));
        Assert.DoesNotContain("IDW10502", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("couldn't load your dashboard", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("[role=alert]"));
    }

    [Fact]
    public void GenuineFailureIsStillRendered_AsTheFixedMessage_NotTheExceptionText()
    {
        // Tightened in 048 (FR-030, SC-012, research D13): the failure is still shown, but as fixed text.
        // The exception message is no longer rendered.
        var handler = new FakeChallengeHandler(handles: false);
        Arrange(new HttpRequestException("The trip service is unavailable."), handler);

        var cut = Render<DashboardView>();

        cut.WaitForAssertion(() => Assert.Contains(FixedFailureMessage, cut.Markup, StringComparison.Ordinal));
        Assert.DoesNotContain("The trip service is unavailable.", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void FailureIsRenderedWhenNoChallengeHandlerIsRegistered()
    {
        // The handler is resolved optionally, so a missing registration must degrade to showing the
        // failure rather than swallowing the error and rendering an empty panel. Tightened in 048: the
        // text shown is the fixed message, never the exception message (FR-030, SC-012, research D13).
        Arrange(new HttpRequestException("The trip service is unavailable."), handler: null);

        var cut = Render<DashboardView>();

        cut.WaitForAssertion(() => Assert.Contains(FixedFailureMessage, cut.Markup, StringComparison.Ordinal));
        Assert.DoesNotContain("The trip service is unavailable.", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void CancellationIsNotRenderedAsAnError()
    {
        Arrange(new OperationCanceledException(), new FakeChallengeHandler(handles: false));

        var cut = Render<DashboardView>();

        cut.WaitForAssertion(() => Assert.DoesNotContain("couldn't load your dashboard", cut.Markup, StringComparison.Ordinal));
        Assert.Empty(cut.FindAll("[role=alert]"));
    }

    [Fact]
    public void TripDetailsChallengeStaysLoadingInsteadOfClaimingTheTripIsMissing()
    {
        // Returning to a tab whose circuit was resumed on a process that lost its token cache must
        // hand off to sign-in, not tell the traveler their trip does not exist.
        var challenge = NewChallenge();
        var handler = new FakeChallengeHandler(handles: true);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient { DetailFailure = challenge });
        Services.AddSingleton<IApiChallengeHandler>(handler);

        var cut = Render<TripDetails>(p => p.Add(x => x.TripId, Guid.NewGuid()));

        cut.WaitForAssertion(() => Assert.Same(challenge, handler.Received));
        Assert.DoesNotContain("isn't available", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Loading trip", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void TripDetailsGenuineFailureStillShowsNotAvailable()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient { DetailFailure = new HttpRequestException("down") });
        Services.AddSingleton<IApiChallengeHandler>(new FakeChallengeHandler(handles: false));

        var cut = Render<TripDetails>(p => p.Add(x => x.TripId, Guid.NewGuid()));

        cut.WaitForAssertion(() => Assert.Contains("isn't available", cut.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public void TripPrintChallengeIsHandledRatherThanThrown()
    {
        var challenge = NewChallenge();
        var handler = new FakeChallengeHandler(handles: true);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient { DetailFailure = challenge });
        Services.AddSingleton<IApiChallengeHandler>(handler);

        var cut = Render<TripPrint>(p => p.Add(x => x.TripId, Guid.NewGuid()));

        cut.WaitForAssertion(() => Assert.Same(challenge, handler.Received));
        Assert.DoesNotContain("isn't available", cut.Markup, StringComparison.Ordinal);
    }

    private const string FixedFailureMessage = "We couldn't load your dashboard. Please try again.";

    private void Arrange(Exception failure, FakeChallengeHandler? handler)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IDashboardApiClient>(new StubDashboardApiClient().Throws(failure));
        Services.AddSingleton<AuthenticationStateProvider>(new TestAuthenticationStateProvider(isAuthenticated: true));

        if (handler is not null)
        {
            Services.AddSingleton<IApiChallengeHandler>(handler);
        }
    }

    private static MicrosoftIdentityWebChallengeUserException NewChallenge() =>
        new(new MsalUiRequiredException("invalid_grant", "AADSTS50079: interaction required."), ["api://trip-planner/access_as_user"]);

    private sealed class FakeChallengeHandler : IApiChallengeHandler
    {
        private readonly bool _handles;

        public FakeChallengeHandler(bool handles) => _handles = handles;

        public Exception? Received { get; private set; }

        public bool TryHandle(Exception exception)
        {
            Received = exception;
            return _handles;
        }
    }
}
