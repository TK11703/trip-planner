using Bunit;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Trips;
using TripPlanner.Web.Features.Trips;
using Xunit;

namespace TripPlanner.Web.Tests.Home;

// The RecentTripsList cases that lived here moved to Dashboard/DashboardViewStateTests and
// Dashboard/HomePageTests when the Home page became the dashboard (feature 048). The TripCard and
// TripApiClient cases stay.
public class RecentTripsComponentTests : BunitContext
{
    [Fact]
    public void TripCard_WithoutDescription_ShowsPlaceholder()
    {
        var trip = new TripSummary(Guid.NewGuid(), "Paris planning", new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6), DateTimeOffset.UtcNow, 2);

        var cut = Render<TripCard>(parameters => parameters.Add(p => p.Trip, trip));

        Assert.Equal("No description yet.", cut.Find(".trip-card-description").TextContent);
        Assert.Contains("2 itinerary items", cut.Markup);
        Assert.DoesNotContain("Owned", cut.Markup);
    }

    [Fact]
    public async Task TripApiClient_UsesSuppliedHttpClientForDetailAndMutations()
    {
        var tripId = Guid.NewGuid();
        var handler = new RecordingHttpHandler();
        var api = new TripApiClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.example.test") });

        await api.GetTripsAsync(2, 5);
        await api.GetDetailAsync(tripId);
        await api.CreateAsync(new CreateTripRequest("Owner trip", null, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6)));
        await api.UpdateAsync(tripId, new UpdateTripRequest("Owner trip", null, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6)));

        Assert.Collection(handler.Requests,
            request =>
            {
                Assert.Equal(HttpMethod.Get, request.Method);
                Assert.Equal("/api/trips", request.RequestUri!.AbsolutePath);
                Assert.Equal("?page=2&pageSize=5", request.RequestUri.Query);
            },
            request =>
            {
                Assert.Equal(HttpMethod.Get, request.Method);
                Assert.Equal($"/api/trips/{tripId}", request.RequestUri!.AbsolutePath);
            },
            request =>
            {
                Assert.Equal(HttpMethod.Post, request.Method);
                Assert.Equal("/api/trips", request.RequestUri!.AbsolutePath);
            },
            request =>
            {
                Assert.Equal(HttpMethod.Put, request.Method);
                Assert.Equal($"/api/trips/{tripId}", request.RequestUri!.AbsolutePath);
            });
    }

    private sealed class RecordingHttpHandler : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            var responseJson = request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/trips"
                ? """{"trips":[],"page":2,"pageSize":5,"totalCount":0}"""
                : request.Method == HttpMethod.Get
                ? """{"tripId":"00000000-0000-0000-0000-000000000001","name":"Owner trip","description":null,"startDate":"2026-09-01","endDate":"2026-09-06","createdAtUtc":"2026-01-01T00:00:00+00:00","updatedAtUtc":"2026-01-01T00:00:00+00:00","legs":[],"trackedItems":[]}"""
                : """{"tripId":"00000000-0000-0000-0000-000000000001","name":"Owner trip","description":null,"startDate":"2026-09-01","endDate":"2026-09-06"}""";

            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(responseJson, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }
}
