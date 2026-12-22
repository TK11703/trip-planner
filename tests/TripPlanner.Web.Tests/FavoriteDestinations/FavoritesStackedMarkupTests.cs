using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.FavoriteDestinations;
using TripPlanner.Web.Features.FavoriteDestinations;
using TripPlanner.Web.Tests.Auth;
using TripPlanner.Web.Tests.EmailIngestion;
using FavoritesPage = TripPlanner.Web.Components.Pages.Favorites;

namespace TripPlanner.Web.Tests.FavoriteDestinations;

/// <summary>
/// Feature 050: the Favorites table carries explicit table roles and the hooks the stacked phone layout needs (data-label,
/// the label wrapper, the visible "Select all" span) and the list states carry the shared state pattern, while every
/// existing hook, text, and the focus order stay as the <see cref="ListPagesHooksTests"/> guard recorded them.
/// </summary>
public sealed class FavoritesStackedMarkupTests : BunitContext
{
    public FavoritesStackedMarkupTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<AuthenticationStateProvider>(new TestAuthenticationStateProvider(isAuthenticated: true));
        Services.AddSingleton<TripPlanner.Web.Features.Feedback.IFeedbackService, TripPlanner.Web.Features.Feedback.FeedbackService>();
    }

    private IRenderedComponent<FavoritesPage> RenderFavorites(params FavoriteDestinationDto[] favorites)
    {
        Services.AddSingleton<IFavoriteDestinationApiClient>(new RecordingFavoriteDestinationApiClient(favorites));
        return Render<FavoritesPage>();
    }

    private IRenderedComponent<FavoritesPage> RenderFavoritesAt(string path)
    {
        Services.AddSingleton<IFavoriteDestinationApiClient>(new RecordingFavoriteDestinationApiClient());
        Services.GetRequiredService<NavigationManager>().NavigateTo(path);
        return Render<FavoritesPage>();
    }

    [Fact]
    public void Table_CarriesExplicitRoles_OnEveryElement()
    {
        var cut = RenderFavorites(ListPagesHooksTests.SampleFavorites());
        cut.WaitForAssertion(() => Assert.Contains("Museum Island", cut.Markup));

        Assert.Equal("table", cut.Find("table.favorites-table").GetAttribute("role"));
        Assert.Equal(["rowgroup", "rowgroup"], cut.FindAll(".favorites-table > thead, .favorites-table > tbody").Select(group => group.GetAttribute("role")));
        Assert.All(cut.FindAll(".favorites-table tr"), row => Assert.Equal("row", row.GetAttribute("role")));
        Assert.Equal(4, cut.FindAll(".favorites-table tr").Count);

        var headers = cut.FindAll(".favorites-table thead th");
        Assert.Equal(5, headers.Count);
        Assert.All(headers, header => Assert.Equal("columnheader", header.GetAttribute("role")));

        var rowHeaders = cut.FindAll(".favorites-table tbody th");
        Assert.Equal(3, rowHeaders.Count);
        Assert.All(rowHeaders, header =>
        {
            Assert.Equal("row", header.GetAttribute("scope"));
            Assert.Equal("rowheader", header.GetAttribute("role"));
        });

        var cells = cut.FindAll(".favorites-table tbody td");
        Assert.Equal(12, cells.Count);
        Assert.All(cells, cell => Assert.Equal("cell", cell.GetAttribute("role")));
    }

    [Fact]
    public void CityAndCountryCells_CarryTheirCaption_AndAnEmptyValueRendersAnEmptyCell()
    {
        var cut = RenderFavorites(ListPagesHooksTests.SampleFavorites());
        cut.WaitForAssertion(() => Assert.Contains("Museum Island", cut.Markup));

        var rows = cut.FindAll(".favorites-table tbody tr");
        Assert.Equal(3, rows.Count);
        foreach (var row in rows)
        {
            var cells = row.QuerySelectorAll("td");
            Assert.Equal("City", cells[2].GetAttribute("data-label"));
            Assert.Equal("Country", cells[3].GetAttribute("data-label"));
            Assert.Null(cells[0].GetAttribute("data-label"));
            Assert.Null(cells[1].GetAttribute("data-label"));
        }

        // "Saved link" has no city or country, "No address" has no country: the cells exist and hold nothing, not even whitespace.
        var savedLink = rows[1].QuerySelectorAll("td");
        Assert.Equal(string.Empty, savedLink[2].InnerHtml);
        Assert.Equal(string.Empty, savedLink[3].InnerHtml);
        Assert.Equal(string.Empty, rows[2].QuerySelectorAll("td")[3].InnerHtml);
        Assert.Equal("Berlin", rows[0].QuerySelectorAll("td")[2].InnerHtml);
    }

    [Fact]
    public void EveryCheckbox_SitsInAFavoritesCheckLabel_KeepingItsNameAndTestId()
    {
        var favorites = ListPagesHooksTests.SampleFavorites();
        var cut = RenderFavorites(favorites);
        cut.WaitForAssertion(() => Assert.Contains("Museum Island", cut.Markup));

        var selectAll = cut.Find("#favorite-select-all");
        Assert.Equal("LABEL", selectAll.ParentElement!.TagName);
        Assert.Contains("favorites-check", selectAll.ParentElement.ClassList);
        Assert.Equal("Select all favorites", selectAll.GetAttribute("aria-label"));

        foreach (var favorite in favorites)
        {
            var box = cut.Find($"[data-testid='favorite-select-{favorite.FavoriteDestinationId}']");
            Assert.Equal("LABEL", box.ParentElement!.TagName);
            Assert.Contains("favorites-check", box.ParentElement.ClassList);
            Assert.Equal($"Select {favorite.Name}", box.GetAttribute("aria-label"));
            Assert.Single(box.ParentElement.Children);
        }

        Assert.Equal(4, cut.FindAll("label.favorites-check").Count);
    }

    [Fact]
    public void SelectAll_IsAVisibleAriaHiddenSpan_InsideTheHeaderLabel_AndTheHeaderTextsFollow()
    {
        var cut = RenderFavorites(ListPagesHooksTests.SampleFavorites());
        cut.WaitForAssertion(() => Assert.Contains("Museum Island", cut.Markup));

        var span = cut.Find("thead label.favorites-check > span.favorites-select-all-label");
        Assert.Equal("true", span.GetAttribute("aria-hidden"));
        Assert.Equal("Select all", span.TextContent);
        Assert.Equal("INPUT", span.PreviousElementSibling!.TagName);
        Assert.Single(cut.FindAll(".favorites-select-all-label"));

        Assert.Equal(
            ["Select all", "Name", "Address", "City", "Country"],
            cut.FindAll(".favorites-table thead th").Select(th => th.TextContent.Trim()));
    }

    [Fact]
    public void FocusableElements_StayInTheRecordedOrder()
    {
        var cut = RenderFavorites(ListPagesHooksTests.SampleFavorites());
        cut.WaitForAssertion(() => Assert.Contains("Museum Island", cut.Markup));

        Assert.Equal(ListPagesHooksTests.FavoritesFocusOrder, ListPagesHooksTests.FocusOrder(cut));
        Assert.Empty(cut.FindAll(".favorites-table [tabindex], .table-responsive[tabindex]"));
    }

    private static void AssertState(IElement state, string tone, string text, string? role)
    {
        Assert.Contains("tp-list-state", state.ClassList);
        Assert.Contains($"tp-list-state-{tone}", state.ClassList);
        Assert.Equal(role, state.GetAttribute("role"));
        Assert.Contains(text, state.TextContent);
        var icon = state.FirstElementChild!;
        Assert.Equal("svg", icon.LocalName);
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.Contains("d-print-none", icon.ClassList);
        Assert.Contains("flex-shrink-0", icon.ClassList);
    }

    [Fact]
    public void Loading_IsAListState_WithItsStatusRole()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<FavoriteDestinationDto>>();
        Services.AddSingleton<IFavoriteDestinationApiClient>(new ListOnlyClient(pending.Task));
        var cut = Render<FavoritesPage>();

        AssertState(cut.Find(".tp-list-state"), "info", "Loading favorites...", role: "status");
        Assert.Equal("Loading favorites...", cut.Find(".tp-list-state").TextContent.Trim());
    }

    [Fact]
    public void LoadFailure_IsAWarningListState_WithItsAlertRole()
    {
        Services.AddSingleton<IFavoriteDestinationApiClient>(new ListOnlyClient(Task.FromException<IReadOnlyList<FavoriteDestinationDto>>(new InvalidOperationException("Favorites unavailable."))));
        var cut = Render<FavoritesPage>();

        cut.WaitForAssertion(() =>
        {
            var state = cut.Find(".tp-list-state.tp-list-state-warning");
            AssertState(state, "warning", "Favorites unavailable.", role: "alert");
            Assert.Contains("alert-warning", state.ClassList);
        });
    }

    [Fact]
    public void FirstRunEmptyState_IsAStackedListState_KeepingItsHeadingCopyAndButton()
    {
        var cut = RenderFavorites();

        cut.WaitForAssertion(() =>
        {
            var state = cut.Find(".tp-list-state.tp-list-state-stack");
            Assert.Contains("tp-list-state", state.ClassList);
            var icon = state.FirstElementChild!;
            Assert.Equal("svg", icon.LocalName);
            Assert.Equal("true", icon.GetAttribute("aria-hidden"));
            Assert.Contains("d-print-none", icon.ClassList);
            Assert.Equal("No favorite destinations yet", state.QuerySelector("h2.h5")!.TextContent);
            Assert.Equal("Save a place you have researched and keep its details here.", state.QuerySelector("p.text-secondary")!.TextContent);
            Assert.Equal("Add your first favorite", state.QuerySelector("#favorite-add-empty.btn.btn-primary")!.TextContent.Trim());
        });
    }

    [Fact]
    public void NoMatch_IsAListState_WithItsStatusRole()
    {
        var cut = RenderFavoritesAt("/favorites?q=zzz");

        cut.WaitForAssertion(() => AssertState(cut.Find(".tp-list-state"), "info", "No favorites match your search.", role: "status"));
    }

    [Fact]
    public void ListWithFavorites_HasNoStateBlock_AndNoSaveNotice()
    {
        var cut = RenderFavorites(ListPagesHooksTests.SampleFavorites());
        cut.WaitForAssertion(() => Assert.Contains("Museum Island", cut.Markup));

        Assert.Empty(cut.FindAll("[data-testid='favorite-save-message']"));
        Assert.Empty(cut.FindAll(".tp-list-state"));
    }

    /// <summary>A client whose list call is the given task; the open-imports call returns nothing and every other call is unsupported.</summary>
    private sealed class ListOnlyClient(Task<IReadOnlyList<FavoriteDestinationDto>> list) : IFavoriteDestinationApiClient
    {
        public Task<IReadOnlyList<FavoriteDestinationDto>> GetAsync(string? search = null, CancellationToken ct = default) => list;

        public Task<IReadOnlyList<FavoriteDestinationImportJobDto>> GetOpenImportsAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<FavoriteDestinationImportJobDto>>([]);

        public Task<FavoriteDestinationMutationResult> CreateAsync(CreateFavoriteDestinationRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<FavoriteDestinationMutationResult> UpdateAsync(Guid id, UpdateFavoriteDestinationRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<int?> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<FavoriteDestinationImportResponse> ImportAsync(string fileName, Stream content, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<FavoriteDestinationImportJobDto?> GetImportAsync(Guid importId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<FavoriteDestinationImportCompletion> CompleteImportAsync(Guid importId, CompleteFavoriteDestinationImportRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> DiscardImportAsync(Guid importId, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
