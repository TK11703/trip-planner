using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Components.Timeline;
using TripPlanner.Web.Components.Trips;
using TripPlanner.Web.Features.Timezones;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Infrastructure;
using TripPlanner.Web.Tests.TripItems;
using Xunit;

namespace TripPlanner.Web.Tests.Trips;

public class TripDetailsTableViewTests : BunitContext
{
    private bool _servicesConfigured;

    [Theory]
    [InlineData(TripAccessLevel.Owner)]
    [InlineData(TripAccessLevel.Collaborator)]
    [InlineData(TripAccessLevel.Viewer)]
    public void OverviewPlacesTravelLegsAndSharingAtTopAndPreservesDashboardAndPermissions(TripAccessLevel access)
    {
        var cut = RenderDetails("timeline", tab: "overview",
            tripOverride: TripFixtures.Representative() with { IsOwner = access == TripAccessLevel.Owner, AccessLevel = access });
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-overview")));

        var overview = cut.Find(".trip-overview");
        var topRow = overview.FirstElementChild!;
        Assert.Contains("row", topRow.ClassList);
        Assert.Empty(cut.FindAll(".trip-about"));
        Assert.Contains("col-lg-8", topRow.Children[0].ClassList);
        Assert.NotNull(topRow.Children[0].QuerySelector(".trip-legs-card"));
        Assert.DoesNotContain("Created", topRow.TextContent, StringComparison.Ordinal);
        Assert.Contains("col-lg-4", topRow.Children[1].ClassList);
        Assert.Contains("Sharing", topRow.Children[1].TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Travel dates", topRow.TextContent, StringComparison.Ordinal);
        Assert.Null(topRow.NextElementSibling);
        var dashboard = topRow.Children[1].QuerySelector("[aria-label='Trip dashboard']")!;
        Assert.NotNull(dashboard);
        Assert.Equal(new[] { "Legs", "Travel Items", "Estimated total" },
            dashboard.QuerySelectorAll("h2").Select(heading => heading.TextContent.Trim()));
        Assert.Contains("Travel Items", topRow.Children[1].TextContent, StringComparison.Ordinal);
        if (access == TripAccessLevel.Viewer)
        {
            Assert.Empty(cut.FindAll(".trip-leg-list h3 a"));
            return;
        }
        foreach (var leg in TripFixtures.Representative().Legs)
        {
            var link = cut.Find($".trip-leg-list h3 a[href*='/legs/{leg.TripLegId}/edit']");
            var href = link.GetAttribute("href");
            Assert.Equal($"Edit travel leg: {link.TextContent}", link.GetAttribute("title"));
            Assert.Equal($"Edit leg {link.TextContent}", link.GetAttribute("aria-label"));
            Assert.Contains("view%3Dtimeline", href, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("tab%3Doverview", href, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void OverviewEndsRightColumnWithPlanningTipLinkingToDetails()
    {
        var cut = RenderDetails("timeline", new DateOnly(2026, 7, 16), tab: "overview");
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-overview")));

        var tip = cut.Find("#trip-details-tip.card.modern-card");
        var rightColumn = tip.ParentElement!;
        Assert.Contains("col-lg-4", rightColumn.ClassList);
        Assert.Equal(tip.Id, rightColumn.LastElementChild!.Id);
        Assert.Equal("Trip dashboard", tip.PreviousElementSibling!.GetAttribute("aria-label"));
        Assert.NotNull(tip.QuerySelector(".card-body.planning-tip"));
        var badge = tip.QuerySelector(".planning-tip-badge")!;
        Assert.Equal("true", badge.GetAttribute("aria-hidden"));
        Assert.Equal("🗂️", badge.TextContent);
        Assert.Equal("There's more to explore", tip.QuerySelector("h2")!.TextContent);
        Assert.Equal("See more information about this trip in the Details tab.", tip.QuerySelector("p")!.TextContent);
        var link = tip.QuerySelector("a")!;
        var detailsTab = cut.FindAll("[aria-label='Trip sections'] a").Single(a => a.TextContent == "Details");
        Assert.Equal(detailsTab.GetAttribute("href"), link.GetAttribute("href"));
        Assert.Contains("view=timeline", link.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("date=2026-07-16", link.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("tab=details", link.GetAttribute("href"), StringComparison.Ordinal);
    }

    [Fact]
    public void OverviewDashboardUsesLargeIconsAndSharingKeepsSmallHeaderIcon()
    {
        var cut = RenderDetails(view: null);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-overview")));

        foreach (var title in new[] { "Legs", "Travel Items" })
        {
            var heading = Assert.Single(cut.FindAll(".trip-overview h2"),
                element => element.TextContent.Trim() == title);
            Assert.Null(heading.QuerySelector("svg"));
            var widget = heading.Closest(".trip-icon-widget");
            Assert.NotNull(widget);
            var icon = widget.QuerySelector(":scope > .trip-widget-icon > svg");
            Assert.NotNull(icon);
            Assert.NotEmpty(icon.Children);
            Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        }
        var sharing = Assert.Single(cut.FindAll(".trip-overview h2"),
            element => element.TextContent.Trim() == "Sharing");
        Assert.NotNull(sharing.QuerySelector("svg"));
        Assert.Null(sharing.Closest(".trip-icon-widget"));
        Assert.Empty(sharing.ParentElement!.QuerySelectorAll("a, button"));
        Assert.DoesNotContain("Select Manage", cut.Find(".trip-overview").TextContent, StringComparison.Ordinal);
        Assert.NotNull(cut.Find(".entry-page-actions [aria-label='Share trip']"));
        Assert.DoesNotContain("People with access", cut.Find(".trip-overview").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void OverviewLegsUseAccessibleModeIconsInsteadOfTextBadges()
    {
        var cut = RenderDetails(view: null);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-leg-list")));

        var legs = cut.FindAll(".trip-leg-list li");
        Assert.Equal(3, legs.Count);
        Assert.Equal(new[] { "Car", "Stay", "Flight" },
            legs.Select(leg => leg.QuerySelector(".trip-leg-mode")!.GetAttribute("aria-label")));
        foreach (var leg in legs)
        {
            var icon = leg.QuerySelector(".trip-leg-mode")!;
            Assert.Equal(leg.Id, icon.ParentElement!.Id);
            Assert.Equal("img", icon.GetAttribute("role"));
            Assert.Equal(icon.GetAttribute("aria-label"), icon.GetAttribute("title"));
            Assert.NotNull(icon.QuerySelector("svg"));
            Assert.True(string.IsNullOrWhiteSpace(icon.TextContent));
            Assert.Null(leg.QuerySelector(".badge"));
            Assert.Contains("mb-1", leg.QuerySelector("h3")!.Closest(".trip-leg-heading")!.ClassList);
        }
    }

    [Fact]
    public void OverviewLegTimelineUsesIconAvatarsAndRetainsEachLegsInformation()
    {
        var trip = TripFixtures.Representative();
        var cut = RenderDetails(view: null, tripOverride: trip);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-leg-list")));

        var list = cut.Find("ol.trip-leg-list[role='list']");
        Assert.NotNull(list.Closest(".trip-legs-card > .card-body"));
        var card = cut.Find("section.trip-legs-card.card");
        var header = card.QuerySelector(":scope > .card-header")!;
        Assert.Equal("Travel Legs", header.QuerySelector("h2")!.TextContent);
        Assert.Contains("justify-content-between", header.ClassList);
        Assert.NotNull(header.QuerySelector("[aria-label='Add leg']"));
        Assert.Empty(card.QuerySelectorAll(".card .card"));
        var expected = TripPrintFormatting.BuildItineraryTable(trip).Legs;
        Assert.Equal(expected.Select(leg => $"leg-{leg.TripLegId}"),
            list.Children.Select(entry => entry.Id));
        Assert.Empty(list.QuerySelectorAll(".card, .card-body"));
        foreach (var leg in expected)
        {
            var entry = cut.Find($"#leg-{leg.TripLegId}.trip-leg-entry");
            Assert.Empty(entry.QuerySelectorAll(".trip-leg-marker"));
            Assert.NotNull(entry.QuerySelector(":scope > .trip-leg-mode[role='img']"));
            var content = entry.QuerySelector(":scope > .trip-leg-content")!;
            Assert.Null(content.QuerySelector(".trip-leg-mode"));
            Assert.Equal(leg.Title, content.QuerySelector("h3")!.TextContent.Trim());
            Assert.Equal($"{leg.StartText} \u2013 {leg.EndText}", content.QuerySelector(".trip-leg-dates")!.TextContent);
            Assert.Equal(!string.IsNullOrWhiteSpace(leg.RouteText), content.QuerySelector("p.fw-semibold") is not null);
            if (!string.IsNullOrWhiteSpace(leg.RouteText))
                Assert.Equal(leg.RouteText, content.QuerySelector("p.fw-semibold")!.TextContent);
        }
    }

    [Fact]
    public void StayLegSummaryCountsOnlyItsItemsAndSumsTheirEstimatedCosts()
    {
        var trip = TripFixtures.Representative();
        var template = trip.TrackedItems[0];
        trip = trip with
        {
            TrackedItems =
            [
                template with { TrackedItemId = Guid.NewGuid(), TripLegId = TripFixtures.EmptyLegId, EstimatedCost = 12.50m },
                template with { TrackedItemId = Guid.NewGuid(), TripLegId = TripFixtures.EmptyLegId, EstimatedCost = 7.75m },
                template with { TrackedItemId = Guid.NewGuid(), TripLegId = TripFixtures.EmptyLegId, EstimatedCost = null },
                template with { TrackedItemId = Guid.NewGuid(), TripLegId = TripFixtures.ArrivalLegId, EstimatedCost = 999m },
                template with { TrackedItemId = Guid.NewGuid(), TripLegId = null, EstimatedCost = 999m },
                template with { TrackedItemId = Guid.NewGuid(), TripLegId = Guid.NewGuid(), EstimatedCost = 999m }
            ]
        };
        var cut = RenderDetails(view: null, tripOverride: trip);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-leg-summary")));

        var summary = cut.Find($"#leg-{TripFixtures.EmptyLegId} .trip-leg-summary");
        Assert.Equal(new[] { "Itinerary Items: 3", "Estimated Cost: $20.25" },
            summary.Children.Select(span => span.TextContent.Trim()));
        Assert.Empty(cut.FindAll($"#leg-{TripFixtures.ArrivalLegId} .trip-leg-summary, #leg-{TripFixtures.DepartureLegId} .trip-leg-summary"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StayLegWithoutPricedItemsShowsZeroEstimatedCost(bool hasUnpricedItem)
    {
        var trip = TripFixtures.WithStayLeg();
        if (hasUnpricedItem)
        {
            trip = trip with
            {
                TrackedItems = [TripFixtures.Representative().TrackedItems[0] with { TripLegId = trip.Legs[0].TripLegId, EstimatedCost = null }]
            };
        }
        var cut = RenderDetails(view: null, tripOverride: trip);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-leg-summary")));

        Assert.Equal(new[] { $"Itinerary Items: {(hasUnpricedItem ? 1 : 0)}", "Estimated Cost: $0.00" },
            cut.Find(".trip-leg-summary").Children.Select(span => span.TextContent.Trim()));
    }

    [Theory]
    [InlineData(null, "Stay")]
    [InlineData("car", "Car")]
    [InlineData("flight", "Flight")]
    [InlineData("train", "Train")]
    [InlineData("bus", "Bus")]
    [InlineData("boat", "Boat")]
    public void OverviewTimelineShowsTheCorrectModeInTheLeftIcon(string? mode, string label)
    {
        var trip = mode is null ? TripFixtures.WithStayLeg() : TripFixtures.WithTravelLeg(mode);
        var cut = RenderDetails(view: null, tripOverride: trip);
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".trip-leg-entry")));

        var entry = cut.Find(".trip-leg-entry");
        var icon = entry.QuerySelector(":scope > .trip-leg-mode")!;
        Assert.Equal(label, icon.GetAttribute("aria-label"));
        Assert.Equal(label, icon.GetAttribute("title"));
        var expected = Render<TripPlanner.Web.Components.Shared.ActionIcon>(
            parameters => parameters.Add(component => component.Name, mode ?? "map-pin"));
        Assert.Equal(expected.Find("svg").InnerHtml, icon.QuerySelector("svg")!.InnerHtml);
        Assert.Equal("trip-leg-mode", entry.FirstElementChild!.ClassName);
        Assert.NotNull(entry.QuerySelector(":scope > .trip-leg-content h3"));
        Assert.NotNull(entry.QuerySelector(":scope > .trip-leg-content .trip-leg-dates"));
    }

    [Fact]
    public void OverviewShowsSharedPeopleAndTripSpecificEstimatedTotal()
    {
        var trip = TripFixtures.Representative() with
        {
            EstimatedCostTotal = 420m,
            SharedPeople =
            [
                new("owner", "Trip owner", "owner@example.test", TripAccessLevel.Owner, DateTimeOffset.UtcNow),
                new("collaborator", "Travel companion", "companion@example.test", TripAccessLevel.Collaborator, DateTimeOffset.UtcNow),
                new("viewer", null, "viewer@example.test", TripAccessLevel.Viewer, DateTimeOffset.UtcNow)
            ]
        };
        var cut = RenderDetails(view: null, tripOverride: trip);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-overview")));
        Assert.Contains("420", cut.Find("[aria-label='Trip dashboard']").TextContent, StringComparison.Ordinal);
        var members = cut.FindAll(".trip-overview .list-group-item");
        Assert.Equal(3, members.Count);
        Assert.Contains("Travel companion", members[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("Collaborator", members[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("viewer@example.test", members[2].TextContent, StringComparison.Ordinal);
        Assert.Contains("Viewer", members[2].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void PlainTripUrlOpensOverviewWithTitleDatesAndTripDashboard()
    {
        var cut = RenderDetails(view: null);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-overview")));

        var header = cut.Find("header");
        Assert.Equal("Japan 2026", header.QuerySelector("h1")!.TextContent);
        var trip = TripFixtures.Representative();
        Assert.Equal(trip.Description,
            cut.Find("header + .entry-page-tools .entry-page-subtitle").TextContent);
        Assert.DoesNotContain("Travel dates", cut.Find(".trip-overview").TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Cherry blossoms", cut.Find(".trip-overview").TextContent, StringComparison.Ordinal);
        Assert.NotNull(cut.Find("[aria-label='Trip dashboard']"));
        Assert.Equal(new[] { "Arrival", "Free day", "Departure" },
            cut.FindAll(".trip-leg-list h3").Select(heading => heading.TextContent.Trim()));
        Assert.Contains("Sharing", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll(".trip-overview .alert-warning"));
        Assert.DoesNotContain("Review unassigned items", cut.Find(".trip-overview").TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("[aria-label='Itinerary view'], table, .ttl-scroll"));
        Assert.Contains("tab%3Doverview", cut.Find("[aria-label='Add leg']").GetAttribute("href"), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("page", cut.Find("[aria-label='Trip sections'] a").GetAttribute("aria-current"));
    }

    [Theory]
    [InlineData("overview")]
    [InlineData("details")]
    [InlineData("map")]
    public void DescriptionAndTravelDatesAppearAboveTabsWithActionsInSecondCardColumn(string tab)
    {
        var trip = TripFixtures.Representative();
        var cut = RenderDetails(tab: tab, tripOverride: trip);
        cut.WaitForAssertion(() => Assert.Equal(trip.Description,
            cut.Find("header + .entry-page-tools .entry-page-subtitle").TextContent));
        var description = cut.Find(".entry-page-subtitle");
        Assert.Null(description.Closest(".card"));
        var card = cut.Find(".trip-summary-card.card");
        Assert.Equal(card.OuterHtml, description.ParentElement!.NextElementSibling!.OuterHtml);
        var row = cut.Find(".trip-summary-card > .card-body > .row");
        Assert.Equal(2, row.Children.Length);
        Assert.Equal($"Traveling from {trip.StartDate:MMM d, yyyy} to {trip.EndDate:MMM d, yyyy}",
            row.Children[0].QuerySelector(".trip-travel-dates")!.TextContent);
        Assert.NotNull(row.Children[1].QuerySelector(".trip-header-actions"));
        Assert.Contains("col-12", row.Children[0].ClassList);
        Assert.Contains("col-12", row.Children[1].ClassList);
        Assert.Contains("col-md-auto", row.Children[1].ClassList);
        Assert.Equal("Trip sections", card.NextElementSibling!.GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll(".trip-about"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void OverviewShowsMissingDescriptionAndEmptyLegGuidance(string? description)
    {
        var cut = RenderDetails(view: null, tripOverride: TripFixtures.Empty() with { Description = description });
        cut.WaitForAssertion(() => Assert.Contains("A description was not provided.", cut.Markup, StringComparison.Ordinal));
        Assert.Contains("No trip legs yet.", cut.Markup, StringComparison.Ordinal);
        Assert.NotNull(cut.Find(".trip-legs-card > .card-body > p"));
        Assert.Empty(cut.FindAll(".trip-legs-card .card"));
        Assert.NotNull(cut.Find("[aria-label='Add leg']"));
    }

    [Theory]
    [InlineData(TripAccessLevel.Viewer, false)]
    [InlineData(TripAccessLevel.Collaborator, true)]
    public void OverviewPreservesSharedTripPermissions(TripAccessLevel access, bool canEdit)
    {
        var cut = RenderDetails(view: null, tripOverride: TripFixtures.Representative() with { IsOwner = false, AccessLevel = access });
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-overview")));
        Assert.Equal(canEdit, cut.FindAll("[aria-label='Add leg']").Count == 1);
        Assert.Equal(canEdit, cut.FindAll(".entry-page-actions [aria-label='Edit trip']").Count == 1);
        Assert.Empty(cut.FindAll(".entry-page-actions button"));
        Assert.Empty(cut.FindAll(".entry-page-actions [aria-label='Print trip'], .entry-page-actions [aria-label='Share trip']"));
    }

    [Fact]
    public void ExplicitOverviewKeepsSelectedFormatButHidesFormatToggle()
    {
        var cut = RenderDetails("timeline", new DateOnly(2026, 7, 16), tab: "overview");
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-overview")));
        Assert.Empty(cut.FindAll("[aria-label='Itinerary view']"));
        var detailsLink = cut.FindAll("[aria-label='Trip sections'] a").Single(a => a.TextContent == "Details");
        Assert.Contains("view=timeline", detailsLink.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("date=2026-07-16", detailsLink.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("tab=details", detailsLink.GetAttribute("href"), StringComparison.Ordinal);
    }

    [Fact]
    public void ExplicitDetailsOpensGroupedTablesWithoutOverviewContent()
    {
        var cut = RenderDetails(view: null, tab: "details");
        cut.WaitForAssertion(() => Assert.Equal(3, cut.FindAll("table.tp-itinerary-table").Count));
        Assert.Empty(cut.FindAll(".trip-overview"));
        Assert.Empty(cut.FindAll("#trip-details-tip"));
        Assert.NotNull(cut.Find("[aria-label='Trip details'] [aria-label='Itinerary view']"));
        Assert.All(cut.FindAll("table"), table => Assert.Equal(6, table.QuerySelectorAll("col").Length));
    }

    [Fact]
    public void TableAndTimelineAreStableDirectEntryLinks()
    {
        var table = RenderDetails();
        table.WaitForAssertion(() => Assert.NotEmpty(table.FindAll("table.tp-itinerary-table")));
        var timelineHref = ViewLink(table, "Timeline").GetAttribute("href");
        Assert.Contains("view=timeline", timelineHref, StringComparison.Ordinal);

        var timeline = RenderDetails("timeline", new DateOnly(2026, 7, 16));
        timeline.WaitForAssertion(() => Assert.Single(timeline.FindComponents<TripTimeline>()));
        Assert.DoesNotContain("table.tp-itinerary-table", timeline.Markup, StringComparison.Ordinal);
        Assert.Contains("view=table", ViewLink(timeline, "Table").GetAttribute("href"), StringComparison.Ordinal);
    }

    [Fact]
    public void BreadcrumbLinksToHomeAndTripsAndMarksTripCurrent()
    {
        var cut = RenderDetails();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".breadcrumb .breadcrumb-item")));

        var crumbs = cut.FindAll(".breadcrumb .breadcrumb-item");
        Assert.Equal(3, crumbs.Count);
        Assert.Equal("/", crumbs[0].QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal("/trips", crumbs[1].QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal("page", crumbs[2].GetAttribute("aria-current"));
    }

    [Fact]
    public void TripActionsUseHrefLinksWhileDeleteRemainsAnOverlay()
    {
        var cut = RenderDetails();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".entry-page-actions .btn")));
        var actions = cut.Find(".entry-page-actions");
        Assert.Equal(new[] { "Edit trip", "Delete trip", "Print trip", "Share trip" },
            actions.QuerySelectorAll(".btn").Select(button => button.GetAttribute("aria-label")));
        Assert.All(actions.QuerySelectorAll(".btn"), button =>
        {
            Assert.Contains("btn-sm", button.ClassList);
            Assert.Equal(button.GetAttribute("aria-label"), button.GetAttribute("title"));
            Assert.Equal(string.Empty, button.TextContent.Trim());
            Assert.NotNull(button.QuerySelector("svg[aria-hidden='true']"));
        });
        Assert.Contains("/edit?returnUrl=", actions.QuerySelector("a.btn")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("/share?returnUrl=", actions.QuerySelector("a.btn-outline-primary")!.GetAttribute("href"), StringComparison.Ordinal);

        Assert.Empty(cut.FindAll("[aria-label='View all trip locations on a map']"));

        cut.Find(".entry-page-actions [aria-label='Delete trip']").Click();
        Assert.Contains("Delete trip", cut.Find(".modal-title").TextContent);
    }

    [Fact]
    public void HeaderActionSizesMatchTripsIndexFilterButtonsAtBothBreakpoints()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "TripPlanner.Web")))
        {
            root = root.Parent;
        }
        Assert.NotNull(root);
        var pages = Path.Combine(root.FullName, "src", "TripPlanner.Web", "Components", "Pages", "Trips");
        var detailsCss = File.ReadAllText(Path.Combine(pages, "TripDetails.razor.css"));
        var indexCss = File.ReadAllText(Path.Combine(pages, "TripsIndex.razor.css"));
        var detailsRules = System.Text.RegularExpressions.Regex.Matches(detailsCss, @"\.trip-header-actions \.btn\s*\{([^}]+)\}");
        var filterRules = System.Text.RegularExpressions.Regex.Matches(indexCss, @"\.trips-filter-action\s*\{([^}]+)\}");
        Assert.Equal(2, detailsRules.Count);
        Assert.Equal(2, filterRules.Count);
        for (var i = 0; i < detailsRules.Count; i++)
        {
            foreach (var dimension in new[] { "width", "height" })
            {
                var pattern = $@"\b{dimension}:\s*([^;]+);";
                Assert.Equal(
                    System.Text.RegularExpressions.Regex.Match(filterRules[i].Groups[1].Value, pattern).Groups[1].Value,
                    System.Text.RegularExpressions.Regex.Match(detailsRules[i].Groups[1].Value, pattern).Groups[1].Value);
            }
        }
        Assert.Contains("@media (max-width: 767.98px)", detailsCss);
        Assert.DoesNotContain("min-width:", detailsRules[0].Value);
        Assert.DoesNotContain("min-height:", detailsRules[0].Value);
    }

    [Theory]
    [InlineData(TripAccessLevel.Owner)]
    [InlineData(TripAccessLevel.Collaborator)]
    [InlineData(TripAccessLevel.Viewer)]
    public void MapLoadsOnlyOnFirstActivationAndRefreshFetchesFreshData(TripAccessLevel access)
    {
        var trip = TripFixtures.Representative() with
        {
            IsOwner = access == TripAccessLevel.Owner,
            AccessLevel = access
        };
        var cut = RenderDetails(view: null, tripOverride: trip);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".trip-overview")));
        var api = Assert.IsType<StubTripApiClient>(Services.GetRequiredService<ITripApiClient>());
        Assert.Equal(0, api.MapRequestCount);
        Assert.Empty(cut.FindComponents<TripMap>());
        Assert.Equal(new[] { "Overview", "Details", "Map" },
            cut.FindAll("[aria-label='Trip sections'] a").Select(a => a.TextContent));

        NavigateToTab(cut, "Details");
        Assert.Equal(0, api.MapRequestCount);
        NavigateToTab(cut, "Map");
        cut.WaitForAssertion(() => Assert.Equal(1, api.MapRequestCount));
        Assert.Single(cut.FindComponents<TripMap>());
        Assert.Empty(cut.FindAll(".trip-overview, [aria-label='Trip details'], .modal, .modal-backdrop"));
        Assert.Equal("Map", cut.Find("[aria-label='Trip sections'] [aria-current='page']").TextContent);
        Assert.Contains("couldn't place", cut.Find("[aria-label='Trip map']").TextContent, StringComparison.Ordinal);

        NavigateToTab(cut, "Overview");
        var originalMap = cut.FindComponent<TripMap>().Instance;
        cut.WaitForAssertion(() => Assert.True(cut.Find("[aria-label='Trip map']").HasAttribute("hidden")));
        Assert.Equal(1, api.MapRequestCount);
        api.MapResponse = new TripMapResponse([
            new TripMapLocation(TripFixtures.WalkItemId, "Walk", "Paris", 48.86, 2.34)
        ]);
        NavigateToTab(cut, "Map");
        cut.WaitForAssertion(() => Assert.False(cut.Find("[aria-label='Trip map']").HasAttribute("hidden")));
        Assert.Same(originalMap, cut.FindComponent<TripMap>().Instance);
        Assert.Equal(1, api.MapRequestCount);
        Assert.Empty(cut.FindAll(".tp-map-canvas"));

        cut.Find("[aria-label='Refresh map']").Click();
        cut.WaitForAssertion(() => Assert.Equal(2, api.MapRequestCount));
        Assert.Single(cut.FindAll(".tp-map-canvas"));
    }

    [Fact]
    public void SwitchingTabsPreservesMapCanvasAndDoesNotInitializeItAgain()
    {
        var module = JSInterop.SetupModule("./js/tripMap.js");
        module.Mode = JSRuntimeMode.Loose;
        module.Setup<string>("init", _ => true).SetResult("retained-map");
        var cut = RenderDetails(view: null);
        var api = Assert.IsType<StubTripApiClient>(Services.GetRequiredService<ITripApiClient>());
        api.MapResponse = new TripMapResponse([
            new TripMapLocation(TripFixtures.WalkItemId, "Walk", "Paris", 48.86, 2.34)
        ]);
        NavigateToTab(cut, "Map");
        cut.WaitForAssertion(() => Assert.Single(module.Invocations["init"]));
        var map = cut.FindComponent<TripMap>().Instance;

        foreach (var tab in Enumerable.Repeat(new[] { "Overview", "Details" }, 5).SelectMany(tabs => tabs))
        {
            NavigateToTab(cut, tab);
            Assert.True(cut.Find("[aria-label='Trip map']").HasAttribute("hidden"));
            NavigateToTab(cut, "Map");
            Assert.Same(map, cut.FindComponent<TripMap>().Instance);
        }

        Assert.Empty(module.Invocations["resize"]);
        Assert.Empty(cut.FindAll("[role='alert'].alert-danger"));
        Assert.Single(module.Invocations["init"]);
        Assert.Empty(module.Invocations["dispose"]);
        Assert.Equal(1, api.MapRequestCount);
    }

    [Fact]
    public void MapDeepLinkOverridesItineraryHintsAndPreservesReturnContext()
    {
        var cut = RenderDetails("timeline", new DateOnly(2026, 7, 16), tab: "map");
        cut.WaitForAssertion(() => Assert.Single(cut.FindComponents<TripMap>()));
        Assert.Empty(cut.FindComponents<TripTimeline>());
        Assert.Empty(cut.FindAll(".trip-overview"));
        var map = cut.FindComponent<TripMap>();
        Assert.Contains("view=timeline", map.Instance.ReturnUrl, StringComparison.Ordinal);
        Assert.Contains("date=2026-07-16", map.Instance.ReturnUrl, StringComparison.Ordinal);
        Assert.Contains("tab=map", map.Instance.ReturnUrl, StringComparison.Ordinal);
        Assert.Contains("tab%3Dmap", cut.Find(".entry-page-actions [aria-label='Edit trip']").GetAttribute("href"), StringComparison.OrdinalIgnoreCase);
    }

    private void NavigateToTab(IRenderedComponent<TripDetails> cut, string label)
    {
        var href = cut.FindAll("[aria-label='Trip sections'] a").Single(a => a.TextContent == label).GetAttribute("href")!;
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo(href);
    }

    [Fact]
    public void AddActionsAndTableEditActionsAreRealEntryLinks()
    {
        var cut = RenderDetails();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("table.tp-itinerary-table")));

        var addLeg = cut.Find(".card-header [aria-label='Add leg']");
        var addItem = cut.Find(".card-header [aria-label='Add item']");
        Assert.StartsWith("/trips/", addLeg.GetAttribute("href"));
        Assert.Contains("/legs/new", addLeg.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("/items/new", addItem.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("returnUrl=", addItem.GetAttribute("href"), StringComparison.Ordinal);

        var editLeg = cut.Find("[aria-label='Edit leg Arrival']");
        Assert.Contains($"/legs/{TripFixtures.ArrivalLegId:D}/edit", editLeg.GetAttribute("href"), StringComparison.Ordinal);
        var editItem = cut.Find("[aria-label='Edit item Walk']");
        Assert.Contains($"/items/{TripFixtures.WalkItemId:D}/edit", editItem.GetAttribute("href"), StringComparison.Ordinal);
        var addToLeg = cut.Find("[aria-label='Add item to Arrival']");
        Assert.Contains($"legId={TripFixtures.ArrivalLegId:D}", addToLeg.GetAttribute("href"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TimelineEntryLinksCarryDateAndStableTargets()
    {
        var date = new DateOnly(2026, 7, 16);
        var cut = RenderDetails("timeline", date);
        cut.WaitForAssertion(() => Assert.Single(cut.FindComponents<TripTimeline>()));

        Assert.Contains("view=table", ViewLink(cut, "Table").GetAttribute("href"), StringComparison.Ordinal);
        var addLeg = cut.Find(".card-header [aria-label='Add leg']");
        var addItem = cut.Find(".card-header [aria-label='Add item']");
        Assert.Contains("date%3D2026-07-16", addLeg.GetAttribute("href"), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("date%3D2026-07-16", addItem.GetAttribute("href"), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("returnUrl=", addLeg.GetAttribute("href"), StringComparison.Ordinal);
    }

    [Fact]
    public void UnassignedWarningRemainsAboveTheItineraryInBothViews()
    {
        foreach (var view in new[] { "table", "timeline" })
        {
            var cut = RenderDetails(view);
            cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".alert-warning")));
            var warning = cut.Find(".alert-warning");
            Assert.Equal("alert", warning.GetAttribute("role"));
            Assert.Equal("Immediate Action Needed!", warning.QuerySelector(".alert-heading")!.TextContent.Trim());
            Assert.Contains("2 items are not related to a trip leg.", warning.TextContent, StringComparison.Ordinal);
            Assert.Contains("card", warning.NextElementSibling!.ClassList);
        }
    }

    private static AngleSharp.Dom.IElement ViewLink(IRenderedComponent<TripDetails> cut, string label) =>
        cut.FindAll("[aria-label='Itinerary view'] a").Single(anchor => anchor.TextContent.Trim() == label);

    private IRenderedComponent<TripDetails> RenderDetails(string? view = "table", DateOnly? date = null, string? tab = null,
        TripDetail? tripOverride = null)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var trip = tripOverride ?? TripFixtures.Representative();
        var api = new StubTripApiClient();
        api.Details[trip.TripId] = trip;
        if (!_servicesConfigured)
        {
            Services.AddSingleton<TripPlanner.Web.Features.Trips.ITripApiClient>(api);
            Services.AddSingleton<ITimezoneOptionsProvider>(new TimezoneOptionsProvider());
            Services.AddSingleton<TripPlanner.Web.Features.Maps.IMapPreferenceProvider>(new StubMapPreferenceProvider());
            _servicesConfigured = true;
        }
        var query = new List<string>();
        if (view is not null) query.Add($"view={Uri.EscapeDataString(view)}");
        if (date is { } day) query.Add($"date={day:yyyy-MM-dd}");
        if (tab is not null) query.Add($"tab={tab}");
        var suffix = query.Count == 0 ? string.Empty : $"?{string.Join('&', query)}";
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>()
            .NavigateTo($"/trips/{trip.TripId:D}{suffix}");
        return Render<TripDetails>(parameters => parameters.Add(component => component.TripId, trip.TripId));
    }
}
