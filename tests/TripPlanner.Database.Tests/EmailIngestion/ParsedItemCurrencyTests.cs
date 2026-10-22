using Dapper;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;
using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Database.EmailIngestion;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.TripItems;
using TripPlanner.Database.TripUpdates;
using TripPlanner.Database.Trips;

namespace TripPlanner.Database.Tests.EmailIngestion;

[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public sealed class ParsedItemCurrencyTests(PostgresFixture fixture)
{
    private readonly StubConnectionFactory _factory = new(fixture.ConnectionString);
    private readonly SqlFileProvider _sql = new();

    [Fact]
    public async Task RecognizedEstimateCurrencyRoundTripsAndTravelerEditsWinOverRerecognition()
    {
        var drafts = new ParsedItemDraftRepository(_factory, _sql);
        var (userId, emailId) = await SeedEmailAsync();
        var inserted = await drafts.InsertAsync(new NewParsedItemDraft(
            emailId, userId, null, null, "activity", "Museum", null,
            new DateTime(2026, 9, 12, 9, 0, 0), "UTC", null, null,
            null, null, 0.9, EstimatedCost: 45.50m, EstimatedCostCurrencyCode: "EUR"));

        Assert.Equal(45.50m, inserted!.EstimatedCost);
        Assert.Equal("EUR", inserted.EstimatedCostCurrencyCode);
        Assert.Equal("EUR", Assert.Single(await drafts.GetPendingAsync(userId)).EstimatedCostCurrencyCode);
        Assert.Equal("EUR", (await drafts.GetByIdAsync(inserted.ParsedItemDraftId, userId))!.EstimatedCostCurrencyCode);

        var update = new DraftUpdate(
            null, null, "activity", "Museum", null, new DateTime(2026, 9, 12, 9, 0, 0),
            "UTC", null, null, null, null, EstimatedCost: 51.25m, EstimatedCostCurrencyCode: "JPY");
        var updated = await drafts.UpdateAsync(inserted.ParsedItemDraftId, userId, update);
        Assert.Equal(51.25m, updated!.EstimatedCost);
        Assert.Equal("JPY", updated.EstimatedCostCurrencyCode);
        Assert.Contains("estimated_cost", updated.TravelerEditedFields!);
        Assert.Contains("estimated_cost_currency_code", updated.TravelerEditedFields!);

        var rerecognized = await drafts.MergeRecognitionAsync(
            inserted.ParsedItemDraftId,
            userId,
            new DraftRecognitionMerge(
                null, null, null, null, null, null, null, null, null, null, null,
                DraftRecognitionStates.Current, 99m, "USD"));

        Assert.Equal(51.25m, rerecognized!.EstimatedCost);
        Assert.Equal("JPY", rerecognized.EstimatedCostCurrencyCode);
    }

    [Fact]
    public async Task CurrencyMismatchAtConfirmationRollsBackAndDiscardDoesNotCreateAnItem()
    {
        var trips = new TripCommandRepository(_factory, _sql);
        var drafts = new ParsedItemDraftRepository(_factory, _sql);
        var items = new TripItemRepository(_factory, _sql);
        var updates = new TripUpdateRepository(_factory, _sql);
        var userId = $"currency-review-{Guid.NewGuid():N}";
        var actor = new TripUpdateActorContext(userId, null, "Currency reviewer");
        var tripId = await trips.InsertAsync(
            userId,
            new CreateTripRequest("Currency review", null, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 20), "EUR"),
            DateTimeOffset.UtcNow,
            default,
            actor);
        var (emailUserId, emailId) = await SeedEmailAsync(userId);
        Assert.Equal(userId, emailUserId);

        var draft = await drafts.InsertAsync(new NewParsedItemDraft(
            emailId, userId, tripId, null, "activity", "Museum",
            null, new DateTime(2026, 9, 12, 9, 0, 0), "UTC", null, null,
            null, null, 0.9, EstimatedCost: 45m, EstimatedCostCurrencyCode: "USD"));
        var itemRequest = new CreateTrackedItemRequest(
            null, "activity", "Museum", null, new DateTime(2026, 9, 12, 9, 0, 0),
            "UTC", null, null, "blue", null, null, EstimatedCost: 45m);

        await Assert.ThrowsAsync<TripDraftCurrencyMismatchException>(() =>
            items.ConfirmTrackedItemFromDraftAsync(
                userId, tripId, draft!.ParsedItemDraftId, itemRequest, actor, DateTimeOffset.UtcNow, default));

        var unchanged = await drafts.GetByIdAsync(draft!.ParsedItemDraftId, userId);
        Assert.Equal("pending_review", unchanged!.ReviewStatus);
        Assert.Empty(await items.GetTrackedItemsAsync(userId, tripId, default));
        // Creating the trip records its own update; the rolled-back confirmation must add nothing.
        var recorded = Assert.Single((await updates.GetPageAsync(userId, tripId, userId, null, 50, null, default)).Items);
        Assert.Equal("trip.created", recorded.Operation);

        Assert.True(await drafts.SetReviewStatusAsync(draft.ParsedItemDraftId, userId, "discarded"));
        Assert.Empty(await items.GetTrackedItemsAsync(userId, tripId, default));
    }

    private async Task<(string UserId, Guid EmailId)> SeedEmailAsync(string? userId = null)
    {
        userId ??= $"currency-draft-{Guid.NewGuid():N}";
        var emailId = Guid.NewGuid();
        await using var connection = await _factory.CreateOpenConnectionAsync(default);
        await connection.ExecuteAsync(
            """
            INSERT INTO inbox_emails
                (inbox_email_id, user_id, sender, subject, body_text, received_at, parse_status, dedupe_hash)
            VALUES
                (@EmailId, @UserId, 'traveler@example.test', 'Booking', 'email text', now(), 'parsed', @DedupeHash)
            """,
            new { EmailId = emailId, UserId = userId, DedupeHash = Guid.NewGuid().ToString() });
        return (userId, emailId);
    }
}
