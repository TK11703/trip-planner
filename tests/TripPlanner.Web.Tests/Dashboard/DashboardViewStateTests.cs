using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Dashboard;
using TripPlanner.Web.Features.Authentication;
using TripPlanner.Web.Features.Dashboard;
using TripPlanner.Web.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.Web.Tests.Dashboard;

public sealed class DashboardViewStateTests : BunitContext
{
    private BunitJSModuleInterop _module = default!;

    private StubDashboardApiClient Arrange(StubDashboardApiClient? stub = null, bool wide = true)
    {
        stub ??= new StubDashboardApiClient();
        Services.AddSingleton<IDashboardApiClient>(stub);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _module = JSInterop.SetupModule("./js/dashboard.js");
        _module.Mode = JSRuntimeMode.Loose;
        _module.Setup<bool>("isWideViewport").SetResult(wide);
        return stub;
    }

    private IRenderedComponent<DashboardView> Show() => Render<DashboardView>();

    private IRenderedComponent<DashboardView> ShowLoaded(DashboardSummaryResponse response, bool wide = true)
    {
        Arrange(new StubDashboardApiClient(response), wide);
        var cut = Show();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid=dash-skeleton]")));
        return cut;
    }

    private sealed class FakeChallengeHandler(bool handles) : IApiChallengeHandler
    {
        public Exception? Received { get; private set; }

        public bool TryHandle(Exception exception)
        {
            Received = exception;
            return handles;
        }
    }

    // Loading and the one request.

    [Fact]
    public void WhileLoading_ShowsTheSkeleton_OnePoliteStatus_AndHiddenShapes()
    {
        var stub = Arrange();
        stub.ThenBlocks();

        var cut = Show();

        Assert.NotNull(cut.Find("[data-testid=dash-skeleton]"));
        var status = Assert.Single(cut.FindAll("[role=status]"));
        Assert.Equal("Loading your dashboard", status.TextContent);
        var shapes = cut.FindAll(".dash-skel");
        Assert.Equal(3, shapes.Count);
        Assert.All(shapes, shape => Assert.Equal("true", shape.GetAttribute("aria-hidden")));
        Assert.Empty(cut.FindAll("[role=alert]"));
    }

    [Fact]
    public void TheClientIsCalledExactlyOnce_WithNoLimit_AndNeverAgainOnARerender()
    {
        var stub = Arrange();

        var cut = Show();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid=dash-skeleton]")));
        cut.Render();
        cut.Render();

        Assert.Equal(1, stub.Calls);
        Assert.Equal(new int?[] { null }, stub.Limits);
        Assert.True(stub.Tokens[0].CanBeCanceled);
    }

    [Fact]
    public void TheRequestIsStartedAfterTheFirstRender_NotFromOnInitialized()
    {
        // The page prerenders, so OnInitializedAsync would run twice and send two requests (research D13).
        var source = File.ReadAllText(Path.Combine(Theme.WebAssets.WebRoot, "Components", "Dashboard", "DashboardView.razor"));

        Assert.Contains("OnAfterRenderAsync(bool firstRender)", source);
        Assert.DoesNotMatch(@"override\s+\S+\s+OnInitialized", source);
        Assert.DoesNotMatch(@"override\s+\S+\s+OnParametersSet", source);
    }

    // Failing politely.

    [Fact]
    public void AFailure_ShowsTheFixedMessage_NeverTheExceptionText_WithRetryEnabled()
    {
        Arrange(new StubDashboardApiClient().Throws(new HttpRequestException("Npgsql: relation \"trips\" does not exist at 10.0.0.4:5432")));

        var cut = Show();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-testid=dash-error]")));
        var alert = cut.Find("[role=alert]");
        Assert.Equal("We couldn't load your dashboard. Please try again.", alert.TextContent.Trim());
        Assert.DoesNotContain("Npgsql", cut.Markup);
        Assert.DoesNotContain("10.0.0.4", cut.Markup);
        Assert.DoesNotContain("relation", cut.Markup);
        Assert.Null(cut.Find("button.dash-retry").GetAttribute("disabled"));
        Assert.Empty(cut.FindAll("[role=status]"));
        Assert.Empty(cut.FindAll(".dash-now"));
    }

    [Fact]
    public void Retry_IsDisabledWhileInFlight_ShowsAStatus_AndSuccessReplacesTheMessageAndMovesFocus()
    {
        var stub = Arrange(new StubDashboardApiClient().ThenThrows(new HttpRequestException("down")));
        var gate = stub.ThenBlocks();
        stub.Returns(DashboardTestData.Summary(DashboardTestData.InProgress()));
        var cut = Show();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-testid=dash-error]")));

        cut.Find("button.dash-retry").Click();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("button.dash-retry").GetAttribute("disabled")));
        Assert.Equal("Loading your dashboard", Assert.Single(cut.FindAll("[role=status]")).TextContent);
        Assert.Equal(2, stub.Calls);

        gate.SetResult(DashboardTestData.Summary(DashboardTestData.InProgress()));

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("section.dash-now")));
        Assert.Empty(cut.FindAll("[role=alert]"));
        cut.WaitForAssertion(() => Assert.Contains(JSInterop.Invocations,
            i => i.Identifier == "tripFocus.focusById" && Equals(i.Arguments[0], "dash-now-heading")));
    }

    [Fact]
    public void ARetryThatFailsAgain_ShowsTheMessageAgain_WithRetryEnabled()
    {
        var stub = Arrange(new StubDashboardApiClient().ThenThrows(new HttpRequestException("down")).ThenThrows(new HttpRequestException("still down")));
        var cut = Show();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-testid=dash-error]")));

        cut.Find("button.dash-retry").Click();

        cut.WaitForAssertion(() => Assert.Equal(2, stub.Calls));
        cut.WaitForAssertion(() => Assert.Null(cut.Find("button.dash-retry").GetAttribute("disabled")));
        Assert.Contains("We couldn't load your dashboard", cut.Find("[role=alert]").TextContent);
        Assert.DoesNotContain("still down", cut.Markup);
    }

    [Fact]
    public void FirstLoadSuccess_DoesNotMoveFocus()
    {
        ShowLoaded(DashboardTestData.Summary(DashboardTestData.InProgress()));

        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier == "tripFocus.focusById");
    }

    [Fact]
    public void AChallenge_GoesToTheHandler_KeepsTheSkeleton_AndShowsNoError()
    {
        var challenge = new InvalidOperationException("IDW10502 interaction required");
        var handler = new FakeChallengeHandler(handles: true);
        Services.AddSingleton<IApiChallengeHandler>(handler);
        Arrange(new StubDashboardApiClient().Throws(challenge));

        var cut = Show();

        cut.WaitForAssertion(() => Assert.Same(challenge, handler.Received));
        Assert.NotNull(cut.Find("[data-testid=dash-skeleton]"));
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.DoesNotContain("IDW10502", cut.Markup);
    }

    [Fact]
    public void ACancellation_ShowsNoError_AndKeepsTheSkeleton()
    {
        var stub = Arrange(new StubDashboardApiClient().Throws(new OperationCanceledException()));

        var cut = Show();

        cut.WaitForAssertion(() => Assert.Equal(1, stub.Calls));
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.NotNull(cut.Find("[data-testid=dash-skeleton]"));
    }

    [Fact]
    public async Task Disposing_CancelsThePendingRequest()
    {
        var stub = Arrange();
        stub.ThenBlocks();
        var cut = Show();
        Assert.False(stub.Tokens[0].IsCancellationRequested);

        await DisposeComponentsAsync();

        Assert.True(stub.Tokens[0].IsCancellationRequested);
    }

    // Every loaded state.

    [Fact]
    public void NoTripsAtAll_ShowsTheFirstTripPrompt_AndNothingElse()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(total: 0));

        Assert.Equal("no-trips", cut.Find("section.dash-now-empty").GetAttribute("data-kind"));
        Assert.Empty(cut.FindAll("section.dash-attention"));
        Assert.Empty(cut.FindAll("section.dash-trips"));
    }

    [Fact]
    public void NoTripsAtAll_WithDrafts_StillShowsTheDraftRow()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(attention: DashboardTestData.Attention(drafts: 2), total: 0));

        Assert.Equal("no-trips", cut.Find("section.dash-now-empty").GetAttribute("data-kind"));
        Assert.Equal("2 drafts to review", cut.Find("a.dash-attention-row").TextContent.Trim());
    }

    [Fact]
    public void TripsButNoneComingUp_ShowsTheNoUpcomingPrompt_AllCaughtUp_AndTheMostRecentlyEndedTrips()
    {
        var ended = new[] { DashboardTestData.Trip("Ended A"), DashboardTestData.Trip("Ended B") };

        var cut = ShowLoaded(DashboardTestData.Summary(others: ended));

        Assert.Equal("no-upcoming", cut.Find("section.dash-now-empty").GetAttribute("data-kind"));
        Assert.Equal("All caught up", cut.Find("p.dash-caughtup").TextContent.Trim());
        Assert.Equal(2, cut.FindAll("li.dash-rail-item").Count);
    }

    [Fact]
    public void InProgress_RendersTheNowCardWithAProgressBar()
    {
        var running = ShowLoaded(DashboardTestData.Summary(DashboardTestData.InProgress()));

        Assert.Equal("in-progress", running.Find("section.dash-now").GetAttribute("data-phase"));
        Assert.NotNull(running.Find(".dash-progress"));
    }

    [Fact]
    public void Upcoming_HasNoProgressBar()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(DashboardTestData.Upcoming()));

        Assert.Equal("upcoming", cut.Find("section.dash-now").GetAttribute("data-phase"));
        Assert.Empty(cut.FindAll(".dash-progress"));
    }

    [Fact]
    public void ATripWithNoItems_ShowsNothingPlannedYet_WithTheAddLinkForAnOwner()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(DashboardTestData.InProgress(nextUp: [], planned: 0)));

        Assert.Equal("Nothing planned yet", cut.Find(".dash-empty").TextContent);
        Assert.Equal("Add the first item", cut.Find("a.dash-add").TextContent);
    }

    [Fact]
    public void AllItemsFinished_ShowsNothingElsePlanned()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(DashboardTestData.InProgress(nextUp: [], planned: 4)));

        Assert.Equal("Nothing else planned", cut.Find(".dash-empty").TextContent);
        Assert.Equal("Add an item", cut.Find("a.dash-add").TextContent);
    }

    [Fact]
    public void AViewer_SeesNoAddLink()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(
            DashboardTestData.InProgress(nextUp: [], planned: 0, canAdd: false, access: TripAccessLevel.Viewer)));

        Assert.Empty(cut.FindAll("a.dash-add"));
        Assert.Single(cut.FindAll("a.dash-open"));
    }

    [Theory]
    [InlineData(TripAccessLevel.Owner)]
    [InlineData(TripAccessLevel.Collaborator)]
    public void OwnersAndCollaborators_SeeTheAddLink(TripAccessLevel access)
    {
        var cut = ShowLoaded(DashboardTestData.Summary(
            DashboardTestData.InProgress(nextUp: [], planned: 0, canAdd: true, access: access)));

        Assert.Single(cut.FindAll("a.dash-add"));
    }

    // The strip.

    [Fact]
    public void ZeroRows_ShowAllCaughtUp_WhenThereIsATrip()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(DashboardTestData.InProgress()));

        Assert.Equal("All caught up", cut.Find("p.dash-caughtup").TextContent.Trim());
    }

    [Fact]
    public void OneRow_HasNoToggle()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(DashboardTestData.InProgress(), DashboardTestData.Attention(drafts: 2)));

        Assert.Empty(cut.FindAll("button.dash-attention-toggle"));
        Assert.Single(cut.FindAll("a.dash-attention-row"));
    }

    [Theory]
    [InlineData(false, "false")]
    [InlineData(true, "true")]
    public void TwoRows_StartCollapsedOrExpanded_FromTheWidthProbe(bool wide, string expanded)
    {
        var cut = ShowLoaded(
            DashboardTestData.Summary(DashboardTestData.InProgress(), DashboardTestData.Attention(drafts: 2, items: 3, trips: 1)),
            wide);

        Assert.Equal(expanded, cut.Find("button.dash-attention-toggle").GetAttribute("aria-expanded"));
        Assert.Equal(wide, cut.Find("ul#dash-attention-rows").GetAttribute("hidden") is null);
        Assert.Contains(_module.Invocations, i => i.Identifier == "isWideViewport");
    }

    [Fact]
    public void TheToggle_FlipsAriaExpanded_AndStaysFlipped()
    {
        var cut = ShowLoaded(
            DashboardTestData.Summary(DashboardTestData.InProgress(), DashboardTestData.Attention(drafts: 2, items: 3, trips: 1)),
            wide: false);

        cut.Find("button.dash-attention-toggle").Click();

        Assert.Equal("true", cut.Find("button.dash-attention-toggle").GetAttribute("aria-expanded"));
        cut.Render();
        Assert.Equal("true", cut.Find("button.dash-attention-toggle").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void OneHundredOrMoreUnassignedItems_Show99Plus()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(
            DashboardTestData.InProgress(), DashboardTestData.Attention(items: 150, trips: 120)));

        Assert.Equal("99+ items need a leg in 99+ trips", cut.Find("a.dash-attention-row").TextContent.Trim());
    }

    [Fact]
    public void AMissingProbe_StartsTheStripExpanded_WithoutAnError()
    {
        Services.AddSingleton<IDashboardApiClient>(new StubDashboardApiClient(
            DashboardTestData.Summary(DashboardTestData.InProgress(), DashboardTestData.Attention(drafts: 2, items: 3, trips: 1))));
        JSInterop.Mode = JSRuntimeMode.Strict;

        var cut = Show();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid=dash-skeleton]")));
        Assert.Equal("true", cut.Find("button.dash-attention-toggle").GetAttribute("aria-expanded"));
        Assert.Empty(cut.FindAll("[role=alert]"));
    }

    // The trips area.

    [Fact]
    public void OtherTrips_ShowTheRailWithAllTrips()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(DashboardTestData.InProgress(), others: [DashboardTestData.Trip("Lisbon")]));

        Assert.Single(cut.FindAll("section.dash-trips"));
        Assert.Equal("/trips", cut.Find("a.dash-all-trips").GetAttribute("href"));
        Assert.Null(cut.Find("a.dash-all-trips").Closest(".dash-rail"));
    }

    [Fact]
    public void WhenTheOnlyTripIsTheNowCard_NoRailAndNoAllTripsLinkRender()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(DashboardTestData.InProgress(), total: 1));

        Assert.Empty(cut.FindAll("section.dash-trips"));
        Assert.Empty(cut.FindAll("a.dash-all-trips"));
    }

    // Structure.

    [Fact]
    public void Structure_OrdersTheAreas_UsesOneHeadingSetAndLiveRegionsOnlyForLoadingAndError()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(
            DashboardTestData.InProgress(),
            DashboardTestData.Attention(drafts: 1, items: 1, trips: 1),
            [DashboardTestData.Trip("Lisbon")]));

        var sections = cut.FindAll("section").Select(s => s.ClassList.First(c => c.StartsWith("dash-", StringComparison.Ordinal))).ToArray();
        Assert.Equal(new[] { "dash-now", "dash-attention", "dash-trips" }, sections);
        Assert.Equal(new[] { "dash-now-heading", "dash-attention-heading", "dash-trips-heading" },
            cut.FindAll("h2").Select(h => h.Id).ToArray());
        Assert.All(cut.FindAll("section"), s => Assert.NotNull(s.GetAttribute("aria-labelledby")));
        Assert.Empty(cut.FindAll("h1"));
        Assert.Empty(cut.FindAll("[aria-live]"));
        Assert.Empty(cut.FindAll("[role=status]"));
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.Single(cut.FindAll("ol.dash-nextup"));
    }

    [Fact]
    public void EveryLink_NameContainsItsVisibleLabel()
    {
        var cut = ShowLoaded(DashboardTestData.Summary(
            DashboardTestData.InProgress(),
            DashboardTestData.Attention(drafts: 1, items: 1, trips: 1),
            [DashboardTestData.Trip("Lisbon")]));

        foreach (var link in cut.FindAll("a"))
        {
            Assert.Null(link.GetAttribute("aria-label"));
            Assert.False(string.IsNullOrWhiteSpace(link.TextContent) && link.GetAttribute("aria-labelledby") is null,
                $"Link {link.GetAttribute("href")} has no name.");
        }
    }
}
