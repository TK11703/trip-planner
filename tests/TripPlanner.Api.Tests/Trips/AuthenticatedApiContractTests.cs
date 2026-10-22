using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Api.Security;
using TripPlanner.Contracts.Audit;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;
using TripPlanner.Database.Audit;
using TripPlanner.Database.TripItems;
using TripPlanner.Database.Trips;
using TripPlanner.Database.TripSharing;
using Xunit;

namespace TripPlanner.Api.Tests.Trips;

public class AuthenticatedApiContractTests : IClassFixture<TestApiFactory>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AuthenticatedApiContractTests(TestApiFactory factory)
    {
        _factory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ITripReadRepository>();
            services.RemoveAll<ITripCommandRepository>();
            services.RemoveAll<ITripItemRepository>();
            services.RemoveAll<IAuditRepository>();
            services.RemoveAll<ITripAccessResolver>();
            services.AddSingleton<FakeTripStore>();
            services.AddSingleton<ITripReadRepository>(sp => sp.GetRequiredService<FakeTripStore>());
            services.AddSingleton<ITripCommandRepository>(sp => sp.GetRequiredService<FakeTripStore>());
            services.AddSingleton<ITripItemRepository, EmptyTripItemRepository>();
            services.AddSingleton<InMemoryAuditRepository>();
            services.AddSingleton<IAuditRepository>(sp => sp.GetRequiredService<InMemoryAuditRepository>());
            services.AddSingleton<ITripAccessResolver>(sp => new FakeOwnerAccessResolver(sp.GetRequiredService<FakeTripStore>().SeedTripId));
        }));
    }

    [Fact]
    public async Task ValidScopedToken_CanGetRecentTrips()
    {
        var client = CreateAuthenticatedClient();

        var trips = await client.GetFromJsonAsync<TripSummary[]>("/api/trips/recent");

        Assert.NotNull(trips);
        Assert.Single(trips!);
        Assert.Equal(TestUsers.UserA, _factory.Services.GetRequiredService<FakeTripStore>().LastReadOwnerUserId);
    }

    [Fact]
    public async Task ValidScopedToken_CanGetPaginatedTripsForCurrentUser()
    {
        var client = CreateAuthenticatedClient();

        var trips = await client.GetFromJsonAsync<TripListResponse>("/api/trips?page=2&pageSize=5");

        Assert.NotNull(trips);
        Assert.Equal(2, trips!.Page);
        Assert.Equal(5, trips.PageSize);
        Assert.Single(trips.Trips);
        Assert.Equal(TestUsers.UserA, _factory.Services.GetRequiredService<FakeTripStore>().LastReadOwnerUserId);
    }

    [Fact]
    public async Task OwnedScopeCoercesPaginationAndForwardsRepositoryAuditAndCancellation()
    {
        var client = CreateAuthenticatedClient();
        using var cancellation = new CancellationTokenSource();

        using var response = await client.GetAsync("/api/trips?scope=owned&page=0&pageSize=100", cancellation.Token);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<TripListResponse>();
        Assert.NotNull(result);
        Assert.Equal(1, result.Page);
        Assert.Equal(50, result.PageSize);

        var store = _factory.Services.GetRequiredService<FakeTripStore>();
        Assert.Equal(TripListScope.Owned, store.LastScope);
        Assert.Equal(TestUsers.UserA, store.LastReadOwnerUserId);
        Assert.Equal(1, store.LastPage);
        Assert.Equal(50, store.LastPageSize);
        Assert.True(store.LastCancellationToken.CanBeCanceled);

        var audit = _factory.Services.GetRequiredService<InMemoryAuditRepository>();
        Assert.Equal(TestUsers.UserA, audit.LastUserId);
        Assert.Equal(AuditOperations.TripRead, audit.LastOperation);
        Assert.Equal(AuditResults.Success, audit.LastResult);
        Assert.True(audit.LastCancellationToken.CanBeCanceled);
    }

    [Fact]
    public async Task InvalidScopeIsRejectedBeforeRepositoryAccess()
    {
        var client = CreateAuthenticatedClient();
        var store = _factory.Services.GetRequiredService<FakeTripStore>();
        var callsBefore = store.ReadCallCount;

        using var response = await client.GetAsync("/api/trips?scope=unknown");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(callsBefore, store.ReadCallCount);
    }

    [Fact]
    public async Task ValidScopedToken_CanCreateTripForCurrentUser()
    {
        var client = CreateAuthenticatedClient();
        var request = new CreateTripRequest("Owner trip", null, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6));

        var response = await client.PostAsJsonAsync("/api/trips", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(TestUsers.UserA, _factory.Services.GetRequiredService<FakeTripStore>().LastWriteOwnerUserId);
    }

    [Fact]
    public async Task ValidScopedToken_CanUpdateTripForCurrentUser()
    {
        var client = CreateAuthenticatedClient();
        var tripId = _factory.Services.GetRequiredService<FakeTripStore>().SeedTripId;
        var request = new UpdateTripRequest("Updated owner trip", null, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6));

        var response = await client.PutAsJsonAsync($"/api/trips/{tripId}", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(TestUsers.UserA, _factory.Services.GetRequiredService<FakeTripStore>().LastWriteOwnerUserId);
    }

    [Fact]
    public async Task MissingScope_IsDenied()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, TestUsers.UserA);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestScopeHeader, "user.read");

        var response = await client.GetAsync("/api/trips/recent");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, TestUsers.UserA);
        return client;
    }

    private sealed class FakeTripStore : ITripReadRepository, ITripCommandRepository
    {
        public Guid SeedTripId { get; } = Guid.NewGuid();
        public string? LastReadOwnerUserId { get; private set; }
        public string? LastWriteOwnerUserId { get; private set; }
        public TripListScope? LastScope { get; private set; }
        public int LastPage { get; private set; }
        public int LastPageSize { get; private set; }
        public int ReadCallCount { get; private set; }
        public CancellationToken LastCancellationToken { get; private set; }

        public Task<TripListResponse> GetPageAsync(string ownerUserId, string? callerEmail, int page, int pageSize, CancellationToken cancellationToken)
        {
            LastReadOwnerUserId = ownerUserId;
            LastPage = page;
            LastPageSize = pageSize;
            LastCancellationToken = cancellationToken;
            ReadCallCount++;
            IReadOnlyList<TripSummary> result = new[]
            {
                new TripSummary(SeedTripId, "Owner trip", new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6), DateTimeOffset.UtcNow, 0)
            };
            return Task.FromResult(new TripListResponse(result, page, pageSize, result.Count));
        }

        public Task<TripListResponse> GetScopedPageAsync(string ownerUserId, string? callerEmail, TripListScope scope, int page, int pageSize, CancellationToken cancellationToken)
        {
            LastScope = scope;
            return GetPageAsync(ownerUserId, callerEmail, page, pageSize, cancellationToken);
        }

        public Task<IReadOnlyList<TripSummary>> GetRecentAsync(string ownerUserId, int limit, CancellationToken cancellationToken)
        {
            LastReadOwnerUserId = ownerUserId;
            IReadOnlyList<TripSummary> result = new[]
            {
                new TripSummary(SeedTripId, "Owner trip", new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6), DateTimeOffset.UtcNow, 0)
            };
            return Task.FromResult(result);
        }

        public Task<TripDetail?> GetDetailAsync(string ownerUserId, Guid tripId, CancellationToken cancellationToken)
        {
            LastReadOwnerUserId = ownerUserId;
            TripDetail? result = tripId == SeedTripId
                ? new TripDetail(SeedTripId, "Owner trip", null, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, Array.Empty<TripLegDto>(), Array.Empty<TrackedItemDto>())
                : null;
            return Task.FromResult(result);
        }

        public Task<Guid> InsertAsync(string ownerUserId, CreateTripRequest request, DateTimeOffset nowUtc, CancellationToken cancellationToken)
        {
            LastWriteOwnerUserId = ownerUserId;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task<TripUpdateResult> UpdateAsync(string ownerUserId, Guid tripId, UpdateTripRequest request, CancellationToken cancellationToken)
        {
            LastWriteOwnerUserId = ownerUserId;
            return Task.FromResult(new TripUpdateResult(tripId == SeedTripId ? 1 : 0, false, request.CurrencyCode));
        }

        public Task<int> DeleteAsync(string ownerUserId, Guid tripId, CancellationToken cancellationToken)
        {
            LastWriteOwnerUserId = ownerUserId;
            return Task.FromResult(tripId == SeedTripId ? 1 : 0);
        }
    }

    private sealed class EmptyTripItemRepository : ITripItemRepository
    {
        public Task<IReadOnlyList<TripLegDto>> GetLegsAsync(string ownerUserId, Guid tripId, CancellationToken ct) => Task.FromResult<IReadOnlyList<TripLegDto>>(Array.Empty<TripLegDto>());
        public Task<IReadOnlyList<TrackedItemDto>> GetTrackedItemsAsync(string ownerUserId, Guid tripId, CancellationToken ct) => Task.FromResult<IReadOnlyList<TrackedItemDto>>(Array.Empty<TrackedItemDto>());
        public Task<TripLegDefaultsResponse?> GetLegDefaultsAsync(string ownerUserId, Guid tripId, CancellationToken ct) => Task.FromResult<TripLegDefaultsResponse?>(new TripLegDefaultsResponse("UTC", "UTC", "profile"));
        public Task<Guid?> CreateLegAsync(string ownerUserId, Guid tripId, CreateTripLegRequest request, DateTimeOffset nowUtc, CancellationToken ct) => Task.FromResult<Guid?>(Guid.NewGuid());
        public Task<int> UpdateLegAsync(string ownerUserId, Guid tripId, Guid tripLegId, UpdateTripLegRequest request, CancellationToken ct) => Task.FromResult(1);
        public Task<int> DeleteLegAsync(string ownerUserId, Guid tripId, Guid tripLegId, CancellationToken ct) => Task.FromResult(1);
        public Task<Guid?> CreateTrackedItemAsync(string ownerUserId, Guid tripId, CreateTrackedItemRequest request, DateTimeOffset nowUtc, CancellationToken ct) => Task.FromResult<Guid?>(Guid.NewGuid());
        public Task<int> UpdateTrackedItemAsync(string ownerUserId, Guid tripId, Guid trackedItemId, UpdateTrackedItemRequest request, CancellationToken ct) => Task.FromResult(1);
        public Task<int> DeleteTrackedItemAsync(string ownerUserId, Guid tripId, Guid trackedItemId, CancellationToken ct) => Task.FromResult(1);
        public Task<int> CountItemsForLegAsync(string ownerUserId, Guid tripId, Guid tripLegId, CancellationToken ct) => Task.FromResult(0);
    }

    private sealed class InMemoryAuditRepository : IAuditRepository
    {
        public string? LastUserId { get; private set; }
        public string? LastOperation { get; private set; }
        public string? LastResult { get; private set; }
        public CancellationToken LastCancellationToken { get; private set; }

        public Task RecordAsync(string? userId, string operation, string resourceType, string? resourceId, string result, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken)
        {
            LastUserId = userId;
            LastOperation = operation;
            LastResult = result;
            LastCancellationToken = cancellationToken;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeOwnerAccessResolver : ITripAccessResolver
    {
        private readonly Guid _seedTripId;
        public FakeOwnerAccessResolver(Guid seedTripId) => _seedTripId = seedTripId;

        public Task<TripAccess?> ResolveAsync(string callerUserId, Guid tripId, CancellationToken ct)
            => Task.FromResult(tripId == _seedTripId ? new TripAccess(callerUserId, TripAccessLevel.Owner) : null);
    }
}
