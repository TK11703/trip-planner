using TripPlanner.Api.Features.Trips;
using TripPlanner.Api.Features.Dashboard;
using TripPlanner.Api.Features.TripItems;
using TripPlanner.Api.Features.TripMaps;
using TripPlanner.Api.Features.TripSharing;
using TripPlanner.Api.Features.ThemePreferences;
using TripPlanner.Api.Features.UserProfiles;
using TripPlanner.Api.Features.Notifications;
using TripPlanner.Api.Features.Places;
using TripPlanner.Api.Features.EmailIngestion;
using TripPlanner.Api.Features.TripDataChat;
using TripPlanner.Api.Features.FavoriteDestinations;
using TripPlanner.Api.Features.TripUpdates;
using TripPlanner.Api.Features.Currencies;
using TripPlanner.Contracts.Audit;
using TripPlanner.Database.Audit;
using TripPlanner.Database.Initialization;

namespace TripPlanner.Api.Extensions;

public static partial class WebApplicationExtensions
{
    public static WebApplication UseTripPlannerApi(this WebApplication app)
    {
        app.MapDefaultEndpoints();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.Use(async (context, next) =>
        {
            await next();

            if ((context.Response.StatusCode == StatusCodes.Status401Unauthorized
                    || context.Response.StatusCode == StatusCodes.Status403Forbidden)
                && context.Request.Path.StartsWithSegments("/api/trips"))
            {
                await RecordDeniedAccessOutcomeAsync(context);
            }
        });
        app.UseAuthorization();
        app.UseRateLimiter();

        app.MapTripEndpoints();
        app.MapDashboardEndpoints();
        app.MapCurrencyConversionEndpoints();
        app.MapTripUpdateEndpoints();
        app.MapTripItemEndpoints();
        app.MapTripMapEndpoints();
        app.MapTripSharingEndpoints();
        app.MapThemePreferenceEndpoints();
        app.MapUserProfileEndpoints();
        app.MapNotificationEndpoints();
        app.MapPlaceEndpoints();
        app.MapEmailIngestionEndpoints(app.Environment);
        app.MapTripDataChat();
        app.MapFavoriteDestinationEndpoints();

        return app;
    }

    public static async Task<WebApplication> InitializeDatabaseAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        using var scope = app.Services.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
        var state = app.Services.GetRequiredService<DatabaseMigrationState>();
        // Recorded against each migration so a schema change can be traced back to a release.
        var releaseId = app.Configuration["ReleaseId"] ?? "unknown";

        try
        {
            await initializer.InitializeAsync(scope.ServiceProvider, releaseId, cancellationToken);
            state.MarkCompleted();
        }
        catch
        {
            // Readiness stays unhealthy so Container Apps holds the revision out of traffic.
            state.MarkFailed();
            throw;
        }

        return app;
    }

    private static async Task RecordDeniedAccessOutcomeAsync(HttpContext context)
    {
        try
        {
            using var scope = context.RequestServices.CreateScope();
            var audit = scope.ServiceProvider.GetRequiredService<IAuditRepository>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("TripPlanner.Api.SecurityAudit");

            var resourceId = context.Request.RouteValues.TryGetValue("tripId", out var value) ? value?.ToString() : null;
            var result = context.User.Identity?.IsAuthenticated == true ? AuditResults.Denied : AuditResults.Unauthenticated;
            await audit.RecordAsync(
                userId: null,
                operation: AuditOperations.AccessDenied,
                resourceType: "trip",
                resourceId: resourceId,
                result: result,
                occurredAtUtc: DateTimeOffset.UtcNow,
                cancellationToken: context.RequestAborted);
        }
        catch (Exception ex)
        {
            var logger = context.RequestServices.GetService<ILoggerFactory>()?.CreateLogger("TripPlanner.Api.SecurityAudit");
            if (logger is not null)
            {
                LogAuditRecordFailed(logger, ex);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Unable to record denied protected-data access outcome.")]
    private static partial void LogAuditRecordFailed(ILogger logger, Exception exception);
}
