using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Api.Tests.Infrastructure;
using TripPlanner.Contracts.Common;

namespace TripPlanner.Api.Tests.Dashboard;

public sealed class FixedClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow => now;
}

public static class DashboardTestSupport
{
    /// <summary>A client authenticated as <paramref name="userId"/>. With <paramref name="now"/> the API's clock is fixed;
    /// without it the real clock is used.</summary>
    public static HttpClient CreateClient(PostgresApiFactory factory, string userId, string? email = null, DateTimeOffset? now = null)
    {
        var host = now is null
            ? factory
            : factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IClock>();
                services.AddSingleton<IClock>(new FixedClock(now.Value));
            }));

        var client = host.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestUserHeader, userId);
        client.DefaultRequestHeaders.Add(TestAuthHandler.TestScopeHeader, "access_as_user");
        if (email is not null) client.DefaultRequestHeaders.Add(TestAuthHandler.TestEmailHeader, email);
        return client;
    }

    public static string NewUser(string prefix = "dash") => $"{prefix}-{Guid.NewGuid():N}";

    public static string NewEmail() => $"traveler-{Guid.NewGuid():N}@example.test";

    public static string FindRepositoryFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate)) return candidate;
            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find '{relativePath}' above '{AppContext.BaseDirectory}'.");
    }
}
