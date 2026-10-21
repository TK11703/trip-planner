using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Web.Components.Trips;
using TripPlanner.Web.Features.TripUpdates;
using TripPlanner.Web.Tests.Infrastructure;

namespace TripPlanner.Web.Tests.TripUpdates;

public sealed class TripUpdatesCardTests : BunitContext
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HeaderButtonsAreIconOnlyAndCollapsePreservesContentAndDraft(bool canEdit)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var api = new StubTripUpdatesApiClient();
        Services.AddSingleton<ITripUpdatesApiClient>(api);
        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, Guid.NewGuid())
            .Add(component => component.CanEdit, canEdit));
        cut.WaitForAssertion(() => Assert.Contains("No updates yet!", cut.Markup));
        var refresh = cut.Find("button[aria-label='Refresh trip updates']");
        Assert.Equal("Refresh trip updates", refresh.GetAttribute("title"));
        Assert.Equal(string.Empty, refresh.TextContent.Trim());
        Assert.NotNull(refresh.QuerySelector("svg[aria-hidden='true'] path"));
        var toggle = cut.Find("button[aria-label='Collapse trip updates']");
        Assert.Equal("true", toggle.GetAttribute("aria-expanded"));
        Assert.Equal("Collapse trip updates", toggle.GetAttribute("title"));
        Assert.Equal(string.Empty, toggle.TextContent.Trim());
        Assert.Equal("Collapse trip updates",
            cut.FindAll(".trip-updates-card-header button")[^1].GetAttribute("aria-label"));
        var body = cut.Find(".trip-updates-body");
        Assert.Equal(body.Id, toggle.GetAttribute("aria-controls"));
        Assert.False(body.HasAttribute("hidden"));
        TripNoteComposer? composer = null;
        if (canEdit)
        {
            composer = cut.FindComponent<TripNoteComposer>().Instance;
            cut.Find("textarea").Input("Keep my unsaved trip note.");
        }

        toggle.Click();

        Assert.True(cut.Find(".trip-updates-body").HasAttribute("hidden"));
        Assert.Contains("trip-updates-collapsed", cut.Find("section").ClassList);
        var footer = cut.Find("section.trip-updates-card > footer.card-footer.trip-updates-footer");
        Assert.Null(footer.Closest(".trip-updates-body"));
        Assert.False(footer.HasAttribute("hidden"));
        if (canEdit)
        {
            Assert.NotNull(footer.QuerySelector("textarea"));
            Assert.Same(composer, cut.FindComponent<TripNoteComposer>().Instance);
            Assert.Equal("Keep my unsaved trip note.", cut.Find("textarea").GetAttribute("value"));
        }
        else
        {
            Assert.Contains("only the owner and collaborators", footer.TextContent);
        }
        toggle = cut.Find("button[aria-label='Expand trip updates']");
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
        Assert.Equal("Expand trip updates", toggle.GetAttribute("title"));
        Assert.NotNull(toggle.QuerySelector("svg path"));
        toggle.Click();

        Assert.False(cut.Find(".trip-updates-body").HasAttribute("hidden"));
        Assert.DoesNotContain("trip-updates-collapsed", cut.Find("section").ClassList);
        Assert.Equal("true", cut.Find("button[aria-label='Collapse trip updates']").GetAttribute("aria-expanded"));
        Assert.Single(api.PageRequests);
        if (canEdit)
        {
            Assert.Same(composer, cut.FindComponent<TripNoteComposer>().Instance);
            Assert.Equal("Keep my unsaved trip note.", cut.Find("textarea").GetAttribute("value"));
        }
        else
        {
            Assert.Empty(cut.FindAll("textarea"));
            Assert.Contains("only the owner and collaborators", cut.Find(".trip-updates-footer").TextContent);
        }
    }

    [Fact]
    public void FooterCanSaveANoteWhileTheFeedStaysCollapsed()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var api = new StubTripUpdatesApiClient();
        Services.AddSingleton<ITripUpdatesApiClient>(api);
        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, Guid.NewGuid())
            .Add(component => component.CanEdit, true));
        cut.Find("button[aria-label='Collapse trip updates']").Click();

        cut.Find(".trip-updates-footer textarea").Input("A note from the visible footer.");
        cut.Find(".trip-updates-footer form").Submit();

        cut.WaitForAssertion(() => Assert.Contains("Note added.", cut.Find(".trip-updates-footer").TextContent));
        Assert.Single(api.NoteRequests);
        Assert.True(cut.Find(".trip-updates-body").HasAttribute("hidden"));
        Assert.Equal(string.Empty, cut.Find("textarea").GetAttribute("value"));
        cut.Find("button[aria-label='Expand trip updates']").Click();
        Assert.Equal("A note from the visible footer.", cut.Find(".trip-update-message").TextContent);
    }

    [Fact]
    public void RefreshWhileCollapsedUpdatesTheFeedWithoutExpandingIt()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        var api = new StubTripUpdatesApiClient();
        Services.AddSingleton<ITripUpdatesApiClient>(api);
        var cut = Render<TripUpdatesCard>(parameters => parameters.Add(component => component.TripId, tripId));
        cut.Find("button[aria-label='Collapse trip updates']").Click();
        api.PageHandler = (_, _, _, _) => Task.FromResult(new TripUpdatePageResponse([
            Entry(tripId, "note", "note.added", "trip", tripId, "Trip")
        ]));

        cut.Find("button[aria-label='Refresh trip updates']").Click();

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-update-entry")));
        Assert.True(cut.Find(".trip-updates-body").HasAttribute("hidden"));
        cut.Find("button[aria-label='Expand trip updates']").Click();
        Assert.False(cut.Find(".trip-updates-body").HasAttribute("hidden"));
        Assert.Single(cut.FindAll(".trip-update-entry"));
    }

    [Fact]
    public async Task SwitchingTripsStartsExpandedAndClearsThePreviousNoteDraft()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITripUpdatesApiClient>(new StubTripUpdatesApiClient());
        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, Guid.NewGuid())
            .Add(component => component.CanEdit, true));
        cut.Find("textarea").Input("Previous trip draft.");
        cut.Find("button[aria-label='Collapse trip updates']").Click();

        await cut.InvokeAsync(() => cut.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(TripUpdatesCard.TripId)] = Guid.NewGuid() })));

        cut.WaitForAssertion(() => Assert.False(cut.Find(".trip-updates-body").HasAttribute("hidden")));
        Assert.Equal("true", cut.Find("button[aria-label='Collapse trip updates']").GetAttribute("aria-expanded"));
        Assert.Equal(string.Empty, cut.Find("textarea").GetAttribute("value"));
    }

    [Fact]
    public void LoadingCard_AnnouncesStatusAndProvidesKeyboardFocusableEntryList()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        var pending = new TaskCompletionSource<TripUpdatePageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        Services.AddSingleton<ITripUpdatesApiClient>(new StubTripUpdatesApiClient
        {
            PageHandler = (_, _, _, _) => pending.Task
        });

        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, tripId)
            .Add(component => component.CanEdit, true));

        var status = cut.Find("[role=status]");
        Assert.Equal("polite", status.GetAttribute("aria-live"));
        Assert.Contains("Loading trip updates", status.TextContent, StringComparison.Ordinal);

        pending.SetResult(new TripUpdatePageResponse([Entry(tripId, "note", "note.added", "trip", tripId, "Trip")]));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-update-entry")));
        Assert.Equal("0", cut.Find("ol.trip-updates-list").GetAttribute("tabindex"));
        Assert.Equal("Trip activity entries", cut.Find("[role=region]").GetAttribute("aria-label"));
    }

    [Fact]
    public void PopulatedCard_ShowsFiveAccessibleCategoriesAndOnlyLiveSubjectLinks()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        var legId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var entries = new[]
        {
            Entry(tripId, "audit", "trip.created", "trip", tripId, "Trip"),
            Entry(tripId, "leg", "leg.updated", "leg", legId, "Flight", subjectAvailable: true),
            Entry(tripId, "item", "item.created", "item", itemId, "Museum", subjectAvailable: false),
            Entry(tripId, "share", "share.added", "trip", tripId, "Trip"),
            Entry(tripId, "note", "note.added", "trip", tripId, "Trip", source: "inbox-planner")
        };
        var api = new StubTripUpdatesApiClient
        {
            PageHandler = (_, _, _, _) => Task.FromResult(new TripUpdatePageResponse(entries))
        };
        Services.AddSingleton<ITripUpdatesApiClient>(api);

        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, tripId)
            .Add(component => component.CanEdit, false));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-update-entry")));

        Assert.Equal(new[] { "Audit", "Leg", "Item", "Share", "Note" },
            cut.FindAll(".trip-update-category").Select(element => element.TextContent.Trim()));
        Assert.All(cut.FindAll(".trip-update-entry"), entry =>
        {
            var titleRow = entry.QuerySelector(".trip-update-title")!;
            Assert.Equal("H3", titleRow.Children[0].TagName);
            Assert.Contains("trip-update-category", titleRow.Children[1].ClassName);
            var time = titleRow.ParentElement!.Children[1];
            Assert.Equal("TIME", time.TagName);
            Assert.NotNull(time.GetAttribute("datetime"));
        });
        Assert.Equal(4, cut.FindAll(".trip-update-message").Count);
        Assert.All(cut.FindAll(".trip-update-message"), message =>
        {
            Assert.Contains("small", message.ClassList);
            Assert.DoesNotContain("text-secondary", message.ClassList);
        });
        Assert.All(cut.FindAll(".trip-update-icon"), icon => Assert.NotNull(icon.QuerySelector("svg")));
        Assert.Equal(new[] { "Flight", "Museum" },
            cut.FindAll(".trip-update-subject").Select(element => element.TextContent));
        Assert.Contains("Traveler", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Inbox Planner", cut.Markup, StringComparison.Ordinal);
        Assert.Equal(1, cut.FindAll(".trip-update-content a").Count);
        Assert.Contains($"#leg-{legId:D}", cut.Find(".trip-update-content a").GetAttribute("href"), StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("textarea"));
        Assert.Contains("only the owner and collaborators", cut.Markup, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("item.created", "New Trip Item", "application", true)]
    [InlineData("item.created", "New Trip Item", "inbox-planner", true)]
    [InlineData("item.deleted", "Removed Trip Item", "application", false)]
    public void ItemCreationAndRemovalKeepTheSubjectAndAttributionWithoutRedundantMessages(
        string operation, string heading, string source, bool subjectAvailable)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        Services.AddSingleton<ITripUpdatesApiClient>(new StubTripUpdatesApiClient
        {
            PageHandler = (_, _, _, _) => Task.FromResult(new TripUpdatePageResponse([
                Entry(tripId, "item", operation, "item", itemId, "Museum visit",
                    subjectAvailable, source) with { ActorDisplayName = "Trip Owner" }
            ]))
        });

        var cut = Render<TripUpdatesCard>(parameters => parameters.Add(component => component.TripId, tripId));

        cut.WaitForAssertion(() => Assert.Equal(heading, cut.Find(".trip-update-content h3").TextContent));
        Assert.Equal("Museum visit", cut.Find(".trip-update-subject").TextContent);
        Assert.Equal("Item", cut.Find(".trip-update-category").TextContent);
        Assert.Contains("Trip Owner", cut.Markup, StringComparison.Ordinal);
        Assert.NotNull(cut.Find("time[datetime]"));
        Assert.Empty(cut.FindAll(".trip-update-message"));
        Assert.DoesNotContain("Safe plain text.", cut.Markup, StringComparison.Ordinal);
        Assert.Equal(subjectAvailable, cut.FindAll(".trip-update-content a").Count == 1);
        Assert.Equal(source == "inbox-planner", cut.FindAll(".trip-update-source").Count == 1);
    }

    [Fact]
    public void ItemUpdateRetainsItsMessageAndSubject()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        Services.AddSingleton<ITripUpdatesApiClient>(new StubTripUpdatesApiClient
        {
            PageHandler = (_, _, _, _) => Task.FromResult(new TripUpdatePageResponse([
                Entry(tripId, "item", "item.updated", "item", Guid.NewGuid(), "Museum visit")
            ]))
        });

        var cut = Render<TripUpdatesCard>(parameters => parameters.Add(component => component.TripId, tripId));

        cut.WaitForAssertion(() => Assert.Equal("Safe plain text.", cut.Find(".trip-update-message").TextContent));
        Assert.Equal("Museum visit", cut.Find(".trip-update-subject").TextContent);
    }

    [Theory]
    [InlineData("trip.created", "New Trip")]
    [InlineData("trip.updated", "Updated Trip")]
    [InlineData("leg.created", "New Trip Leg")]
    [InlineData("leg.updated", "Update Trip Leg")]
    [InlineData("leg.deleted", "Removed Trip Leg")]
    [InlineData("item.created", "New Trip Item")]
    [InlineData("item.updated", "Updated Trip Item")]
    [InlineData("item.deleted", "Removed Trip Item")]
    [InlineData("share.added", "Trip Shared")]
    [InlineData("share.updated", "Trip Sharing Updated")]
    [InlineData("share.removed", "Trip Sharing Removed")]
    [InlineData("note.added", "New Note")]
    [InlineData("future.operation", "Trip Update")]
    public void EntryHeadingDescribesTheEventRatherThanTheSubject(string operation, string expected)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        Services.AddSingleton<ITripUpdatesApiClient>(new StubTripUpdatesApiClient
        {
            PageHandler = (_, _, _, _) => Task.FromResult(new TripUpdatePageResponse([
                Entry(tripId, "audit", operation, "trip", tripId, "Subject title")
            ]))
        });

        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, tripId));

        cut.WaitForAssertion(() => Assert.Equal(expected, cut.Find(".trip-update-content h3").TextContent));
    }

    [Fact]
    public void MessageMarkupIsRenderedAsText()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        var message = "<script>alert(1)</script>";
        Services.AddSingleton<ITripUpdatesApiClient>(new StubTripUpdatesApiClient
        {
            PageHandler = (_, _, _, _) => Task.FromResult(new TripUpdatePageResponse([
                new TripUpdateResponse(
                    Guid.NewGuid(), tripId, "note", "note.added", "trip", tripId, "Trip", true,
                    message, "Traveler", "application", DateTimeOffset.UtcNow)
            ]))
        });

        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, tripId)
            .Add(component => component.CanEdit, false));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-update-entry")));

        Assert.Equal(message, cut.Find(".trip-update-message").TextContent);
        Assert.Null(cut.Find(".trip-update-message").QuerySelector("script"));
        Assert.DoesNotContain(message, cut.Find(".trip-update-message").InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public void AccessLossClearsPrivateFeedAndARecoveryReloadRestoresIt()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        var entry = Entry(tripId, "note", "note.added", "trip", tripId, "Trip");
        var accessLost = false;
        var api = new StubTripUpdatesApiClient
        {
            PageHandler = (_, _, _, _) => accessLost
                ? Task.FromException<TripUpdatePageResponse>(
                    new TripUpdatesApiException(System.Net.HttpStatusCode.Forbidden, "Denied."))
                : Task.FromResult(new TripUpdatePageResponse([entry]))
        };
        Services.AddSingleton<ITripUpdatesApiClient>(api);

        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, tripId)
            .Add(component => component.CanEdit, true));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-update-entry")));

        accessLost = true;
        cut.Find("button[aria-label='Refresh trip updates']").Click();
        cut.WaitForAssertion(() => Assert.Contains("no longer available", cut.Markup, StringComparison.Ordinal));
        Assert.Empty(cut.FindAll(".trip-update-entry"));
        Assert.Empty(cut.FindAll("textarea"));

        accessLost = false;
        cut.Find("button[aria-label='Refresh trip updates']").Click();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-update-entry")));
        Assert.NotNull(cut.Find("textarea"));
        Assert.NotNull(cut.Find("time[datetime]"));
    }

    [Fact]
    public async Task LateCompletionFromPreviousTripCannotReplaceCurrentFeed()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var previousTrip = Guid.NewGuid();
        var currentTrip = Guid.NewGuid();
        var previousPage = new TaskCompletionSource<TripUpdatePageResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var currentEntry = Entry(currentTrip, "note", "note.added", "trip", currentTrip, "Current trip")
            with { Message = "Current trip note" };
        var api = new StubTripUpdatesApiClient
        {
            PageHandler = (tripId, _, _, _) => tripId == previousTrip
                ? previousPage.Task
                : Task.FromResult(new TripUpdatePageResponse([currentEntry]))
        };
        Services.AddSingleton<ITripUpdatesApiClient>(api);

        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, previousTrip)
            .Add(component => component.CanEdit, true));
        await cut.InvokeAsync(() => cut.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?>
            {
                [nameof(TripUpdatesCard.TripId)] = currentTrip,
                [nameof(TripUpdatesCard.CanEdit)] = true
            })));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-update-entry")));

        previousPage.SetResult(new TripUpdatePageResponse([
            Entry(previousTrip, "note", "note.added", "trip", previousTrip, "Previous trip")
                with { Message = "Previous trip note" }
        ]));

        cut.WaitForAssertion(() =>
        {
            Assert.Single(cut.FindAll(".trip-update-entry"));
            Assert.Contains("Current trip", cut.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain("Previous trip", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void LoadOlderDeduplicatesAndRefreshRestartsFromNewestPage()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        var first = Entry(tripId, "note", "note.added", "trip", tripId, "Trip", id: Guid.NewGuid());
        var older = Entry(tripId, "item", "item.created", "item", Guid.NewGuid(), "Old item", id: Guid.NewGuid());
        var call = 0;
        var api = new StubTripUpdatesApiClient
        {
            PageHandler = (_, _, cursor, _) => Task.FromResult(
                cursor is null
                    ? new TripUpdatePageResponse([first], "next")
                    : new TripUpdatePageResponse([first, older]))
        };
        Services.AddSingleton<ITripUpdatesApiClient>(api);

        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, tripId)
            .Add(component => component.CanEdit, true));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-update-entry")));
        cut.FindAll("button").Single(button => button.TextContent.Contains("Load older", StringComparison.Ordinal)).Click();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".trip-update-entry").Count));
        Assert.Equal("next", api.PageRequests[^1].Cursor);

        api.PageHandler = (_, _, _, _) =>
        {
            call++;
            return Task.FromResult(new TripUpdatePageResponse([older]));
        };
        cut.Find("button[aria-label='Refresh trip updates']").Click();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-update-entry")));
        Assert.Null(api.PageRequests[^1].Cursor);
        Assert.Equal(1, call);
        Assert.NotNull(cut.Find("textarea"));
        Assert.NotNull(cut.Find("button[type=submit]"));
    }

    [Fact]
    public void ReloadFailureKeepsEntriesAndReportsStaleData()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        var entry = Entry(tripId, "audit", "trip.updated", "trip", tripId, "Trip");
        var fail = false;
        var api = new StubTripUpdatesApiClient
        {
            PageHandler = (_, _, _, _) => fail
                ? Task.FromException<TripUpdatePageResponse>(
                    new TripUpdatesApiException(System.Net.HttpStatusCode.ServiceUnavailable, "Temporary service issue."))
                : Task.FromResult(new TripUpdatePageResponse([entry]))
        };
        Services.AddSingleton<ITripUpdatesApiClient>(api);

        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, tripId)
            .Add(component => component.CanEdit, false));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-update-entry")));

        fail = true;
        cut.Find("button[aria-label='Refresh trip updates']").Click();
        cut.WaitForAssertion(() => Assert.Contains("may not include the latest changes", cut.Markup));

        Assert.Single(cut.FindAll(".trip-update-entry"));
        Assert.Contains("Temporary service issue", cut.Markup);
    }

    [Fact]
    public void OlderPageFailureKeepsLoadedEntriesAndExposesRetryableStatus()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var tripId = Guid.NewGuid();
        var first = Entry(tripId, "audit", "trip.created", "trip", tripId, "Trip");
        var api = new StubTripUpdatesApiClient
        {
            PageHandler = (_, _, cursor, _) => cursor is null
                ? Task.FromResult(new TripUpdatePageResponse([first], "next"))
                : Task.FromException<TripUpdatePageResponse>(
                    new TripUpdatesApiException(System.Net.HttpStatusCode.ServiceUnavailable, "Page unavailable."))
        };
        Services.AddSingleton<ITripUpdatesApiClient>(api);

        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, tripId)
            .Add(component => component.CanEdit, false));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-update-entry")));
        cut.FindAll("button").Single(button => button.TextContent.Contains("Load older", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() => Assert.Contains("could not be loaded", cut.Find("[role=alert]").TextContent));
        Assert.Single(cut.FindAll(".trip-update-entry"));
        Assert.Contains("Load older", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void AuthorizedEmptyCardAndViewerHaveExplicitEmptyAndReadOnlyStates()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITripUpdatesApiClient>(new StubTripUpdatesApiClient());
        var cut = Render<TripUpdatesCard>(parameters => parameters
            .Add(component => component.TripId, Guid.NewGuid())
            .Add(component => component.CanEdit, false));

        cut.WaitForAssertion(() => Assert.Equal(
            "No updates yet! Updates will automatically be created based on your trip changes or added notes.",
            cut.Find(".trip-updates-list-region p").TextContent));
        Assert.Empty(cut.FindAll("textarea"));
        Assert.Contains("only the owner and collaborators", cut.Markup);
    }

    private static TripUpdateResponse Entry(
        Guid tripId,
        string category,
        string operation,
        string subjectType,
        Guid subjectId,
        string subjectTitle,
        bool subjectAvailable = false,
        string source = "application",
        Guid? id = null)
        => new(id ?? Guid.NewGuid(), tripId, category, operation, subjectType, subjectId,
            subjectTitle, subjectAvailable, "Safe plain text.", null, source, DateTimeOffset.UtcNow);
}
