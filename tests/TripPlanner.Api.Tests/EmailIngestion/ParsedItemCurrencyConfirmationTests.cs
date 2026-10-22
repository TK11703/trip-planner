using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.EmailIngestion;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.EmailIngestion;

namespace TripPlanner.Api.Tests.EmailIngestion;

public sealed class ParsedItemCurrencyConfirmationTests : IDisposable
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private readonly EmailIngestionApiFactory _factory = new();

    private HttpClient CreateTravelerClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, EmailIngestionApiFactory.TravelerUserId);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestScopeHeader, "access_as_user");
        return client;
    }

    private Guid SeedTrip(string currencyCode)
    {
        var tripId = Guid.NewGuid();
        _factory.Trips.Add(new TripDetail(
            tripId, "Currency review", null, new DateOnly(2026, 8, 10), new DateOnly(2026, 8, 20),
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, [], [], CurrencyCode: currencyCode));
        return tripId;
    }

    private async Task<Guid> SeedDraftAsync(Guid tripId, decimal amount, string? currencyCode)
    {
        var email = await _factory.Emails.InsertAsync(new NewInboxEmail(
            EmailIngestionApiFactory.TravelerUserId, $"seed-{Guid.NewGuid():N}", "traveler@contoso.com",
            "trips@contoso.com", "Booking", "body", null, DateTimeOffset.UtcNow,
            Guid.NewGuid().ToString(), InboxEmailParseStatus.Parsed));
        var draft = await _factory.Drafts.InsertAsync(new NewParsedItemDraft(
            email!.InboxEmailId, EmailIngestionApiFactory.TravelerUserId, tripId, null, "activity",
            "Museum", null, new DateTime(2026, 8, 12, 10, 0, 0), "UTC", null, null,
            null, null, 0.9, EstimatedCost: amount, EstimatedCostCurrencyCode: currencyCode));
        return draft!.ParsedItemDraftId;
    }

    [Fact]
    public async Task MissingEstimatedCostCurrencyIsRejectedWithoutCreatingAnItem()
    {
        var tripId = SeedTrip("EUR");
        var draftId = await SeedDraftAsync(tripId, 50m, null);

        var response = await CreateTravelerClient().PostAsync($"/api/email-ingestion/drafts/{draftId}/confirm", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = (await response.Content.ReadFromJsonAsync<ApiError>(Web))!;
        Assert.Equal("estimatedCostCurrencyCode", error.Details!["field"]);
        Assert.Empty(_factory.TripItems.Rows);
        Assert.Equal("pending_review", Assert.Single(_factory.Drafts.Rows).ReviewStatus);
    }

    [Fact]
    public async Task MismatchedEstimatedCostCurrencyIsRejectedWithoutCreatingAnItem()
    {
        var tripId = SeedTrip("EUR");
        var draftId = await SeedDraftAsync(tripId, 50m, "USD");

        var response = await CreateTravelerClient().PostAsync($"/api/email-ingestion/drafts/{draftId}/confirm", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_factory.TripItems.Rows);
        Assert.Equal("pending_review", Assert.Single(_factory.Drafts.Rows).ReviewStatus);
    }

    [Fact]
    public async Task MatchingReviewedCurrencyConfirmsTheUnchangedAmount()
    {
        var tripId = SeedTrip("EUR");
        var draftId = await SeedDraftAsync(tripId, 50.25m, "EUR");

        var response = await CreateTravelerClient().PostAsync($"/api/email-ingestion/drafts/{draftId}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(50.25m, Assert.Single(_factory.TripItems.Rows).Request.EstimatedCost);
        Assert.Equal("confirmed", Assert.Single(_factory.Drafts.Rows).ReviewStatus);
    }

    [Fact]
    public async Task UnsupportedEstimatedCostCurrencyCannotBeSaved()
    {
        var tripId = SeedTrip("EUR");
        var draftId = await SeedDraftAsync(tripId, 50m, null);
        var request = new UpdateParsedItemDraftRequest(
            tripId, null, "activity", "Museum", null,
            new DateTime(2026, 8, 12, 10, 0, 0), "UTC", null, null, null, null,
            EstimatedCost: 50m, EstimatedCostCurrencyCode: "XYZ");

        var response = await CreateTravelerClient().PutAsJsonAsync(
            $"/api/email-ingestion/drafts/{draftId}", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = (await response.Content.ReadFromJsonAsync<ApiError>(Web))!;
        Assert.Equal("estimatedCostCurrencyCode", error.Details!["field"]);
        Assert.Null(Assert.Single(_factory.Drafts.Rows).EstimatedCostCurrencyCode);
    }

    public void Dispose() => _factory.Dispose();
}
