using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using TripPlanner.Api.Features.Dashboard;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.Trips;
using Xunit;
using static TripPlanner.Api.Tests.Dashboard.DashboardTestSupport;

namespace TripPlanner.Api.Tests.Dashboard;

[Trait("Category", "DatabaseIntegration")]
[Collection(PostgresApiFactory.ApiPostgresCollectionName)]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "xUnit disposes the factory and seed through IAsyncLifetime.")]
public sealed class GetDashboardSummaryEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);
    private readonly PostgresApiFactory _factory;
    private readonly DashboardApiSeed _seed;

    public GetDashboardSummaryEndpointTests(PostgresApiFactory factory)
    {
        _factory = factory;
        _seed = new DashboardApiSeed(factory);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _seed.DisposeAsync();

    private static DateTimeOffset At(string iso)
        => DateTimeOffset.Parse(iso, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal);

    private static async Task<DashboardSummaryResponse> GetSummaryAsync(HttpClient client, string query = "")
    {
        using var response = await client.GetAsync("/api/dashboard/summary" + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DashboardSummaryResponse>())!;
    }

    [Fact]
    public async Task WithoutAuthentication_Returns401_AndNoData()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/dashboard/summary");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AnEmptyAccount_GetsTheEmptyResponse()
    {
        using var client = CreateClient(_factory, NewUser());

        var summary = await GetSummaryAsync(client);

        Assert.Null(summary.NowTrip);
        Assert.Empty(summary.OtherTrips);
        Assert.Equal(0, summary.TotalTripCount);
        Assert.Equal(new DashboardAttention(0, 0, 0, null, null), summary.Attention);
    }

    [Fact]
    public async Task Shape_IsCamelCase_WithStringEnums_AndNumericAccessLevel()
    {
        var user = NewUser();
        var trip = await _seed.AddTripAsync(user, "Tokyo spring", "2027-03-15", "2027-03-22");
        var stay = await _seed.AddLegAsync(user, trip, "stay", At("2027-03-14T15:00:00Z"), At("2027-03-22T03:00:00Z"), "Asia/Tokyo", "Asia/Tokyo", title: "Hotel");
        await _seed.AddLegAsync(user, trip, "travel", At("2027-03-14T17:25:00Z"), At("2027-03-15T16:10:00Z"), "America/New_York", "Asia/Tokyo", "flight", "JFK to HND");
        await _seed.AddItemAsync(user, trip, At("2027-03-15T10:00:00Z"), stay, "Asia/Tokyo", "Dinner");
        await _seed.AddItemAsync(user, trip, At("2027-03-15T12:00:00Z"), zone: "Asia/Tokyo", title: "Loose item");
        await _seed.AddDraftAsync(user);
        using var client = CreateClient(_factory, user, now: At("2027-03-14T23:00:00Z"));

        using var response = await client.GetAsync("/api/dashboard/summary");
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType!.ToString());
        var now = root.GetProperty("nowTrip");
        Assert.Equal("inProgress", now.GetProperty("phase").GetString());
        Assert.Equal(1, now.GetProperty("dayNumber").GetInt32());
        Assert.Equal(8, now.GetProperty("totalDays").GetInt32());
        Assert.Equal(JsonValueKind.Null, now.GetProperty("daysUntilStart").ValueKind);
        Assert.Equal("Asia/Tokyo", now.GetProperty("referenceTimeZoneId").GetString());
        Assert.Equal(0, now.GetProperty("accessLevel").GetInt32());
        Assert.True(now.GetProperty("isOwner").GetBoolean());
        Assert.True(now.GetProperty("canAddItems").GetBoolean());
        Assert.Equal("2027-03-15", now.GetProperty("startDate").GetString());
        var next = now.GetProperty("nextUp").EnumerateArray().ToArray();
        Assert.Equal(3, next.Length);
        Assert.Equal("travelLeg", next[0].GetProperty("kind").GetString());
        Assert.Equal("flight", next[0].GetProperty("typeKey").GetString());
        Assert.Equal("trackedItem", next[1].GetProperty("kind").GetString());
        Assert.Equal("Dinner", next[1].GetProperty("title").GetString());
        Assert.StartsWith("2027-03-15T19:00:00", next[1].GetProperty("startLocal").GetString());
        Assert.Matches(@"(Z|\+00:00)$", next[1].GetProperty("startsAtUtc").GetString());
        var attention = root.GetProperty("attention");
        Assert.Equal(1, attention.GetProperty("draftCount").GetInt32());
        Assert.Equal(1, attention.GetProperty("unassignedItemCount").GetInt32());
        Assert.Equal(1, attention.GetProperty("unassignedTripCount").GetInt32());
        Assert.Equal(trip, attention.GetProperty("firstUnassignedTripId").GetGuid());
        Assert.Equal("Tokyo spring", attention.GetProperty("firstUnassignedTripName").GetString());
        Assert.Equal(1, root.GetProperty("totalTripCount").GetInt32());
        Assert.Equal(0, root.GetProperty("otherTrips").GetArrayLength());
        Assert.Matches(@"(Z|\+00:00)$", root.GetProperty("generatedAtUtc").GetString());
        Assert.DoesNotContain("userId", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ownerUserId", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(user, json, StringComparison.Ordinal);
    }

    // The limit table (contracts/dashboard-summary-api.md section 3).

    [Theory]
    [InlineData("", 6)]
    [InlineData("?limit=1", 1)]
    [InlineData("?limit=0", 6)]
    [InlineData("?limit=-3", 6)]
    [InlineData("?limit=12", 12)]
    [InlineData("?limit=13", 12)]
    [InlineData("?limit=99999999999", 12)]
    [InlineData("?limit=%2B4", 4)]
    public async Task Limit_IsCoerced(string query, int expected)
    {
        var user = NewUser();
        await _seed.AddBulkTripsAsync(user, trips: 15, itemsPerTrip: 0);
        using var client = CreateClient(_factory, user, now: At("2027-06-10T12:00:00Z"));

        var summary = await GetSummaryAsync(client, query);

        Assert.NotNull(summary.NowTrip);
        Assert.Equal(expected, summary.OtherTrips.Count);
        Assert.Equal(15, summary.TotalTripCount);
    }

    [Theory]
    [InlineData("?limit=abc")]
    [InlineData("?limit=")]
    [InlineData("?limit=1.5")]
    [InlineData("?limit=0x10")]
    [InlineData("?limit=6,7")]
    [InlineData("?limit=6&limit=7")]
    [InlineData("?limit=%206")]
    public async Task Limit_NotAWholeNumber_Is400WithAFixedValidationBody(string query)
    {
        using var client = CreateClient(_factory, NewUser());

        using var response = await client.GetAsync("/api/dashboard/summary" + query);
        var body = await response.Content.ReadAsStringAsync();
        var error = JsonSerializer.Deserialize<ApiError>(body, WebJson)!;

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation_failed", error.Code);
        Assert.Equal("limit must be a whole number.", error.Message);
        Assert.Equal("limit", error.Details!["field"]);
        Assert.DoesNotContain("abc", body, StringComparison.Ordinal);
    }

    // Identity comes from the claims only.

    [Fact]
    public async Task ForgedIdentityAndTripValues_AreIgnored()
    {
        var caller = NewUser("caller");
        var victim = NewUser("victim");
        var callerTrip = await _seed.AddTripAsync(caller, "Mine", "2027-06-08", "2027-06-14");
        var victimTrip = await _seed.AddTripAsync(victim, "Theirs", "2027-06-08", "2027-06-14");
        await _seed.AddDraftAsync(victim);
        using var client = CreateClient(_factory, caller, now: At("2027-06-10T12:00:00Z"));
        client.DefaultRequestHeaders.Add("X-User-Id", victim);
        client.DefaultRequestHeaders.Add("X-Owner-Id", victim);
        client.DefaultRequestHeaders.Add("X-Trip-Id", victimTrip.ToString());

        var summary = await GetSummaryAsync(client,
            $"?userId={victim}&ownerId={victim}&tripId={victimTrip}&owner={victim}&email=attacker%40example.test");

        Assert.Equal(callerTrip, summary.NowTrip!.TripId);
        Assert.Equal(1, summary.TotalTripCount);
        Assert.Equal(0, summary.Attention.DraftCount);
        Assert.DoesNotContain(summary.OtherTrips, t => t.TripId == victimTrip);
    }

    // Fixed-clock scenarios.

    [Fact]
    public async Task InProgress_UpcomingAndPast_AreChosenByTheClock()
    {
        var user = NewUser();
        var running = await _seed.AddTripAsync(user, "Running", "2027-06-08", "2027-06-14");
        var soon = await _seed.AddTripAsync(user, "Soon", "2027-06-20", "2027-06-22");
        var ended = await _seed.AddTripAsync(user, "Ended", "2027-05-01", "2027-05-05");
        using var during = CreateClient(_factory, user, now: At("2027-06-10T12:00:00Z"));
        using var before = CreateClient(_factory, user, now: At("2027-06-15T12:00:00Z"));
        using var after = CreateClient(_factory, user, now: At("2027-06-30T12:00:00Z"));

        var a = await GetSummaryAsync(during);
        var b = await GetSummaryAsync(before);
        var c = await GetSummaryAsync(after);

        Assert.Equal(running, a.NowTrip!.TripId);
        Assert.Equal(DashboardTripPhase.InProgress, a.NowTrip.Phase);
        Assert.Equal(new[] { soon, ended }, a.OtherTrips.Select(t => t.TripId));
        Assert.Equal(soon, b.NowTrip!.TripId);
        Assert.Equal(DashboardTripPhase.Upcoming, b.NowTrip.Phase);
        Assert.Equal(5, b.NowTrip.DaysUntilStart);
        Assert.Null(c.NowTrip);
        Assert.Equal(3, c.TotalTripCount);
        Assert.Equal(new[] { soon, running, ended }, c.OtherTrips.Select(t => t.TripId));
    }

    [Fact]
    public async Task APastOnlyAccount_HasNoNowTrip_ButListsTheMostRecentlyEndedFirst()
    {
        var user = NewUser();
        var older = await _seed.AddTripAsync(user, "Older", "2027-01-01", "2027-01-05");
        var newer = await _seed.AddTripAsync(user, "Newer", "2027-03-01", "2027-03-05");
        using var client = CreateClient(_factory, user, now: At("2027-06-10T12:00:00Z"));

        var summary = await GetSummaryAsync(client);

        Assert.Null(summary.NowTrip);
        Assert.Equal(new[] { newer, older }, summary.OtherTrips.Select(t => t.TripId));
    }

    [Theory]
    [InlineData("2027-03-14T04:59:59Z", 2)]
    [InlineData("2027-03-14T05:00:00Z", 3)]
    [InlineData("2027-03-15T03:59:59Z", 3)]
    [InlineData("2027-03-15T04:00:00Z", 4)]
    public async Task ADstSpanningTrip_NeverSkipsOrRepeatsADay(string now, int expectedDay)
    {
        var user = NewUser();
        var trip = await _seed.AddTripAsync(user, "NYC", "2027-03-12", "2027-03-16");
        await _seed.AddLegAsync(user, trip, "stay", At("2027-03-12T17:00:00Z"), At("2027-03-16T17:00:00Z"), "America/New_York", "America/New_York");
        using var client = CreateClient(_factory, user, now: At(now));

        var summary = await GetSummaryAsync(client);

        Assert.Equal(expectedDay, summary.NowTrip!.DayNumber);
        Assert.Equal(5, summary.NowTrip.TotalDays);
        Assert.Equal("America/New_York", summary.NowTrip.ReferenceTimeZoneId);
    }

    [Fact]
    public async Task TwoTrips_DisagreeAboutTheDate_AtOneInstant()
    {
        var user = NewUser();
        var tokyo = await _seed.AddTripAsync(user, "Tokyo", "2027-03-15", "2027-03-22");
        var newYork = await _seed.AddTripAsync(user, "New York", "2027-03-15", "2027-03-18");
        await _seed.AddLegAsync(user, tokyo, "stay", At("2027-03-14T15:00:00Z"), At("2027-03-22T03:00:00Z"), "Asia/Tokyo", "Asia/Tokyo");
        await _seed.AddLegAsync(user, newYork, "stay", At("2027-03-15T15:00:00Z"), At("2027-03-18T15:00:00Z"), "America/New_York", "America/New_York");
        using var client = CreateClient(_factory, user, now: At("2027-03-14T23:00:00Z"));

        var summary = await GetSummaryAsync(client);

        Assert.Equal(tokyo, summary.NowTrip!.TripId);
        Assert.Equal(DashboardTripPhase.InProgress, summary.NowTrip.Phase);
        Assert.Equal(newYork, Assert.Single(summary.OtherTrips).TripId);
    }

    [Fact]
    public async Task ATripWithNoLegsOrItems_UsesTheProfileZone()
    {
        var user = NewUser();
        await _seed.EnsureUserAsync(user, "Pacific/Auckland");
        var trip = await _seed.AddTripAsync(user, "Bare", "2027-06-11", "2027-06-12");
        using var client = CreateClient(_factory, user, now: At("2027-06-10T14:00:00Z"));

        var summary = await GetSummaryAsync(client);

        Assert.Equal(trip, summary.NowTrip!.TripId);
        Assert.Equal("Pacific/Auckland", summary.NowTrip.ReferenceTimeZoneId);
        Assert.Equal(DashboardTripPhase.InProgress, summary.NowTrip.Phase);
        Assert.Equal(0, summary.NowTrip.PlannedItemCount);
        Assert.Empty(summary.NowTrip.NextUp);
    }

    [Fact]
    public async Task TheResponseIsBounded_Whatever_TheAccountHolds()
    {
        var user = NewUser();
        await _seed.AddBulkTripsAsync(user, trips: 30, itemsPerTrip: 20);
        using var client = CreateClient(_factory, user, now: At("2027-07-10T12:00:00Z"));

        var summary = await GetSummaryAsync(client);

        Assert.NotNull(summary.NowTrip);
        Assert.True(summary.NowTrip!.NextUp.Count <= 3);
        Assert.True(summary.OtherTrips.Count <= 6);
        Assert.Equal(30, summary.TotalTripCount);
        // Trip n ends on 07-03 + n, so with "today" 07-10 trips 7 to 30 have not ended; each has 4 unassigned items.
        Assert.Equal(24, summary.Attention.UnassignedTripCount);
        Assert.Equal(96, summary.Attention.UnassignedItemCount);
    }

    // Audit (approved decision 3: unauthenticated and refused calls are not audited).

    [Fact]
    public async Task ASuccessfulRead_RecordsOneTripReadAudit_WithNoResourceId()
    {
        var user = NewUser();
        using var client = CreateClient(_factory, user);

        await GetSummaryAsync(client);

        await using var conn = await _factory.OpenAsync();
        var rows = (await conn.QueryAsync<(string Operation, string ResourceType, string? ResourceId, string Result)>(
            "SELECT operation, resource_type, resource_id, result FROM audit_events WHERE user_id = @user", new { user })).ToArray();
        var row = Assert.Single(rows);
        Assert.Equal("trip.read", row.Operation);
        Assert.Equal("trip-list", row.ResourceType);
        Assert.Null(row.ResourceId);
        Assert.Equal("success", row.Result);
    }

    [Fact]
    public async Task A400_AndA401_RecordNoAuditRow()
    {
        var user = NewUser();
        const string CountSql = "SELECT count(*) FROM audit_events WHERE resource_type = 'trip-list' OR operation = 'access.denied'";
        int countBefore;
        await using (var first = await _factory.OpenAsync())
        {
            countBefore = await first.ExecuteScalarAsync<int>(CountSql);
        }

        using var authenticated = CreateClient(_factory, user);
        using var anonymous = _factory.CreateClient();

        using var bad = await authenticated.GetAsync("/api/dashboard/summary?limit=abc");
        using var denied = await anonymous.GetAsync("/api/dashboard/summary");

        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        await using var conn = await _factory.OpenAsync();
        var forUser = await conn.ExecuteScalarAsync<int>("SELECT count(*) FROM audit_events WHERE user_id = @user", new { user });
        Assert.Equal(0, forUser);
        Assert.Equal(countBefore, await conn.ExecuteScalarAsync<int>(CountSql));
    }

    // The handler stays thin and leak-free.

    [Fact]
    public void TheHandler_DeclaresNoIdentityOrTripParameter()
    {
        var handler = typeof(GetDashboardSummaryEndpoint)
            .GetMethod("HandleAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

        var names = handler.GetParameters().Select(p => p.Name!).ToArray();

        Assert.DoesNotContain(names, n => n.Equals("userId", StringComparison.OrdinalIgnoreCase)
            || n.Equals("ownerId", StringComparison.OrdinalIgnoreCase)
            || n.Equals("tripId", StringComparison.OrdinalIgnoreCase)
            || n.Equals("email", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(
            new[] { "currentUser", "service", "audit", "clock", "request", "cancellationToken" },
            names);
    }

    [Fact]
    public void TheHandlerSource_HasNoCatch_AndNeverFormatsAnException()
    {
        var source = File.ReadAllText(FindRepositoryFile(Path.Combine("src", "TripPlanner.Api", "Features", "Dashboard", "GetDashboardSummaryEndpoint.cs")));

        Assert.DoesNotContain("catch", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", source, StringComparison.Ordinal);
        Assert.DoesNotContain(".Message", source, StringComparison.Ordinal);
        Assert.DoesNotContain("ILogger", source, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TripSummaryShapeIsTheExistingOne()
    {
        var owner = NewUser("owner");
        var caller = NewUser("caller");
        var trip = await _seed.AddTripAsync(owner, "Shared", "2027-08-01", "2027-08-05");
        await _seed.ShareAsync(trip, owner, caller, "collaborator");
        await _seed.AddItemAsync(owner, trip, At("2027-08-01T09:00:00Z"));
        using var client = CreateClient(_factory, caller, now: At("2027-06-10T12:00:00Z"));

        var summary = await GetSummaryAsync(client);

        Assert.Equal(trip, summary.NowTrip!.TripId);
        Assert.Equal(TripAccessLevel.Collaborator, summary.NowTrip.AccessLevel);
        Assert.False(summary.NowTrip.IsOwner);
        Assert.True(summary.NowTrip.CanAddItems);
    }
}
