using TripPlanner.Database.Dashboard;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.Trips;
using Xunit;

namespace TripPlanner.Database.Tests.Dashboard;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "xUnit disposes the seed through IAsyncLifetime.")]
public sealed class DashboardReadRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2027, 6, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly PostgresFixture _fixture;
    private readonly DashboardSeed _seed;
    private readonly DashboardReadRepository _repo;

    public DashboardReadRepositoryTests(PostgresFixture fixture)
    {
        _fixture = fixture;
        _seed = new DashboardSeed(fixture.ConnectionString);
        _repo = new DashboardReadRepository(new StubConnectionFactory(fixture.ConnectionString), new SqlFileProvider());
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _seed.DisposeAsync();

    private static string NewUser(string prefix = "dash") => $"{prefix}-{Guid.NewGuid():N}";
    private static string NewEmail() => $"traveler-{Guid.NewGuid():N}@example.test";

    private Task<Guid> NewTripAsync(string owner, string name = "Trip", string start = "2027-06-08", string end = "2027-06-14")
        => _seed.AddTripAsync(owner, name, DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture), DateOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture));

    private async Task<DashboardTripFact> FactAsync(string user, Guid tripId, string? email = null)
    {
        var facts = await _repo.GetFactsAsync(user, email, Now, default);
        return Assert.Single(facts.Trips, t => t.TripId == tripId);
    }

    // Group 1: access and counts (US2).

    [Fact]
    public async Task Owner_Collaborator_Viewer_AndStranger_SeeTheRightTrips()
    {
        var owner = NewUser("owner");
        var collaborator = NewUser("collab");
        var viewer = NewUser("viewer");
        var stranger = NewUser("stranger");
        var trip = await NewTripAsync(owner);
        await _seed.ShareAsync(trip, owner, collaborator, "collaborator");
        await _seed.ShareAsync(trip, owner, viewer, "viewer");

        Assert.Equal("owner", (await FactAsync(owner, trip)).AccessLevel);
        Assert.Equal("collaborator", (await FactAsync(collaborator, trip)).AccessLevel);
        Assert.Equal("viewer", (await FactAsync(viewer, trip)).AccessLevel);
        Assert.Empty((await _repo.GetFactsAsync(stranger, null, Now, default)).Trips);
    }

    [Fact]
    public async Task EmailMatchedShare_IsCaseInsensitive_AndNeedsTheEmailClaim()
    {
        var owner = NewUser("owner");
        var caller = NewUser("caller");
        var email = NewEmail();
        var trip = await NewTripAsync(owner);
        await _seed.ShareAsync(trip, owner, NewUser("external"), "viewer", memberEmail: email.ToUpperInvariant());

        var withEmail = await _repo.GetFactsAsync(caller, email, Now, default);
        var withoutEmail = await _repo.GetFactsAsync(caller, null, Now, default);

        Assert.Equal("viewer", Assert.Single(withEmail.Trips).AccessLevel);
        Assert.Empty(withoutEmail.Trips);
    }

    [Fact]
    public async Task ATripOwnedAndSharedToItsOwner_AppearsOnce_AsOwner()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        await _seed.ShareAsync(trip, owner, owner, "viewer");

        var facts = await _repo.GetFactsAsync(owner, null, Now, default);

        var fact = Assert.Single(facts.Trips);
        Assert.Equal("owner", fact.AccessLevel);
    }

    [Fact]
    public async Task TwoMatchingShareRows_AppearOnce_WithTheStrongestAccess()
    {
        var owner = NewUser("owner");
        var caller = NewUser("caller");
        var email = NewEmail();
        var trip = await NewTripAsync(owner);
        await _seed.ShareAsync(trip, owner, caller, "viewer");
        await _seed.ShareAsync(trip, owner, NewUser("external"), "collaborator", memberEmail: email);

        var facts = await _repo.GetFactsAsync(caller, email, Now, default);

        Assert.Equal("collaborator", Assert.Single(facts.Trips).AccessLevel);
    }

    [Fact]
    public async Task ItemCount_EqualsTheTripsListItemCount()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        var stay = await _seed.AddLegAsync(owner, trip, "stay", Now.AddDays(-1), Now.AddDays(3));
        await _seed.AddLegAsync(owner, trip, "travel", Now.AddDays(1), Now.AddDays(2), mode: "train");
        await _seed.AddItemAsync(owner, trip, Now.AddHours(2), legId: stay);
        await _seed.AddItemAsync(owner, trip, Now.AddHours(3));
        await _seed.AddItemAsync(owner, trip, Now.AddHours(4), type: "reservation");

        var fact = await FactAsync(owner, trip);
        var list = await new TripReadRepository(new StubConnectionFactory(_fixture.ConnectionString), new SqlFileProvider())
            .GetPageAsync(owner, null, 1, 12, default);

        Assert.Equal(5, fact.ItemCount);
        Assert.Equal(Assert.Single(list.Trips).ItemCount, fact.ItemCount);
    }

    [Fact]
    public async Task PlannedItemCount_ExcludesStayLegs_AndIncludesTravelLegsAndEveryItemType()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        await _seed.AddLegAsync(owner, trip, "stay", Now, Now.AddDays(2));
        await _seed.AddLegAsync(owner, trip, "travel", Now.AddDays(1), Now.AddDays(2), mode: "flight");
        await _seed.AddLegAsync(owner, trip, "travel", Now.AddDays(3), Now.AddDays(4), mode: "bus");
        foreach (var type in new[] { "event", "reservation", "activity", "reminder" })
        {
            await _seed.AddItemAsync(owner, trip, Now.AddHours(1), type: type);
        }

        var fact = await FactAsync(owner, trip);

        Assert.Equal(6, fact.PlannedItemCount);
    }

    [Fact]
    public async Task PlannedItemCount_IsZero_ForATripWithOnlyStayLegs()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        await _seed.AddLegAsync(owner, trip, "stay", Now, Now.AddDays(2));

        var fact = await FactAsync(owner, trip);

        Assert.Equal(0, fact.PlannedItemCount);
        Assert.Equal(1, fact.ItemCount);
    }

    [Fact]
    public async Task UnassignedItemCount_CountsItemsWithNoLegOnly()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        var stay = await _seed.AddLegAsync(owner, trip, "stay", Now, Now.AddDays(2));
        await _seed.AddItemAsync(owner, trip, Now.AddHours(1), legId: stay);
        await _seed.AddItemAsync(owner, trip, Now.AddHours(2));
        await _seed.AddItemAsync(owner, trip, Now.AddHours(3));

        var fact = await FactAsync(owner, trip);

        Assert.Equal(2, fact.UnassignedItemCount);
    }

    [Fact]
    public async Task LegsAndItems_AreNeverReadForAnotherOwnersId()
    {
        var owner = NewUser("owner");
        var other = NewUser("other");
        var trip = await NewTripAsync(owner);
        // A row that carries the wrong owner id for this trip must not be counted.
        await _seed.AddItemAsync(other, trip, Now.AddHours(1));

        var fact = await FactAsync(owner, trip);

        Assert.Equal(0, fact.ItemCount);
        Assert.Equal(0, fact.UnassignedItemCount);
    }

    [Fact]
    public async Task Description_IsCappedAt500Characters()
    {
        var owner = NewUser("owner");
        var trip = await _seed.AddTripAsync(owner, "Long", new DateOnly(2027, 6, 8), new DateOnly(2027, 6, 9), new string('d', 600));

        var fact = await FactAsync(owner, trip);

        Assert.Equal(500, fact.Description!.Length);
    }

    // Group 2: zone candidates, unfinished boundaries, drafts, profile zone (US3).

    [Fact]
    public async Task ZoneCandidates_AreTheEarliestStayStart_TravelEnd_AndItemStart()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        await _seed.AddLegAsync(owner, trip, "stay", Now.AddDays(2), Now.AddDays(3), startZone: "Asia/Tokyo", endZone: "Asia/Tokyo");
        await _seed.AddLegAsync(owner, trip, "stay", Now.AddDays(1), Now.AddDays(2), startZone: "America/Chicago", endZone: "America/Chicago");
        await _seed.AddLegAsync(owner, trip, "travel", Now.AddDays(5), Now.AddDays(6), startZone: "UTC", endZone: "Europe/Paris", mode: "flight");
        await _seed.AddLegAsync(owner, trip, "travel", Now.AddDays(4), Now.AddDays(5), startZone: "UTC", endZone: "Europe/Lisbon", mode: "train");
        await _seed.AddItemAsync(owner, trip, Now.AddHours(9), zone: "Pacific/Auckland");
        await _seed.AddItemAsync(owner, trip, Now.AddHours(1), zone: "America/Denver");

        var fact = await FactAsync(owner, trip);

        Assert.Equal("America/Chicago", fact.StayStartZoneId);
        Assert.Equal("Europe/Lisbon", fact.TravelEndZoneId);
        Assert.Equal("America/Denver", fact.ItemStartZoneId);
    }

    [Fact]
    public async Task ZoneCandidates_TieOnStart_BreakBySortOrder()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        await _seed.AddLegAsync(owner, trip, "stay", Now, Now.AddDays(1), startZone: "Asia/Tokyo", sortOrder: 2);
        await _seed.AddLegAsync(owner, trip, "stay", Now, Now.AddDays(1), startZone: "America/Chicago", sortOrder: 1);

        var fact = await FactAsync(owner, trip);

        Assert.Equal("America/Chicago", fact.StayStartZoneId);
    }

    [Fact]
    public async Task ZoneCandidates_AreNull_WhenThereAreNoLegsOrItems()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);

        var fact = await FactAsync(owner, trip);

        Assert.Null(fact.StayStartZoneId);
        Assert.Null(fact.TravelEndZoneId);
        Assert.Null(fact.ItemStartZoneId);
    }

    [Fact]
    public async Task NextUnfinished_ItemEndedBeforeNow_IsFinished()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        await _seed.AddItemAsync(owner, trip, Now.AddHours(-2), Now.AddSeconds(-1));

        Assert.Null((await FactAsync(owner, trip)).NextUnfinishedStartUtc);
    }

    [Fact]
    public async Task NextUnfinished_ItemEndingExactlyNow_IsUnfinished()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        var start = Now.AddHours(-2);
        await _seed.AddItemAsync(owner, trip, start, Now);

        Assert.Equal(start, (await FactAsync(owner, trip)).NextUnfinishedStartUtc);
    }

    [Fact]
    public async Task NextUnfinished_ItemWithNoEnd_UsesItsStart()
    {
        var owner = NewUser("owner");
        var started = await NewTripAsync(owner, "started");
        var starting = await NewTripAsync(owner, "starting");
        await _seed.AddItemAsync(owner, started, Now.AddSeconds(-1));
        await _seed.AddItemAsync(owner, starting, Now);

        Assert.Null((await FactAsync(owner, started)).NextUnfinishedStartUtc);
        Assert.Equal(Now, (await FactAsync(owner, starting)).NextUnfinishedStartUtc);
    }

    [Fact]
    public async Task NextUnfinished_CountsTravelLegs_ButNotStayLegs()
    {
        var owner = NewUser("owner");
        var stayOnly = await NewTripAsync(owner, "stay");
        var withTravel = await NewTripAsync(owner, "travel");
        await _seed.AddLegAsync(owner, stayOnly, "stay", Now.AddDays(1), Now.AddDays(2));
        await _seed.AddLegAsync(owner, withTravel, "travel", Now.AddDays(1), Now.AddDays(2), mode: "flight");

        Assert.Null((await FactAsync(owner, stayOnly)).NextUnfinishedStartUtc);
        Assert.Equal(Now.AddDays(1), (await FactAsync(owner, withTravel)).NextUnfinishedStartUtc);
    }

    [Fact]
    public async Task NextUnfinished_IsTheEarlierOfItemAndTravelLeg_WhenOneSideIsNull()
    {
        var owner = NewUser("owner");
        var itemFirst = await NewTripAsync(owner, "item-first");
        var legFirst = await NewTripAsync(owner, "leg-first");
        var itemOnly = await NewTripAsync(owner, "item-only");
        await _seed.AddItemAsync(owner, itemFirst, Now.AddHours(2));
        await _seed.AddLegAsync(owner, itemFirst, "travel", Now.AddHours(5), Now.AddHours(8), mode: "bus");
        await _seed.AddItemAsync(owner, legFirst, Now.AddHours(6));
        await _seed.AddLegAsync(owner, legFirst, "travel", Now.AddHours(3), Now.AddHours(4), mode: "boat");
        await _seed.AddItemAsync(owner, itemOnly, Now.AddHours(7));

        Assert.Equal(Now.AddHours(2), (await FactAsync(owner, itemFirst)).NextUnfinishedStartUtc);
        Assert.Equal(Now.AddHours(3), (await FactAsync(owner, legFirst)).NextUnfinishedStartUtc);
        Assert.Equal(Now.AddHours(7), (await FactAsync(owner, itemOnly)).NextUnfinishedStartUtc);
    }

    [Fact]
    public async Task PendingDraftCount_CountsPendingOnly_ForTheCallerOnly()
    {
        var user = NewUser("drafts");
        var other = NewUser("other");
        await _seed.AddDraftAsync(user);
        await _seed.AddDraftAsync(user);
        await _seed.AddDraftAsync(user, "discarded");
        await _seed.AddDraftAsync(user, "confirmed");
        await _seed.AddDraftAsync(other);

        var facts = await _repo.GetFactsAsync(user, null, Now, default);

        Assert.Equal(2, facts.PendingDraftCount);
        Assert.Equal(1, (await _repo.GetFactsAsync(other, null, Now, default)).PendingDraftCount);
        Assert.Equal(0, (await _repo.GetFactsAsync(NewUser("nobody"), null, Now, default)).PendingDraftCount);
    }

    [Fact]
    public async Task ProfileZone_IsReturned_AndNullWithNoUserRow()
    {
        var user = NewUser("profile");
        await _seed.EnsureUserAsync(user, "Pacific/Auckland");

        Assert.Equal("Pacific/Auckland", (await _repo.GetFactsAsync(user, null, Now, default)).ProfileTimeZoneId);
        Assert.Null((await _repo.GetFactsAsync(NewUser("noprofile"), null, Now, default)).ProfileTimeZoneId);
    }

    // Group 3: next-up.

    [Fact]
    public async Task NextUp_IsOrderedByUtcStart_TravelLegBeforeItemAtEqualInstants_AndLimited()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        var item = await _seed.AddItemAsync(owner, trip, Now.AddHours(2), title: "Item at two");
        var leg = await _seed.AddLegAsync(owner, trip, "travel", Now.AddHours(2), Now.AddHours(5), mode: "flight", title: "Leg at two");
        var early = await _seed.AddItemAsync(owner, trip, Now.AddHours(1), title: "Item at one");
        await _seed.AddItemAsync(owner, trip, Now.AddHours(9), title: "Item at nine");

        var rows = await _repo.GetNextUpAsync(owner, null, trip, Now, 3, default);

        Assert.Equal(new[] { early, leg, item }, rows.Select(r => r.ItemId));
        Assert.Equal(new[] { "item", "leg", "item" }, rows.Select(r => r.Kind));
        Assert.Equal("flight", rows[1].TypeKey);
        Assert.Equal("event", rows[0].TypeKey);
    }

    [Fact]
    public async Task NextUp_ReturnsUnfinishedOnly_AndNeverStayLegs()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner);
        await _seed.AddItemAsync(owner, trip, Now.AddHours(-3), Now.AddHours(-1), title: "Done");
        var endsNow = await _seed.AddItemAsync(owner, trip, Now.AddHours(-1), Now, title: "Ends now");
        await _seed.AddLegAsync(owner, trip, "stay", Now.AddHours(1), Now.AddDays(3), title: "Stay");
        await _seed.AddLegAsync(owner, trip, "travel", Now.AddHours(-5), Now.AddHours(-4), mode: "train", title: "Past travel");

        var rows = await _repo.GetNextUpAsync(owner, null, trip, Now, 3, default);

        Assert.Equal(new[] { endsNow }, rows.Select(r => r.ItemId));
        Assert.DoesNotContain(rows, r => r.Title == "Stay");
    }

    [Fact]
    public async Task NextUp_ItemInASpringForwardGap_IsOrderedByItsUtcInstant()
    {
        var owner = NewUser("owner");
        var trip = await NewTripAsync(owner, start: "2027-03-13", end: "2027-03-16");
        var now = new DateTimeOffset(2027, 3, 14, 5, 0, 0, TimeSpan.Zero);
        // 02:30 does not exist in New York on 2027-03-14; the stored UTC instant (07:05Z) is what orders it.
        var gap = await _seed.AddItemAsync(owner, trip, new DateTimeOffset(2027, 3, 14, 7, 5, 0, TimeSpan.Zero),
            zone: "America/New_York", title: "Gap", startLocal: new DateTime(2027, 3, 14, 2, 30, 0));
        var after = await _seed.AddItemAsync(owner, trip, new DateTimeOffset(2027, 3, 14, 7, 0, 0, TimeSpan.Zero),
            zone: "America/New_York", title: "Three o'clock");

        var rows = await _repo.GetNextUpAsync(owner, null, trip, now, 3, default);

        Assert.Equal(new[] { after, gap }, rows.Select(r => r.ItemId));
        Assert.Equal(new DateTime(2027, 3, 14, 2, 30, 0), rows[1].StartLocal);
    }

    [Fact]
    public async Task NextUp_ForAStrangersTrip_ReturnsNothing()
    {
        var owner = NewUser("owner");
        var stranger = NewUser("stranger");
        var trip = await NewTripAsync(owner);
        await _seed.AddItemAsync(owner, trip, Now.AddHours(1));

        Assert.Empty(await _repo.GetNextUpAsync(stranger, null, trip, Now, 3, default));
    }

    [Fact]
    public async Task NextUp_ForAForgedTripIdOfAnotherOwner_ReturnsNothing()
    {
        var owner = NewUser("owner");
        var caller = NewUser("caller");
        await NewTripAsync(caller, "mine");
        var theirs = await NewTripAsync(owner, "theirs");
        await _seed.AddItemAsync(owner, theirs, Now.AddHours(1));

        Assert.Empty(await _repo.GetNextUpAsync(caller, NewEmail(), theirs, Now, 3, default));
        Assert.Empty(await _repo.GetNextUpAsync(caller, null, Guid.NewGuid(), Now, 3, default));
    }

    [Fact]
    public async Task NextUp_ForAViewersSharedTrip_ReturnsRows()
    {
        var owner = NewUser("owner");
        var viewer = NewUser("viewer");
        var trip = await NewTripAsync(owner);
        var item = await _seed.AddItemAsync(owner, trip, Now.AddHours(1));
        await _seed.ShareAsync(trip, owner, viewer, "viewer");

        var rows = await _repo.GetNextUpAsync(viewer, null, trip, Now, 3, default);

        Assert.Equal(item, Assert.Single(rows).ItemId);
    }

    [Fact]
    public async Task NextUp_ForAnEmailMatchedShare_ReturnsRows()
    {
        var owner = NewUser("owner");
        var caller = NewUser("caller");
        var email = NewEmail();
        var trip = await NewTripAsync(owner);
        await _seed.AddItemAsync(owner, trip, Now.AddHours(1));
        await _seed.ShareAsync(trip, owner, NewUser("external"), "viewer", memberEmail: email);

        Assert.Single(await _repo.GetNextUpAsync(caller, email.ToUpperInvariant(), trip, Now, 3, default));
        Assert.Empty(await _repo.GetNextUpAsync(caller, null, trip, Now, 3, default));
    }
}
