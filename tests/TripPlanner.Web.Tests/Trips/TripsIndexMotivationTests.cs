using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Components.Shared;
using TripPlanner.Web.Components.Trips;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

public class TripsIndexMotivationTests : BunitContext
{
    private static TripSummary Trip(string name) =>
        new(Guid.NewGuid(), name, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6), DateTimeOffset.UtcNow, 0, TripAccessLevel.Owner, true);

    // US1 (FR-001/FR-002): enhanced travel-oriented header copy.
    [Fact]
    public void TripsIndex_RendersEnhancedTravelOrientedHeader()
    {
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient());

        var cut = Render<TripsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("Trips", cut.Find("header.entry-page-heading h1").TextContent);
            var breadcrumbs = cut.Find("nav[aria-label='Breadcrumb']");
            Assert.Equal(["Home", "Trips"],
                breadcrumbs.QuerySelectorAll(".breadcrumb-item").Select(item => item.TextContent.Trim()));
            Assert.Equal("/", breadcrumbs.QuerySelector("a")!.GetAttribute("href"));
            Assert.Equal("Trips", breadcrumbs.QuerySelector("[aria-current='page']")!.TextContent.Trim());
            Assert.Null(breadcrumbs.QuerySelector("[aria-current='page'] a"));
            Assert.Single(cut.FindAll("h1"));
            Assert.Equal("-1", cut.Find("h1").GetAttribute("tabindex"));
            Assert.Equal("trip", cut.FindComponent<EntryPageHeading>().Instance.Icon);
            Assert.NotNull(cut.Find(".entry-page-icon svg[aria-hidden='true']"));
            Assert.Contains("Browse trips you own and trips shared with you.", cut.Markup);
            Assert.Empty(cut.FindAll(".trips-filter-card a[href^='/trips/new']"));
            Assert.Contains("Owned", cut.Find("#trip-scope").TextContent);
            Assert.Contains("Shared", cut.Find("#trip-scope").TextContent);
            Assert.All(cut.FindAll(".trips-filter-card label"), label => Assert.Contains("visually-hidden", label.ClassList));
            Assert.Equal("Search trip name or description", cut.Find("#trip-search").GetAttribute("placeholder"));
            Assert.Equal(["From date", "To date"], cut.FindAll(".trips-filter-placeholder").Select(item => item.TextContent));
            Assert.All(cut.FindAll(".trips-filter-card input, .trips-filter-card select"), field =>
                Assert.False(string.IsNullOrWhiteSpace(field.GetAttribute("title"))));
            Assert.All(cut.FindAll(".trips-filter-card input"), field => Assert.Contains("form-control-sm", field.ClassList));
            Assert.Contains("form-select-sm", cut.Find("#trip-scope").ClassList);
            var apply = cut.Find("button[aria-label='Apply trip filters']");
            var clear = cut.Find("button[aria-label='Clear filters']");
            Assert.Equal("submit", apply.GetAttribute("type"));
            Assert.Equal("button", clear.GetAttribute("type"));
            foreach (var button in new[] { apply, clear })
            {
                Assert.Equal(button.GetAttribute("aria-label"), button.GetAttribute("title"));
                Assert.Equal(string.Empty, button.TextContent.Trim());
                Assert.NotNull(button.QuerySelector("svg[aria-hidden='true']"));
            }
            Assert.Contains(cut.FindComponents<ActionIcon>(), icon => icon.Instance.Name == "filter");
            Assert.NotNull(cut.Find("#trip-date-from"));
            Assert.NotNull(cut.Find("#trip-date-to"));
        });
    }

    // US2 (FR-003/FR-006/SC-002): zero-trip state shows facts and keeps the create action.
    [Fact]
    public void EmptyState_ShowsMotivationalFactsWithCreateAction()
    {
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient());

        var cut = Render<TripsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Travel planning tips", cut.Markup);
            Assert.Contains("Create your first trip", cut.Markup);
            foreach (var fact in MotivationalTravelFacts.All.Take(3))
            {
                Assert.Contains(fact.Title, cut.Markup);
            }
        });
    }

    // US2 (FR-007): facts appear as secondary content in a sparse list.
    [Fact]
    public void SparseState_ShowsFactsAsSecondaryContent()
    {
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient(new[] { Trip("Weekend away"), Trip("City break") }));

        var cut = Render<TripsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Weekend away", cut.Markup);
            Assert.Equal(["Home", "Trips"], cut.FindAll("nav[aria-label='Breadcrumb'] .breadcrumb-item")
                .Select(item => item.TextContent.Trim()));
            Assert.Contains("Travel planning tips", cut.Markup);
            Assert.NotNull(cut.Find("section.motivational-facts.motivational-facts-secondary"));
        });
    }

    // US2 (FR-007): a dense list hides the supporting facts.
    [Fact]
    public void DenseState_HidesMotivationalFacts()
    {
        var many = Enumerable.Range(0, 6).Select(i => Trip($"Trip {i}")).ToArray();
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient(many));

        var cut = Render<TripsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Trip 0", cut.Markup);
            Assert.DoesNotContain("Travel planning tips", cut.Markup);
        });
    }

    // US2 (FR-005/SC-003): curated facts are short and there are at least three.
    [Fact]
    public void CuratedFacts_AreShortAndSufficientlyNumerous()
    {
        Assert.True(MotivationalTravelFacts.All.Count >= 3);
        Assert.All(MotivationalTravelFacts.All, fact =>
        {
            Assert.False(string.IsNullOrWhiteSpace(fact.Title));
            Assert.False(string.IsNullOrWhiteSpace(fact.Body));
            Assert.True(fact.Body.Length < 140, $"Fact '{fact.Title}' body should be under 140 characters.");
        });
    }

    // US3 (FR-010): facts introduce no interactive controls or keyboard focus stops.
    [Fact]
    public void MotivationalFacts_AreNonInteractive()
    {
        Services.AddSingleton<ITripApiClient>(new StubTripApiClient());

        var cut = Render<TripsIndex>();

        cut.WaitForAssertion(() =>
        {
            var section = cut.Find("section.motivational-facts");
            Assert.Empty(section.QuerySelectorAll("a, button, input, select, textarea, [tabindex]"));
        });
    }
}
