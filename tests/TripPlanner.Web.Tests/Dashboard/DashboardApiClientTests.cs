using System.Net;
using System.Text;
using TripPlanner.Contracts.Dashboard;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Features.Dashboard;

namespace TripPlanner.Web.Tests.Dashboard;

public sealed class DashboardApiClientTests
{
    private sealed class RecordingHandler(HttpStatusCode status = HttpStatusCode.OK, string? body = null) : HttpMessageHandler
    {
        public string? RequestUri { get; private set; }
        public HttpMethod? Method { get; private set; }
        public CancellationToken CancellationToken { get; private set; }
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            RequestUri = request.RequestUri!.PathAndQuery;
            Method = request.Method;
            CancellationToken = cancellationToken;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body ?? "{\"generatedAtUtc\":\"2027-06-10T12:00:00+00:00\",\"nowTrip\":null,\"attention\":{\"draftCount\":0,\"unassignedItemCount\":0,\"unassignedTripCount\":0,\"firstUnassignedTripId\":null,\"firstUnassignedTripName\":null},\"otherTrips\":[],\"totalTripCount\":0}", Encoding.UTF8, "application/json")
            });
        }
    }

    private static DashboardApiClient Client(RecordingHandler handler)
        => new(new HttpClient(handler) { BaseAddress = new Uri("https://trip-planner.test") });

    [Fact]
    public async Task WithoutALimit_SendsNoQuery()
    {
        var handler = new RecordingHandler();

        await Client(handler).GetSummaryAsync();

        Assert.Equal("/api/dashboard/summary", handler.RequestUri);
        Assert.Equal(HttpMethod.Get, handler.Method);
    }

    [Theory]
    [InlineData(6, "/api/dashboard/summary?limit=6")]
    [InlineData(12, "/api/dashboard/summary?limit=12")]
    [InlineData(-3, "/api/dashboard/summary?limit=-3")]
    public async Task WithALimit_SendsInvariantDigits(int limit, string expected)
    {
        var handler = new RecordingHandler();

        await Client(handler).GetSummaryAsync(limit);

        Assert.Equal(expected, handler.RequestUri);
    }

    [Fact]
    public async Task TheCancellationTokenIsPassedToTheRequest()
    {
        var handler = new RecordingHandler();
        using var cancellation = new CancellationTokenSource();

        await Client(handler).GetSummaryAsync(ct: cancellation.Token);

        Assert.True(handler.CancellationToken.CanBeCanceled);
        Assert.Equal(1, handler.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ANonSuccessStatus_Throws_SoTheChallengeHandlerCanSeeIt(HttpStatusCode status)
    {
        var handler = new RecordingHandler(status, "{}");

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => Client(handler).GetSummaryAsync());

        Assert.Equal(status, ex.StatusCode);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("")]
    public async Task AnEmptyOrNullBody_IsAFailure_NotAnEmptyDashboard(string body)
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, body);

        await Assert.ThrowsAnyAsync<Exception>(() => Client(handler).GetSummaryAsync());
    }

    [Fact]
    public async Task EnumStringsAndTheNumericAccessLevel_RoundTrip()
    {
        const string body = """
            {
              "generatedAtUtc": "2027-03-14T23:00:00+00:00",
              "nowTrip": {
                "tripId": "7a0b8d6e-0000-4000-8000-000000000001",
                "name": "Tokyo spring",
                "startDate": "2027-03-15",
                "endDate": "2027-03-22",
                "referenceTimeZoneId": "Asia/Tokyo",
                "phase": "inProgress",
                "dayNumber": 1,
                "totalDays": 8,
                "daysUntilStart": null,
                "accessLevel": 1,
                "isOwner": false,
                "canAddItems": true,
                "plannedItemCount": 7,
                "nextUp": [
                  { "itemId": "c1f00000-0000-4000-8000-000000000002", "kind": "travelLeg", "typeKey": "flight", "title": "JFK to HND",
                    "startLocal": "2027-03-14T13:25:00", "startTimeZoneId": "America/New_York",
                    "startsAtUtc": "2027-03-14T17:25:00+00:00", "endsAtUtc": null }
                ]
              },
              "attention": { "draftCount": 3, "unassignedItemCount": 2, "unassignedTripCount": 1,
                             "firstUnassignedTripId": "7a0b8d6e-0000-4000-8000-000000000001", "firstUnassignedTripName": "Tokyo spring" },
              "otherTrips": [
                { "tripId": "7a0b8d6e-0000-4000-8000-000000000009", "name": "Lisbon", "startDate": "2027-05-02", "endDate": "2027-05-09",
                  "updatedAtUtc": "2027-03-01T12:00:00+00:00", "itemCount": 5, "accessLevel": 2, "isOwner": false, "description": null }
              ],
              "totalTripCount": 4
            }
            """;

        var summary = await Client(new RecordingHandler(HttpStatusCode.OK, body)).GetSummaryAsync();

        Assert.Equal(DashboardTripPhase.InProgress, summary.NowTrip!.Phase);
        Assert.Equal(TripAccessLevel.Collaborator, summary.NowTrip.AccessLevel);
        Assert.Equal(DashboardNextUpKind.TravelLeg, summary.NowTrip.NextUp[0].Kind);
        Assert.Null(summary.NowTrip.NextUp[0].EndsAtUtc);
        Assert.Equal(TripAccessLevel.Viewer, summary.OtherTrips[0].AccessLevel);
        Assert.Equal(3, summary.Attention.DraftCount);
        Assert.Equal(4, summary.TotalTripCount);
    }
}
