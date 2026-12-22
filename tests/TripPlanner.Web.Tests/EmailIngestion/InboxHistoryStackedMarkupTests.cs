using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.EmailIngestion;
using TripPlanner.Web.Components.Pages.EmailIngestion;
using TripPlanner.Web.Features.InboxHistory;
using TripPlanner.Web.Features.Profile;
using TripPlanner.Web.Tests.Auth;
using TripPlanner.Web.Tests.Profile;

namespace TripPlanner.Web.Tests.EmailIngestion;

/// <summary>
/// Feature 050: the Inbox history table carries explicit table roles and the hooks the stacked phone layout needs
/// (data-label, the action cell class, a status icon) and its list states carry the shared state pattern, while every
/// existing hook, text, and the focus order stay as the <see cref="ListPagesHooksTests"/> guard recorded them.
/// </summary>
public sealed class InboxHistoryStackedMarkupTests : BunitContext
{
    public InboxHistoryStackedMarkupTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IProfileApiClient>(new RecordingProfileApiClient(ProfileTestData.CompleteProfile()));
        Services.AddSingleton<AuthenticationStateProvider>(new TestAuthenticationStateProvider(isAuthenticated: true));
    }

    private IRenderedComponent<InboxHistory> RenderHistory(params InboxEmailDto[] items)
    {
        Services.AddSingleton<IInboxHistoryApiClient>(new Stub(Task.FromResult<IReadOnlyList<InboxEmailDto>>(items)));
        return Render<InboxHistory>();
    }

    private static InboxEmailDto Email(string subject, ParseStatus status, string sender = "traveler@contoso.com")
        => new(Guid.NewGuid(), sender, subject, new DateTimeOffset(2026, 8, 1, 10, 0, 0, TimeSpan.Zero), status);

    [Fact]
    public void Table_CarriesExplicitRoles_OnEveryElement()
    {
        var cut = RenderHistory(ListPagesHooksTests.EmailsOfEveryStatus());
        cut.WaitForAssertion(() => Assert.Contains("Hotel booking", cut.Markup));

        Assert.Equal("table", cut.Find("table.inbox-history-table").GetAttribute("role"));
        Assert.Equal(["rowgroup", "rowgroup"], cut.FindAll(".inbox-history-table > thead, .inbox-history-table > tbody").Select(group => group.GetAttribute("role")));
        Assert.All(cut.FindAll(".inbox-history-table tr"), row => Assert.Equal("row", row.GetAttribute("role")));
        Assert.Equal(4, cut.FindAll(".inbox-history-table tr").Count);

        var headers = cut.FindAll(".inbox-history-table thead th");
        Assert.Equal(5, headers.Count);
        Assert.All(headers, header => Assert.Equal("columnheader", header.GetAttribute("role")));

        var cells = cut.FindAll(".inbox-history-table tbody td");
        Assert.Equal(15, cells.Count);
        Assert.All(cells, cell => Assert.Equal("cell", cell.GetAttribute("role")));
    }

    [Fact]
    public void FromReceivedAndStatusCells_CarryTheirCaption_AndTheSubjectAndActionCellsDoNot()
    {
        var cut = RenderHistory(ListPagesHooksTests.EmailsOfEveryStatus());
        cut.WaitForAssertion(() => Assert.Contains("Hotel booking", cut.Markup));

        foreach (var row in cut.FindAll(".inbox-history-table tbody tr"))
        {
            var cells = row.QuerySelectorAll("td");
            Assert.Null(cells[0].GetAttribute("data-label"));
            Assert.Equal("From", cells[1].GetAttribute("data-label"));
            Assert.Equal("Received", cells[2].GetAttribute("data-label"));
            Assert.Equal("Status", cells[3].GetAttribute("data-label"));
            Assert.Null(cells[4].GetAttribute("data-label"));
        }
    }

    [Theory]
    [InlineData(ParseStatus.Parsed, "tp-badge-success")]
    [InlineData(ParseStatus.Failed, "tp-badge-danger")]
    [InlineData(ParseStatus.Unsupported, "tp-badge-warning")]
    public void StatusBadge_KeepsItsTextAndName_AndGainsAnIconPerStatus(ParseStatus status, string badgeClass)
    {
        var cut = RenderHistory(Email("Booking", status));
        cut.WaitForAssertion(() => Assert.Contains("Booking", cut.Markup));

        var badge = cut.Find("tbody .badge");
        Assert.Contains(badgeClass, badge.ClassList);
        Assert.Equal(status.ToString(), badge.TextContent.Trim());
        Assert.Equal(status.ToString(), badge.GetAttribute("aria-label"));
        var icon = badge.QuerySelector("svg");
        Assert.NotNull(icon);
        Assert.Contains("d-print-none", icon.ClassList);
        Assert.Contains("me-1", icon.ClassList);
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.Equal(badge.FirstElementChild, icon);
    }

    [Fact]
    public void StatusIcons_DifferByStatus()
    {
        var cut = RenderHistory(ListPagesHooksTests.EmailsOfEveryStatus());
        cut.WaitForAssertion(() => Assert.Contains("Hotel booking", cut.Markup));

        var icons = cut.FindAll("tbody .badge svg").Select(icon => icon.InnerHtml).ToList();
        Assert.Equal(3, icons.Count);
        Assert.Equal(3, icons.Distinct().Count());
    }

    [Fact]
    public void ActionCell_HasItsClass_AndHoldsTheReprocessButtonOnlyForFailedAndUnsupported()
    {
        var cut = RenderHistory(ListPagesHooksTests.EmailsOfEveryStatus());
        cut.WaitForAssertion(() => Assert.Contains("Hotel booking", cut.Markup));

        var cells = cut.FindAll("tbody tr").Select(row => row.QuerySelectorAll("td")[4]).ToList();
        Assert.All(cells, cell => Assert.Contains("inbox-history-action", cell.ClassList));
        Assert.Equal([0, 1, 1], cells.Select(cell => cell.QuerySelectorAll("button").Length));
        Assert.Empty(cells[0].Children);
    }

    [Fact]
    public void Table_KeepsItsClassesAndLabel()
    {
        var cut = RenderHistory(ListPagesHooksTests.EmailsOfEveryStatus());
        cut.WaitForAssertion(() => Assert.Contains("Hotel booking", cut.Markup));

        var table = cut.Find("table");
        foreach (var name in new[] { "table", "table-striped", "table-hover", "align-middle", "tp-card-table", "mb-0", "inbox-history-table" })
        {
            Assert.Contains(name, table.ClassList);
        }

        Assert.Equal("Inbox email history", table.GetAttribute("aria-label"));
        Assert.Equal(["Subject", "From", "Received", "Status", ""], cut.FindAll("thead th").Select(th => th.TextContent.Trim()));
    }

    [Fact]
    public void AnEmptySubject_KeepsTheOtherFields()
    {
        var cut = RenderHistory(Email(string.Empty, ParseStatus.Parsed, "sender@contoso.com"));
        cut.WaitForAssertion(() => Assert.Contains("sender@contoso.com", cut.Markup));

        var cells = cut.FindAll("tbody td");
        Assert.Equal(string.Empty, cells[0].TextContent.Trim());
        Assert.Equal("sender@contoso.com", cells[1].TextContent.Trim());
        Assert.False(string.IsNullOrWhiteSpace(cells[2].TextContent));
        Assert.Equal("Parsed", cells[3].TextContent.Trim());
    }

    [Fact]
    public void Empty_KeepsItsTextAndRole_AndGainsTheStatePatternAndAnIcon()
    {
        var cut = RenderHistory();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".alert-info")));

        var state = cut.Find(".card-body.p-0 > .p-3 > .alert-info[role='status']");
        Assert.Equal("No emails have been received yet.", state.TextContent);
        Assert.Contains("tp-list-state", state.ClassList);
        Assert.Contains("tp-list-state-info", state.ClassList);
        Assert.NotNull(state.QuerySelector(":scope > svg.d-print-none"));
    }

    [Fact]
    public void LoadFailure_KeepsItsTextAndRole_AndGainsTheWarningStatePattern()
    {
        Services.AddSingleton<IInboxHistoryApiClient>(new Stub(Task.FromException<IReadOnlyList<InboxEmailDto>>(new HttpRequestException("down"))));
        var cut = Render<InboxHistory>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".alert-warning")));

        var state = cut.Find(".card-body.p-0 > .p-3 > .alert-warning[role='alert']");
        Assert.Equal("We couldn't load your inbox history. Please try again.", state.TextContent);
        Assert.Contains("tp-list-state", state.ClassList);
        Assert.Contains("tp-list-state-warning", state.ClassList);
        Assert.NotNull(state.QuerySelector(":scope > svg.d-print-none"));
    }

    [Fact]
    public async Task Loading_KeepsItsTextAndRole_AndGainsTheStatePatternAndAnIcon()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<InboxEmailDto>>();
        Services.AddSingleton<IInboxHistoryApiClient>(new Stub(pending.Task));

        var cut = Render<InboxHistory>();

        var state = cut.Find(".card-body.p-0 > [role='status']");
        Assert.Equal("Loading inbox history...", state.TextContent);
        Assert.Contains("p-3", state.ClassList);
        Assert.Contains("tp-list-state", state.ClassList);
        Assert.Contains("tp-list-state-info", state.ClassList);
        Assert.NotNull(state.QuerySelector(":scope > svg.d-print-none"));
        pending.SetResult([]);
        await cut.InvokeAsync(() => Task.CompletedTask);
    }

    [Fact]
    public void FocusOrder_EqualsTheRecordedBaseline_AndNoTabindexIsAdded()
    {
        var cut = RenderHistory(ListPagesHooksTests.EmailsOfEveryStatus());
        cut.WaitForAssertion(() => Assert.Contains("Hotel booking", cut.Markup));

        Assert.Equal(ListPagesHooksTests.HistoryFocusOrder, ListPagesHooksTests.FocusOrder(cut));
        Assert.Empty(cut.FindAll(".inbox-history-page .card [tabindex]"));
    }

    private sealed class Stub(Task<IReadOnlyList<InboxEmailDto>> history) : IInboxHistoryApiClient
    {
        public Task<IReadOnlyList<InboxEmailDto>> GetHistoryAsync(CancellationToken ct = default) => history;

        public Task<bool> ReprocessEmailAsync(Guid inboxEmailId, CancellationToken ct = default) => Task.FromResult(true);
    }
}
