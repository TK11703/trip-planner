using System.Net;
using TripPlanner.Web.Features.Trips;

namespace TripPlanner.Web.Tests.Trips;

public sealed class TripApiClientScopeTests
{
    [Theory]
    [InlineData(true, "/api/trips?scope=owned&page=3&pageSize=25")]
    [InlineData(false, "/api/trips?scope=shared&page=3&pageSize=25")]
    public async Task ScopedMethodsSendCanonicalScopeAndForwardPagination(bool owned, string expected)
    {
        var handler = new RecordingHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://trip-planner.test") };
        var client = new TripApiClient(http);
        using var cancellation = new CancellationTokenSource();

        if (owned)
        {
            await client.GetOwnedTripsAsync(3, 25, cancellation.Token);
        }
        else
        {
            await client.GetSharedTripsAsync(3, 25, cancellation.Token);
        }

        Assert.Equal(expected, handler.RequestUri);
        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.True(handler.CancellationToken.CanBeCanceled);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string? RequestUri { get; private set; }
        public HttpMethod? Method { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri!.PathAndQuery;
            Method = request.Method;
            CancellationToken = cancellationToken;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"trips\":[],\"page\":3,\"pageSize\":25,\"totalCount\":0}")
            });
        }
    }
}
