using System.Net.Http.Json;
using Dapper;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Trips;
using Xunit;
using static TripPlanner.Api.Tests.Dashboard.DashboardTestSupport;

namespace TripPlanner.Api.Tests.Dashboard;

/// <summary>US2 and SC-003: every part of the summary is scoped to what the caller owns or is shared, over real
/// PostgreSQL and the real endpoint.</summary>
[Trait("Category", "DatabaseIntegration")]
[Collection(PostgresApiFactory.ApiPostgresCollectionName)]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "xUnit disposes the seed through IAsyncLifetime.")]
public sealed class DashboardIsolationTests : IAsyncLifetime
{
    private static readonly System.Text.Json.JsonSerializerOptions WebJson = new(System.Text.Json.JsonSerializerDefaults.Web);
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2027-06-10T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

    private readonly PostgresApiFactory _factory;
    private readonly DashboardApiSeed _seed;

    public DashboardIsolationTests(PostgresApiFactory factory)
    {
        _factory = factory;
        _seed = new DashboardApiSeed(factory);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _seed.DisposeAsync();

    private sealed record Scenario(string Owner, Guid Trip, string TripName, string ItemTitle);

    private async Task<Scenario> SeedOwnerTripAsync()
    {
        var owner = NewUser("owner");
        var name = $"Secret trip {Guid.NewGuid():N}";
        var itemTitle = $"Secret item {Guid.NewGuid():N}";
        var trip = await _seed.AddTripAsync(owner, name, "2027-06-08", "2027-06-14");
        var stay = await _seed.AddLegAsync(owner, trip, "stay", Now.AddDays(-2), Now.AddDays(4));
        await _seed.AddItemAsync(owner, trip, Now.AddHours(3), stay, title: itemTitle);
        await _seed.AddItemAsync(owner, trip, Now.AddHours(5), title: "Unassigned one");
        await _seed.AddItemAsync(owner, trip, Now.AddHours(6), title: "Unassigned two");
        await _seed.AddDraftAsync(owner);
        return new Scenario(owner, trip, name, itemTitle);
    }

    private async Task<(string Raw, DashboardSummaryResponse Summary)> ReadAsync(string user, string? email = null)
    {
        using var client = CreateClient(_factory, user, email, Now);
        using var response = await client.GetAsync("/api/dashboard/summary");
        response.EnsureSuccessStatusCode();
        var raw = await response.Content.ReadAsStringAsync();
        var summary = System.Text.Json.JsonSerializer.Deserialize<DashboardSummaryResponse>(
            raw, WebJson)!;
        return (raw, summary);
    }

    [Fact]
    public async Task TheOwner_SeesEverything_IncludingTheirDraftsAndUnassignedItems()
    {
        var s = await SeedOwnerTripAsync();

        var (_, summary) = await ReadAsync(s.Owner);

        Assert.Equal(s.Trip, summary.NowTrip!.TripId);
        Assert.True(summary.NowTrip.IsOwner);
        Assert.True(summary.NowTrip.CanAddItems);
        Assert.Contains(summary.NowTrip.NextUp, i => i.Title == s.ItemTitle);
        Assert.Equal(1, summary.Attention.DraftCount);
        Assert.Equal(2, summary.Attention.UnassignedItemCount);
        Assert.Equal(1, summary.Attention.UnassignedTripCount);
        Assert.Equal(s.TripName, summary.Attention.FirstUnassignedTripName);
    }

    [Fact]
    public async Task ACollaborator_SeesTheTrip_CanAddItems_AndCountsUnassignedButNotTheOwnersDrafts()
    {
        var s = await SeedOwnerTripAsync();
        var collaborator = NewUser("collab");
        await _seed.ShareAsync(s.Trip, s.Owner, collaborator, "collaborator");

        var (_, summary) = await ReadAsync(collaborator);

        Assert.Equal(s.Trip, summary.NowTrip!.TripId);
        Assert.Equal(TripAccessLevel.Collaborator, summary.NowTrip.AccessLevel);
        Assert.False(summary.NowTrip.IsOwner);
        Assert.True(summary.NowTrip.CanAddItems);
        Assert.Equal(0, summary.Attention.DraftCount);
        Assert.Equal(2, summary.Attention.UnassignedItemCount);
    }

    [Fact]
    public async Task AViewer_SeesTheTrip_CannotAddItems_AndNeverCountsItsUnassignedItems()
    {
        var s = await SeedOwnerTripAsync();
        var viewer = NewUser("viewer");
        await _seed.ShareAsync(s.Trip, s.Owner, viewer, "viewer");

        var (_, summary) = await ReadAsync(viewer);

        Assert.Equal(s.Trip, summary.NowTrip!.TripId);
        Assert.Equal(TripAccessLevel.Viewer, summary.NowTrip.AccessLevel);
        Assert.False(summary.NowTrip.CanAddItems);
        Assert.Equal(0, summary.Attention.UnassignedItemCount);
        Assert.Equal(0, summary.Attention.UnassignedTripCount);
        Assert.Null(summary.Attention.FirstUnassignedTripId);
        Assert.Null(summary.Attention.FirstUnassignedTripName);
    }

    [Fact]
    public async Task AnEmailMatchedShare_BeforeFirstSignIn_IsVisible_CaseInsensitively()
    {
        var s = await SeedOwnerTripAsync();
        var email = NewEmail();
        await _seed.ShareAsync(s.Trip, s.Owner, $"pending-{Guid.NewGuid():N}", "viewer", memberEmail: email.ToUpperInvariant());

        var (_, withEmail) = await ReadAsync(NewUser("invited"), email);
        var (_, withoutEmail) = await ReadAsync(NewUser("invited"));

        Assert.Equal(s.Trip, withEmail.NowTrip!.TripId);
        Assert.Null(withoutEmail.NowTrip);
    }

    [Fact]
    public async Task AStranger_SeesNothing_AndTheRawJsonHoldsNothingOfAnotherUser()
    {
        var s = await SeedOwnerTripAsync();
        var stranger = NewUser("stranger");

        var (raw, summary) = await ReadAsync(stranger, NewEmail());

        Assert.Null(summary.NowTrip);
        Assert.Empty(summary.OtherTrips);
        Assert.Equal(0, summary.TotalTripCount);
        Assert.Equal(new DashboardAttention(0, 0, 0, null, null), summary.Attention);
        Assert.DoesNotContain(s.Trip.ToString(), raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(s.TripName, raw, StringComparison.Ordinal);
        Assert.DoesNotContain(s.ItemTitle, raw, StringComparison.Ordinal);
        Assert.DoesNotContain(s.Owner, raw, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnotherUsersPendingDrafts_AreNeverCounted()
    {
        var s = await SeedOwnerTripAsync();
        var other = NewUser("other");
        await _seed.AddDraftAsync(other);
        await _seed.AddDraftAsync(other);

        Assert.Equal(1, (await ReadAsync(s.Owner)).Summary.Attention.DraftCount);
        Assert.Equal(2, (await ReadAsync(other)).Summary.Attention.DraftCount);
    }

    [Fact]
    public async Task ARevokedShare_Disappears()
    {
        var s = await SeedOwnerTripAsync();
        var member = NewUser("member");
        await _seed.ShareAsync(s.Trip, s.Owner, member, "collaborator");
        Assert.NotNull((await ReadAsync(member)).Summary.NowTrip);

        await using (var conn = await _factory.OpenAsync())
        {
            await conn.ExecuteAsync("DELETE FROM trip_shares WHERE trip_id = @trip", new { trip = s.Trip });
        }

        var (_, after) = await ReadAsync(member);
        Assert.Null(after.NowTrip);
        Assert.Equal(0, after.TotalTripCount);
    }

    [Fact]
    public async Task ATripOwnedAndSharedToItsOwner_AppearsOnce()
    {
        var s = await SeedOwnerTripAsync();
        await _seed.ShareAsync(s.Trip, s.Owner, s.Owner, "viewer");

        var (_, summary) = await ReadAsync(s.Owner);

        Assert.Equal(1, summary.TotalTripCount);
        Assert.Equal(s.Trip, summary.NowTrip!.TripId);
        Assert.True(summary.NowTrip.IsOwner);
        Assert.Empty(summary.OtherTrips);
        Assert.Equal(2, summary.Attention.UnassignedItemCount);
    }

    [Fact]
    public async Task EveryPartOfTheResponse_IsScoped_ForAMixedAccount()
    {
        var mine = await SeedOwnerTripAsync();
        var theirs = await SeedOwnerTripAsync();
        await _seed.ShareAsync(theirs.Trip, theirs.Owner, mine.Owner, "viewer");

        var (raw, summary) = await ReadAsync(mine.Owner);

        Assert.Equal(2, summary.TotalTripCount);
        var ids = summary.OtherTrips.Select(t => t.TripId).Append(summary.NowTrip!.TripId).ToHashSet();
        Assert.Equal(new[] { mine.Trip, theirs.Trip }.ToHashSet(), ids);
        // Their unassigned items are a viewer's: never mine to fix.
        Assert.Equal(2, summary.Attention.UnassignedItemCount);
        Assert.Equal(mine.Trip, summary.Attention.FirstUnassignedTripId);
        Assert.Equal(1, summary.Attention.DraftCount);
        Assert.DoesNotContain(theirs.Owner, raw, StringComparison.Ordinal);
    }
}
