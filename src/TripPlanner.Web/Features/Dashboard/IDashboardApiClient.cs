using System.Globalization;
using System.Net.Http.Json;
using TripPlanner.Contracts.Dashboard;

namespace TripPlanner.Web.Features.Dashboard;

public interface IDashboardApiClient
{
    /// <summary>One request for everything Home needs. A non-success status throws, so a lost or stale token can be
    /// handed to the challenge handler; an empty body is a failure, not an empty dashboard.</summary>
    Task<DashboardSummaryResponse> GetSummaryAsync(int? limit = null, CancellationToken ct = default);
}

public sealed class DashboardApiClient : IDashboardApiClient
{
    private readonly HttpClient _http;

    public DashboardApiClient(HttpClient http) => _http = http;

    public async Task<DashboardSummaryResponse> GetSummaryAsync(int? limit = null, CancellationToken ct = default)
    {
        var path = limit is { } value
            ? $"/api/dashboard/summary?limit={value.ToString(CultureInfo.InvariantCulture)}"
            : "/api/dashboard/summary";

        using var response = await _http.GetAsync(path, ct);
        response.EnsureSuccessStatusCode();
        var summary = await response.Content.ReadFromJsonAsync<DashboardSummaryResponse>(cancellationToken: ct);
        return summary ?? throw new InvalidOperationException("The dashboard summary response was empty.");
    }
}
