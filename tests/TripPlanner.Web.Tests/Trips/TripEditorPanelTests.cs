using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Components.Shared;
using TripPlanner.Web.Features.FavoriteDestinations;
using TripPlanner.Web.Features.Feedback;
using TripPlanner.Web.Features.Timezones;
using TripPlanner.Web.Tests.FavoriteDestinations;
using TripPlanner.Web.Tests.Infrastructure;
using TripPlanner.Web.Tests.Profile;
using TripPlanner.Web.Tests.TripItems;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

public class TripEditorPanelTests : BunitContext
{
    private readonly StubTripApiClient _api = new();
    private readonly TripDetail _trip;
    private readonly Guid _legId;
    private readonly Guid _itemId;

    public TripEditorPanelTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.Setup<bool>("tripPlannerEditor.isWide").SetResult(true);
        var start = new DateTime(2026, 7, 14, 9, 0, 0);
        var tripId = Guid.NewGuid();
        var leg = TrackedItemFormTestData.Leg(start, start.AddDays(6), legKind: "stay", title: "Berlin stay") with { TripId = tripId };
        var item = TrackedItemFormTestData.Item(leg.TripLegId, start.AddHours(2), start.AddHours(3)) with { TripId = tripId };
        _legId = leg.TripLegId;
        _itemId = item.TrackedItemId;
        _trip = new TripDetail(tripId, "Summer trip", null, new DateOnly(2026, 7, 14), new DateOnly(2026, 7, 20),
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, [leg], [item]);
        _api.Details[tripId] = _trip;

        Services.AddSingleton<IFeedbackService, FeedbackService>();
        Services.AddSingleton<TripPlanner.Web.Features.Trips.ITripApiClient>(_api);
        Services.AddSingleton<TripPlanner.Web.Features.Profile.IProfileApiClient>(new RecordingProfileApiClient(ProfileTestData.CompleteProfile()));
        Services.AddSingleton<TripPlanner.Web.Features.TripUpdates.ITripUpdatesApiClient>(new StubTripUpdatesApiClient());
        Services.AddSingleton<ITimezoneOptionsProvider>(new TimezoneOptionsProvider());
        Services.AddSingleton<TripPlanner.Web.Features.Maps.IMapPreferenceProvider>(new StubMapPreferenceProvider());
        Services.AddSingleton<IFavoriteDestinationApiClient>(new RecordingFavoriteDestinationApiClient());
    }

    private NavigationManager Nav => Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<TripDetails> RenderDetails(string? edit = null, string extraQuery = "")
    {
        var query = "?view=table&tab=details" + extraQuery + (edit is null ? string.Empty : $"&edit={edit}");
        Nav.NavigateTo($"/trips/{_trip.TripId:D}{query}");
        return Render<TripDetails>(parameters => parameters.Add(page => page.TripId, _trip.TripId));
    }

    private static void AssertPanelClosed(IRenderedComponent<TripDetails> cut) =>
        Assert.Empty(cut.FindAll("dialog[data-testid='trip-editor-panel']"));

    [Fact]
    public void EditItemUrl_OpensThePanelWithTheItemForm_AndTheItineraryStaysOnThePage()
    {
        var cut = RenderDetails($"item:{_itemId:D}");

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("dialog[data-testid='trip-editor-panel']")));
        var panel = cut.Find("dialog[data-testid='trip-editor-panel']");
        Assert.Contains("tp-dialog-panel", panel.ClassList);
        var heading = panel.QuerySelector(".tp-editor-header h2")!;
        Assert.Equal("Edit item", heading.TextContent);
        Assert.Equal(heading.Id, panel.GetAttribute("aria-labelledby"));
        Assert.True(heading.HasAttribute("autofocus"));
        Assert.Equal("Existing item", panel.QuerySelector("#item-name")!.GetAttribute("value"));
        Assert.NotNull(cut.Find(".tp-itinerary-table-region"));
        Assert.Equal("Close", panel.QuerySelector(".tp-editor-header .btn-close")!.GetAttribute("aria-label"));
    }

    [Fact]
    public void NewLegUrl_OpensTheLegFormInThePanel()
    {
        var cut = RenderDetails("leg:new");

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("dialog[data-testid='trip-editor-panel'] #leg-title")));
        Assert.Equal("New leg", cut.Find(".tp-editor-header h2").TextContent);
        Assert.Equal(string.Empty, cut.Find("#leg-title").GetAttribute("value") ?? string.Empty);
    }

    [Fact]
    public void EditLegUrl_OpensTheLegFormWithItsValues_AndNamesTheItemCountForDeletion()
    {
        var cut = RenderDetails($"leg:{_legId:D}");

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#leg-title")));
        Assert.Equal("Edit leg", cut.Find(".tp-editor-header h2").TextContent);
        Assert.Equal("Berlin stay", cut.Find("#leg-title").GetAttribute("value"));

        cut.Find("#leg-delete").Click();

        Assert.Contains("1 item", cut.Find("dialog[data-testid='leg-delete-confirm']").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void NewItemUrl_PrefillsTheLegAndStartTime()
    {
        var start = new DateTime(2026, 7, 16, 10, 30, 0);
        var cut = RenderDetails("item:new", $"&legId={_legId:D}&startLocal={start:yyyy-MM-dd'T'HH:mm:ss}");

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#item-name")));
        Assert.Equal("New item", cut.Find(".tp-editor-header h2").TextContent);
        Assert.Equal(_legId.ToString(), cut.Find("#item-leg").GetAttribute("value"));
        Assert.StartsWith("2026-07-16T10:30", cut.Find("#item-start").GetAttribute("value"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("item:30000000-0000-0000-0000-0000000000ff")]
    [InlineData("leg:30000000-0000-0000-0000-0000000000ff")]
    [InlineData("item:not-a-guid")]
    [InlineData("widget:new")]
    public void UnknownOrMalformedEditValues_LeaveThePageAlone(string edit)
    {
        var cut = RenderDetails(edit);

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find(".tp-itinerary-table-region")));
        AssertPanelClosed(cut);
    }

    [Fact]
    public void AViewer_NeverGetsThePanel_EvenFromAUrl()
    {
        var viewerTrip = _trip with { IsOwner = false, AccessLevel = TripAccessLevel.Viewer };
        _api.Details[_trip.TripId] = viewerTrip;

        var cut = RenderDetails($"item:{_itemId:D}");

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find(".tp-itinerary-table-region")));
        AssertPanelClosed(cut);
        Assert.Empty(cut.FindAll("[data-tp-edit]"));
    }

    [Fact]
    public void AnInvalidLegForANewItem_IsDroppedRatherThanBlockingTheForm()
    {
        var cut = RenderDetails("item:new", $"&legId={Guid.NewGuid():D}");

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#item-name")));
        Assert.Empty(cut.FindAll("dialog[data-testid='trip-editor-panel'] [role='alert']"));
    }

    [Fact]
    public void ASharedPanelLinkOnANarrowScreen_GoesToTheFullPageForm()
    {
        JSInterop.Setup<bool>("tripPlannerEditor.isWide").SetResult(false);

        var cut = RenderDetails($"item:{_itemId:D}", "&date=2026-07-16");

        cut.WaitForAssertion(() => Assert.Contains($"/items/{_itemId:D}/edit?returnUrl=", Nav.Uri, StringComparison.Ordinal));
        Assert.Contains("view%3Dtable", Nav.Uri, StringComparison.Ordinal);
        Assert.DoesNotContain("edit%3Ditem", Nav.Uri, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("leg:new", "/legs/new?returnUrl=")]
    [InlineData("item:new", "/items/new?returnUrl=")]
    public async Task ResizingBelowTheBreakpoint_SendsTheOpenPanelToTheMatchingFullPage(string edit, string expected)
    {
        var cut = RenderDetails(edit);
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("dialog[data-testid='trip-editor-panel']")));

        await cut.InvokeAsync(() => cut.Instance.ViewportNarrowed());

        Assert.Contains(expected, Nav.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenEditor_FromThePageScript_PushesThePanelUrlWithTheCurrentView()
    {
        var cut = RenderDetails(extraQuery: "&date=2026-07-16");
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find(".tp-itinerary-table-region")));

        await cut.InvokeAsync(() => cut.Instance.OpenEditor($"item:{_itemId:D}", null, null));

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("dialog[data-testid='trip-editor-panel']")));
        Assert.Contains($"edit=item:{_itemId:D}", Nav.Uri, StringComparison.Ordinal);
        Assert.Contains("date=2026-07-16", Nav.Uri, StringComparison.Ordinal);

        cut.Find(".tp-editor .entry-form-actions .btn-outline-secondary").Click();

        // Opening pushed an entry, so closing steps back instead of adding another.
        cut.WaitForAssertion(() => Assert.Contains(JSInterop.Invocations, invocation => invocation.Identifier == "history.back"));
    }

    [Theory]
    [InlineData("widget:new", null, null)]
    [InlineData("item:new", "not-a-guid", null)]
    public async Task OpenEditor_IgnoresMalformedRequests(string target, string? legId, string? start)
    {
        var cut = RenderDetails();
        var before = Nav.Uri;

        await cut.InvokeAsync(() => cut.Instance.OpenEditor(target, legId, start));

        Assert.Equal(before, Nav.Uri);
    }

    [Fact]
    public void NarrowEventWithNoPanelOpen_DoesNothing()
    {
        var cut = RenderDetails();
        var before = Nav.Uri;

        cut.InvokeAsync(() => cut.Instance.ViewportNarrowed());

        Assert.Equal(before, Nav.Uri);
    }

    [Fact]
    public void Cancel_ClosesThePanelAndKeepsTabViewAndDate()
    {
        var cut = RenderDetails($"item:{_itemId:D}", "&date=2026-07-16");
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("dialog[data-testid='trip-editor-panel']")));

        cut.Find(".tp-editor .entry-form-actions .btn-outline-secondary").Click();

        cut.WaitForAssertion(() => AssertPanelClosed(cut));
        Assert.DoesNotContain("edit=", Nav.Uri, StringComparison.Ordinal);
        Assert.Contains("tab=details", Nav.Uri, StringComparison.Ordinal);
        Assert.Contains("view=table", Nav.Uri, StringComparison.Ordinal);
        Assert.Contains("date=2026-07-16", Nav.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClosingADirtyPanel_AsksFirst_AndKeepEditingLeavesItOpen()
    {
        var cut = RenderDetails($"item:{_itemId:D}");
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#item-name")));
        cut.Find("#item-name").Change("Changed title");
        await cut.InvokeAsync(cut.FindComponent<EntryNavigationGuard>().Instance.MarkDirtyAsync);

        cut.Find(".tp-editor-header .btn-close").Click();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("dialog[data-testid='unsaved-changes-confirm']")));
        cut.Find("#unsaved-changes-keep").Click();
        Assert.NotNull(cut.Find("dialog[data-testid='trip-editor-panel']"));
        Assert.Contains("edit=", Nav.Uri, StringComparison.Ordinal);
        Assert.Equal("Changed title", cut.Find("#item-name").GetAttribute("value"));
    }

    [Fact]
    public async Task ClosingADirtyPanel_Discard_ClosesIt()
    {
        var cut = RenderDetails($"item:{_itemId:D}");
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#item-name")));
        cut.Find("#item-name").Change("Changed title");
        await cut.InvokeAsync(cut.FindComponent<EntryNavigationGuard>().Instance.MarkDirtyAsync);

        cut.Find(".tp-editor-header .btn-close").Click();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#unsaved-changes-discard")));
        cut.Find("#unsaved-changes-discard").Click();

        cut.WaitForAssertion(() => AssertPanelClosed(cut));
        Assert.DoesNotContain("edit=", Nav.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void Save_ClosesThePanelWithoutAskingAndRaisesTheItemNotice()
    {
        var saved = 0;
        _api.ItemMutation = () => { saved++; return Task.CompletedTask; };
        var cut = RenderDetails($"item:{_itemId:D}");
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#item-name")));
        cut.Find("#item-name").Change("Changed title");

        cut.Find("#item-name").Closest("form")!.Submit();

        cut.WaitForAssertion(() => AssertPanelClosed(cut));
        Assert.Equal(1, saved);
        Assert.Empty(cut.FindAll("dialog[data-testid='unsaved-changes-confirm']"));
        Assert.DoesNotContain("edit=", Nav.Uri, StringComparison.Ordinal);
        Assert.Equal("Item saved", Assert.Single(Services.GetRequiredService<IFeedbackService>().Notices).Message);
    }

    [Fact]
    public void Delete_UsesTheDangerDialog_ThenClosesThePanel()
    {
        _api.ItemMutation = () => Task.CompletedTask;
        var cut = RenderDetails($"item:{_itemId:D}");
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#item-delete")));

        cut.Find("#item-delete").Click();
        Assert.Equal("alertdialog", cut.Find("dialog[data-testid='item-delete-confirm']").GetAttribute("role"));
        cut.Find("#item-delete-confirm").Click();

        cut.WaitForAssertion(() => AssertPanelClosed(cut));
        Assert.Equal("Item deleted", Services.GetRequiredService<IFeedbackService>().Notices.Last().Message);
    }

    [Fact]
    public void LoadsPersonalizationOnce_ForRepeatedOpens()
    {
        var profile = new RecordingProfileApiClient(ProfileTestData.CompleteProfile());
        Services.AddSingleton<TripPlanner.Web.Features.Profile.IProfileApiClient>(profile);
        var cut = RenderDetails($"item:{_itemId:D}");
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#item-name")));
        var loads = profile.GetCallCount;

        Nav.NavigateTo($"/trips/{_trip.TripId:D}?view=table&tab=details");
        cut.WaitForAssertion(() => AssertPanelClosed(cut));
        Nav.NavigateTo($"/trips/{_trip.TripId:D}?view=table&tab=details&edit=item:{_itemId:D}");
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#item-name")));

        Assert.Equal(1, loads);
        Assert.Equal(loads, profile.GetCallCount);
    }
}
