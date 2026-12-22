using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Web.Components.Pages.Notifications;
using TripPlanner.Web.Components.Shared;
using TripPlanner.Web.Features.Notifications;

namespace TripPlanner.Web.Tests.Notifications;

public class NotificationsPageTests : BunitContext
{
    public NotificationsPageTests()
    {
        Services.AddSingleton<NotificationCountState>();
    }

    [Fact]
    public void ListGroupLayoutPutsDateOnTitleLineAndLinksCompletedInboxItemsToHistory()
    {
        var pending = EmailNotification("Pending subject");
        var completed = pending with
        {
            NotificationId = Guid.NewGuid(),
            ActionStatus = NotificationActionStatus.Completed,
            CompletedAtUtc = DateTimeOffset.UtcNow,
            ReadAtUtc = DateTimeOffset.UtcNow
        };
        Services.AddSingleton<INotificationApiClient>(new StubNotificationApiClient(true) { Items = [pending, completed] });

        var cut = Render<NotificationsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Single(cut.FindAll(".card"));
            Assert.Empty(cut.FindAll(".notification-card"));
            Assert.NotNull(cut.Find(".notifications-page > .card.tp-table-card > .card-body.p-0 > ul.list-group.list-group-flush.notification-list[aria-label='Notifications']"));
            var cards = cut.FindAll(".notification-list > li.notification-item");
            Assert.Equal(2, cards.Count);
            Assert.All(cards, card =>
            {
                Assert.Contains("list-group-item", card.ClassList);
                Assert.DoesNotContain("card", card.ClassList);
                Assert.DoesNotContain("mb-2", card.ClassList);
                Assert.NotNull(card.QuerySelector(".notification-selection input[type='checkbox']"));
                var body = card.QuerySelector(".card-body")!;
                var row = Assert.Single(body.Children);
                Assert.Equal(2, row.Children.Length);
                var content = row.Children[0];
                Assert.NotNull(content.QuerySelector("[data-testid='notification-date']"));
                Assert.NotNull(content.QuerySelector("[data-testid='notification-email-subject']"));
                Assert.Contains("Review and confirm the extracted items.", content.TextContent, StringComparison.Ordinal);
                Assert.NotNull(row.Children[1].QuerySelector("button[title='Delete this notification']"));
            });
            Assert.Contains("Completed", cards[1].QuerySelector(".card-body > div > div:first-child")!.TextContent, StringComparison.Ordinal);
            Assert.Contains("notification-unread", cards[0].ClassList);
            Assert.DoesNotContain("notification-unread", cards[1].ClassList);
            Assert.NotNull(cards[0].QuerySelector("[data-testid='notification-date']"));
            Assert.Equal("Action needed", cards[0].QuerySelector(".badge")!.TextContent.Trim());
            Assert.DoesNotContain("Action needed", cards[1].TextContent, StringComparison.Ordinal);
            Assert.Equal("/inbox/drafts", cards[0].QuerySelector("a.btn")!.GetAttribute("href"));
            Assert.Equal("/inbox/history", cards[1].QuerySelector("a.btn")!.GetAttribute("href"));
            var buttons = cards[0].QuerySelectorAll(".btn").Select(b => b.GetAttribute("title")).ToArray();
            Assert.True(Array.IndexOf(buttons, "Review parsed email items in your inbox") < Array.IndexOf(buttons, "Delete this notification"));
        });
    }

    [Fact]
    public void TripNotificationLinksItsTitleInsteadOfShowingAButton()
    {
        Services.AddSingleton<INotificationApiClient>(new StubNotificationApiClient(true));

        var cut = Render<NotificationsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.StartsWith("/trips/", cut.Find("[data-testid='notification-title-link']").GetAttribute("href"), StringComparison.Ordinal);
            Assert.Empty(cut.FindAll("a.btn"));
        });
    }

    [Fact]
    public void EmailSubjectsDistinguishOtherwiseIdenticalNotificationsAndRenderAsText()
    {
        string[] subjects = ["Flight ABC123 confirmation", "Hotel booking in Seattle", "<script>alert('booking')</script>"];
        var client = new StubNotificationApiClient(true)
        {
            Items = subjects.Select(EmailNotification).ToArray()
        };
        Services.AddSingleton<INotificationApiClient>(client);

        var cut = Render<NotificationsIndex>();

        cut.WaitForAssertion(() =>
        {
            var cards = cut.FindAll(".notification-item");
            Assert.Equal(subjects.Length, cards.Count);
            for (var i = 0; i < subjects.Length; i++)
            {
                var subject = cards[i].QuerySelector("[data-testid='notification-email-subject']");
                Assert.NotNull(subject);
                Assert.Equal($"Email subject: {subjects[i]}", subject.TextContent.Trim());
            }
            Assert.Empty(cut.FindAll("script"));
            Assert.Equal(subjects.Length, cut.FindAll("a[href='/inbox/drafts']").Count);
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingOrBlankEmailSubjectDoesNotAddAnEmptyLine(string? subject)
    {
        Services.AddSingleton<INotificationApiClient>(new StubNotificationApiClient(true)
        {
            Items = [EmailNotification(subject)]
        });

        var cut = Render<NotificationsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Single(cut.FindAll(".notification-item"));
            Assert.Empty(cut.FindAll("[data-testid='notification-email-subject']"));
            Assert.Contains("Review and confirm the extracted items.", cut.Markup, StringComparison.Ordinal);
        });
    }

    private static NotificationResponse EmailNotification(string? subject) => new(
        Guid.NewGuid(), NotificationCategories.ParsedEmail, NotificationKind.Actionable,
        NotificationTargetType.Person, null, null, "New trip item ready to review",
        "Review and confirm the extracted items.", DateTimeOffset.UtcNow, null,
        NotificationActionStatus.Pending, null, null, NotificationEmailStatus.NotRequested, false, subject);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CardHeaderPreservesRefreshAndConditionalMarkAllRead(bool hasNotifications)
    {
        var client = new StubNotificationApiClient(hasNotifications);
        Services.AddSingleton<INotificationApiClient>(client);

        var cut = Render<NotificationsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(["Home", "Notifications"], cut.FindAll(".breadcrumb-item").Select(item => item.TextContent.Trim()));
            Assert.Equal("/", cut.Find(".entry-breadcrumb a").GetAttribute("href"));
            Assert.Equal("Notifications", cut.Find(".entry-breadcrumb [aria-current='page']").TextContent);
            Assert.NotNull(cut.Find("section.notifications-page > header.entry-page-heading:first-of-type > nav.entry-breadcrumb"));
            Assert.Equal("Notifications", cut.Find("header.entry-page-heading h1").TextContent);
            Assert.Single(cut.FindAll("h1"));
            Assert.Equal("-1", cut.Find("h1").GetAttribute("tabindex"));
            Assert.Equal("notification", cut.FindComponent<EntryPageHeading>().Instance.Icon);
            Assert.NotNull(cut.Find(".entry-page-icon svg[aria-hidden='true'] path"));
            Assert.Empty(cut.FindAll(".entry-page-actions"));
            Assert.NotNull(cut.Find(".notifications-page > .card.tp-table-card > .card-header > [role='toolbar'].justify-content-end[aria-label='Notification actions']"));
            Assert.Equal(hasNotifications ? 5 : 1, cut.FindAll(".card-header button.btn-sm").Count);
            Assert.NotNull(cut.Find(".tp-table-card > .card-body > .border-top a[href='/profile']"));
            Assert.All(cut.FindAll(".btn"), control =>
            {
                Assert.False(string.IsNullOrWhiteSpace(control.GetAttribute("title")));
                Assert.NotNull(control.QuerySelector("svg[aria-hidden='true']"));
                var label = control.QuerySelector("span");
                Assert.NotNull(label);
                Assert.False(string.IsNullOrWhiteSpace(label.TextContent));
                Assert.Equal(label.TextContent.Trim(), control.TextContent.Trim());
            });
            Assert.Equal(hasNotifications
                ? ["Refresh notifications", "Mark all notifications as read", "Select all displayed notifications",
                    "Deselect all notifications", "Delete selected notifications",
                    "Mark this notification action as complete", "Mark this notification as read", "Delete this notification"]
                : new[] { "Refresh notifications" },
                cut.FindAll(".btn").Select(control => control.GetAttribute("title")));
        });

        var refresh = cut.Find(".card-header button");
        Assert.Equal("Refresh", refresh.TextContent);
        Assert.False(refresh.HasAttribute("disabled"));
        refresh.Click();
        cut.WaitForAssertion(() => Assert.Equal(2, client.Fetches));

        if (hasNotifications)
        {
            Assert.Empty(cut.FindAll(".alert-success[role='status']"));
            var markAllRead = cut.FindAll(".card-header button")[1];
            Assert.Equal("Mark all as read", markAllRead.TextContent);
            markAllRead.Click();
            cut.WaitForAssertion(() =>
            {
                Assert.Equal(1, client.MarkAllReadCalls);
                Assert.Equal(3, client.Fetches);
            });
        }
        else
        {
            var status = cut.Find(".tp-table-card > .card-body > .p-3 > .alert.alert-success[role='status']");
            Assert.Equal("You're all caught up. There's nothing to review right now.", status.TextContent.Trim());
            Assert.DoesNotContain("alert-info", status.ClassList);
            Assert.NotNull(status.QuerySelector("svg.flex-shrink-0[aria-hidden='true'][focusable='false'] rect"));
            Assert.NotNull(status.QuerySelector("svg path"));
            Assert.Contains(cut.FindComponents<ActionIcon>(), icon => icon.Instance.Name == "check-square");
        }
    }

    [Fact]
    public async Task LoadingNotificationsKeepsTheToolbarInsideTheThemedCard()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<NotificationResponse>>();
        Services.AddSingleton<INotificationApiClient>(new StubNotificationApiClient(false) { ListResult = pending.Task });

        var cut = Render<NotificationsIndex>();

        Assert.Equal("Loading notifications...", cut.Find(".tp-table-card > .card-body > [role='status']").TextContent);
        Assert.True(cut.Find(".card-header button.btn-sm").HasAttribute("disabled"));
        Assert.Empty(cut.FindAll(".notification-list"));
        pending.SetResult([EmailNotification("Arrived")]);
        await cut.InvokeAsync(() => Task.CompletedTask);
        cut.WaitForAssertion(() =>
        {
            Assert.Single(cut.FindAll(".notification-list > .notification-item"));
            Assert.False(cut.Find(".card-header button.btn-sm").HasAttribute("disabled"));
        });
    }

    [Fact]
    public void LoadFailuresAppearInsideTheCardWithoutHidingRefresh()
    {
        Services.AddSingleton<INotificationApiClient>(new StubNotificationApiClient(false)
        {
            ListResult = Task.FromException<IReadOnlyList<NotificationResponse>>(new HttpRequestException("Connection failed"))
        });

        var cut = Render<NotificationsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("We couldn't load your notifications. Please try again.",
                cut.Find(".tp-table-card > .card-body > .p-3 > [role='alert']").TextContent);
            Assert.False(cut.Find(".card-header button.btn-sm").HasAttribute("disabled"));
            Assert.Empty(cut.FindAll(".notification-list"));
            Assert.Empty(cut.FindAll(".alert-success"));
        });
    }

    [Fact]
    public void CheckboxesAndSelectionControlsUpdateTheDeleteCount()
    {
        var client = new StubNotificationApiClient(true)
        {
            Items = [EmailNotification("First"), EmailNotification("Second")]
        };
        Services.AddSingleton<INotificationApiClient>(client);
        var cut = Render<NotificationsIndex>();

        var checkboxes = cut.FindAll(".notification-selection input[type='checkbox']");
        Assert.Equal(2, checkboxes.Count);
        Assert.All(checkboxes, checkbox =>
        {
            Assert.Contains("d-flex", checkbox.ParentElement!.ClassList);
            Assert.Contains("align-items-center", checkbox.ParentElement.ClassList);
            Assert.Contains("mt-0", checkbox.ClassList);
            Assert.Equal("Select notification: New trip item ready to review", checkbox.GetAttribute("aria-label"));
            Assert.False(checkbox.HasAttribute("checked"));
        });
        Assert.Equal("Delete (0 items)", cut.Find("button[title='Delete selected notifications']").TextContent.Trim());
        Assert.True(cut.Find("button[title='Delete selected notifications']").HasAttribute("disabled"));
        Assert.True(cut.Find("button[title='Deselect all notifications']").HasAttribute("disabled"));

        checkboxes[0].Change(true);
        Assert.Equal("Delete (1 items)", cut.Find("button[title='Delete selected notifications']").TextContent.Trim());
        Assert.False(cut.Find("button[title='Delete selected notifications']").HasAttribute("disabled"));
        cut.FindAll("input[type='checkbox']")[0].Change(false);
        Assert.Equal("Delete (0 items)", cut.Find("button[title='Delete selected notifications']").TextContent.Trim());

        cut.Find("button[title='Select all displayed notifications']").Click();
        Assert.Equal("Delete (2 items)", cut.Find("button[title='Delete selected notifications']").TextContent.Trim());
        Assert.All(cut.FindAll("input[type='checkbox']"), checkbox => Assert.True(checkbox.HasAttribute("checked")));
        Assert.True(cut.Find("button[title='Select all displayed notifications']").HasAttribute("disabled"));

        cut.Find("button[title='Deselect all notifications']").Click();
        Assert.Equal("Delete (0 items)", cut.Find("button[title='Delete selected notifications']").TextContent.Trim());
        Assert.All(cut.FindAll("input[type='checkbox']"), checkbox => Assert.False(checkbox.HasAttribute("checked")));
        Assert.Empty(client.DeleteCalls);
    }

    [Fact]
    public void BulkDeleteDeletesOnlySelectedItemsAndUpdatesTheCountState()
    {
        var items = new[] { EmailNotification("First"), EmailNotification("Second"), EmailNotification("Third") };
        var client = new StubNotificationApiClient(true) { Items = items };
        Services.AddSingleton<INotificationApiClient>(client);
        var countChanges = 0;
        Services.GetRequiredService<NotificationCountState>().Changed += () => countChanges++;
        var cut = Render<NotificationsIndex>();

        cut.FindAll("input[type='checkbox']")[0].Change(true);
        cut.FindAll("input[type='checkbox']")[2].Change(true);
        cut.Find("button[title='Delete selected notifications']").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal([items[0].NotificationId, items[2].NotificationId], client.DeleteCalls);
            Assert.Single(cut.FindAll(".notification-item"));
            Assert.Contains("Second", cut.Find(".notification-item").TextContent);
            Assert.Equal("Delete (0 items)", cut.Find("button[title='Delete selected notifications']").TextContent.Trim());
            Assert.True(cut.Find("button[title='Delete selected notifications']").HasAttribute("disabled"));
            Assert.Equal(1, countChanges);
        });
    }

    [Fact]
    public void SelectingAllThenDeletingShowsTheEmptyState()
    {
        var items = new[] { EmailNotification("First"), EmailNotification("Second") };
        var client = new StubNotificationApiClient(true) { Items = items };
        Services.AddSingleton<INotificationApiClient>(client);
        var cut = Render<NotificationsIndex>();

        cut.Find("button[title='Select all displayed notifications']").Click();
        cut.Find("button[title='Delete selected notifications']").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(2, client.DeleteCalls.Count);
            Assert.Empty(cut.FindAll(".notification-item"));
            Assert.NotNull(cut.Find(".alert-success[role='status']"));
            Assert.Single(cut.FindAll(".card-header button"));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FailedDeletesRemainSelectedAndShowAnError(bool networkFailure)
    {
        var items = new[] { EmailNotification("First"), EmailNotification("Second") };
        var client = new StubNotificationApiClient(true)
        {
            Items = items,
            DeleteResult = id => id == items[0].NotificationId
                ? Task.FromResult(true)
                : networkFailure
                    ? Task.FromException<bool>(new HttpRequestException("Connection failed"))
                    : Task.FromResult(false)
        };
        Services.AddSingleton<INotificationApiClient>(client);
        var cut = Render<NotificationsIndex>();

        cut.Find("button[title='Select all displayed notifications']").Click();
        cut.Find("button[title='Delete selected notifications']").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(2, client.DeleteCalls.Count);
            Assert.Single(cut.FindAll(".notification-item"));
            Assert.Contains("Second", cut.Find(".notification-item").TextContent);
            Assert.True(cut.Find("input[type='checkbox']").HasAttribute("checked"));
            Assert.Equal("Delete (1 items)", cut.Find("button[title='Delete selected notifications']").TextContent.Trim());
            Assert.Equal("Couldn't delete 1 selected notification. Please try again.",
                cut.Find(".tp-table-card > .card-body > .p-3 > [role='alert']").TextContent);
        });
    }

    [Fact]
    public void RefreshAndIndividualDeleteReconcileTheSelection()
    {
        var items = new[] { EmailNotification("First"), EmailNotification("Second") };
        var client = new StubNotificationApiClient(true) { Items = items };
        Services.AddSingleton<INotificationApiClient>(client);
        var cut = Render<NotificationsIndex>();
        cut.Find("button[title='Select all displayed notifications']").Click();
        cut.Find("button[title='Refresh notifications']").Click();
        Assert.Equal("Delete (2 items)", cut.Find("button[title='Delete selected notifications']").TextContent.Trim());

        cut.FindAll("button[title='Delete this notification']")[0].Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Single(cut.FindAll(".notification-item"));
            Assert.Equal("Delete (1 items)", cut.Find("button[title='Delete selected notifications']").TextContent.Trim());
            Assert.True(cut.Find("input[type='checkbox']").HasAttribute("checked"));
        });
    }

    [Fact]
    public async Task DeletionDisablesSelectionAndPreventsDuplicateSubmissions()
    {
        var pendingDelete = new TaskCompletionSource<bool>();
        var client = new StubNotificationApiClient(true)
        {
            Items = [EmailNotification("First")],
            DeleteResult = _ => pendingDelete.Task
        };
        Services.AddSingleton<INotificationApiClient>(client);
        var cut = Render<NotificationsIndex>();
        cut.Find("input[type='checkbox']").Change(true);
        var deletion = cut.Find("button[title='Delete selected notifications']").ClickAsync(new());

        cut.WaitForAssertion(() =>
        {
            Assert.Single(client.DeleteCalls);
            Assert.True(cut.Find("input[type='checkbox']").HasAttribute("disabled"));
            Assert.All(cut.FindAll(".card-header button"), button => Assert.True(button.HasAttribute("disabled")));
        });
        cut.Find("button[title='Delete selected notifications']").Click();
        Assert.Single(client.DeleteCalls);
        pendingDelete.SetResult(true);
        await deletion;
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".notification-item")));
    }

    private sealed class StubNotificationApiClient(bool hasNotifications) : INotificationApiClient
    {
        public IReadOnlyList<NotificationResponse>? Items { get; init; }
        public Task<IReadOnlyList<NotificationResponse>>? ListResult { get; init; }
        public int Fetches { get; private set; }
        public int MarkAllReadCalls { get; private set; }
        public List<Guid> DeleteCalls { get; } = [];
        private readonly HashSet<Guid> _deletedIds = [];
        public Func<Guid, Task<bool>> DeleteResult { get; init; } = _ => Task.FromResult(true);

        public Task<IReadOnlyList<NotificationResponse>> GetListAsync(CancellationToken ct = default)
        {
            Fetches++;
            if (ListResult is not null) return ListResult;
            IReadOnlyList<NotificationResponse> items = Items ?? (hasNotifications
                ? [new(Guid.NewGuid(), NotificationCategories.ParsedEmail, NotificationKind.Actionable,
                    NotificationTargetType.Trip, Guid.NewGuid(), "Summer trip", "Review parsed items", "An email is ready for review.",
                    DateTimeOffset.UtcNow, null, NotificationActionStatus.Pending, null, null,
                    NotificationEmailStatus.NotRequested, true)]
                : []);
            return Task.FromResult<IReadOnlyList<NotificationResponse>>(items.Where(item => !_deletedIds.Contains(item.NotificationId)).ToArray());
        }

        public Task<int> MarkAllReadAsync(CancellationToken ct = default)
        {
            MarkAllReadCalls++;
            return Task.FromResult(1);
        }

        public Task<int> GetTotalCountAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> MarkReadAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CompleteNotificationResponse?> CompleteAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public async Task<bool> DeleteAsync(Guid notificationId, CancellationToken ct = default)
        {
            DeleteCalls.Add(notificationId);
            var deleted = await DeleteResult(notificationId);
            if (deleted) _deletedIds.Add(notificationId);
            return deleted;
        }
        public Task<int> DeleteAllAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<NotificationPreferencesResponse?> GetPreferencesAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<NotificationPreferenceResponse?> UpdatePreferenceAsync(string category, UpdateNotificationPreferenceRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
