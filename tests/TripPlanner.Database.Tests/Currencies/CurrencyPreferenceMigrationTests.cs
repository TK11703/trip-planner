using Dapper;
using Npgsql;
using TripPlanner.Database.Connections;
using TripPlanner.Database.Initialization;
using TripPlanner.Database.Sql;
using TripPlanner.Database.Tests.Infrastructure;
using TripPlanner.Database.Trips;

namespace TripPlanner.Database.Tests.Currencies;

[Trait("Category", "DatabaseIntegration")]
public sealed class CurrencyPreferenceMigrationTests(MigrationFixture fixture) : IClassFixture<MigrationFixture>
{
    private const string MigrationName = "028_currency_preferences_and_inbox_cost_currency.sql";

    [Fact]
    public async Task UpgradeDefaultsLegacyPreferencesAndDraftEstimateCurrencyToUsd()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var sql = new SqlFileProvider();
        var beforeCurrencyMigration = new StubSqlFileProvider();

        foreach (var (name, body) in sql.GetAllInDirectory("Schema").Where(script =>
                     !string.Equals(script.Name, MigrationName, StringComparison.Ordinal)))
        {
            beforeCurrencyMigration.AddSchemaScript(name, body);
        }

        var initializer = new DatabaseInitializer();
        await initializer.InitializeAsync(BuildServices(connectionString, beforeCurrencyMigration), "before-currency");

        var userId = $"currency-{Guid.NewGuid():N}";
        var tripId = Guid.NewGuid();
        var emailId = Guid.NewGuid();
        var pricedDraftId = Guid.NewGuid();
        var unpricedDraftId = Guid.NewGuid();

        await using (var connection = new NpgsqlConnection(connectionString))
        {
            await connection.OpenAsync();
            await connection.ExecuteAsync(
                """
                INSERT INTO users (user_id, display_name, email)
                VALUES (@UserId, 'Currency migration', 'currency@example.test');

                INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
                VALUES (@TripId, @UserId, 'Currency migration', DATE '2026-10-21', DATE '2026-10-22');

                INSERT INTO inbox_emails (
                    inbox_email_id, user_id, sender, subject, body_text, received_at, parse_status, dedupe_hash)
                VALUES (@EmailId, @UserId, 'sender@example.test', 'Estimate', 'Body', now(), 'parsed', @Hash);

                INSERT INTO parsed_item_drafts (
                    parsed_item_draft_id, inbox_email_id, user_id, estimated_cost)
                VALUES
                    (@PricedDraftId, @EmailId, @UserId, 45.67),
                    (@UnpricedDraftId, @EmailId, @UserId, NULL);
                """,
                new
                {
                    UserId = userId,
                    TripId = tripId,
                    EmailId = emailId,
                    Hash = Guid.NewGuid().ToString(),
                    PricedDraftId = pricedDraftId,
                    UnpricedDraftId = unpricedDraftId
                });
        }

        await initializer.InitializeAsync(BuildServices(connectionString, sql), "currency");
        await initializer.InitializeAsync(BuildServices(connectionString, sql), "currency-restart");

        await using var migrated = new NpgsqlConnection(connectionString);
        await migrated.OpenAsync();

        Assert.Equal("USD", await migrated.QuerySingleAsync<string>(
            "SELECT default_currency_code FROM users WHERE user_id = @UserId",
            new { UserId = userId }));
        Assert.Equal("USD", await migrated.QuerySingleAsync<string>(
            "SELECT currency_code FROM trips WHERE trip_id = @TripId",
            new { TripId = tripId }));
        Assert.Equal("USD", await migrated.QuerySingleAsync<string>(
            "SELECT estimated_cost_currency_code FROM parsed_item_drafts WHERE parsed_item_draft_id = @DraftId",
            new { DraftId = pricedDraftId }));
        Assert.Null(await migrated.QuerySingleAsync<string?>(
            "SELECT estimated_cost_currency_code FROM parsed_item_drafts WHERE parsed_item_draft_id = @DraftId",
            new { DraftId = unpricedDraftId }));
        Assert.Equal(45.67m, await migrated.QuerySingleAsync<decimal>(
            "SELECT estimated_cost FROM parsed_item_drafts WHERE parsed_item_draft_id = @DraftId",
            new { DraftId = pricedDraftId }));
        var tripDetail = await new TripReadRepository(
                new StubConnectionFactory(connectionString),
                sql)
            .GetDetailAsync(userId, tripId, CancellationToken.None);
        Assert.Equal("USD", tripDetail!.CurrencyCode);

        var newUserId = $"currency-{Guid.NewGuid():N}";
        var newTripId = Guid.NewGuid();
        var newEmailId = Guid.NewGuid();
        var newDraftId = Guid.NewGuid();
        await migrated.ExecuteAsync(
            """
            INSERT INTO users (user_id, display_name, email)
            VALUES (@UserId, 'New currency user', 'new-currency@example.test');

            INSERT INTO trips (trip_id, owner_user_id, name, start_date, end_date)
            VALUES (@TripId, @UserId, 'New currency trip', DATE '2026-10-21', DATE '2026-10-22');

            INSERT INTO inbox_emails (
                inbox_email_id, user_id, sender, subject, body_text, received_at, parse_status, dedupe_hash)
            VALUES (@EmailId, @UserId, 'sender@example.test', 'Unknown currency', 'Body', now(), 'parsed', @Hash);

            INSERT INTO parsed_item_drafts (
                parsed_item_draft_id, inbox_email_id, user_id, estimated_cost)
            VALUES (@DraftId, @EmailId, @UserId, 12.34);
            """,
            new
            {
                UserId = newUserId,
                TripId = newTripId,
                DraftId = newDraftId,
                EmailId = newEmailId,
                Hash = Guid.NewGuid().ToString()
            });
        Assert.Equal("USD", await migrated.QuerySingleAsync<string>(
            "SELECT default_currency_code FROM users WHERE user_id = @UserId",
            new { UserId = newUserId }));
        Assert.Equal("USD", await migrated.QuerySingleAsync<string>(
            "SELECT currency_code FROM trips WHERE trip_id = @TripId",
            new { TripId = newTripId }));
        Assert.Null(await migrated.QuerySingleAsync<string?>(
            "SELECT estimated_cost_currency_code FROM parsed_item_drafts WHERE parsed_item_draft_id = @DraftId",
            new { DraftId = newDraftId }));
    }

    private static IServiceProvider BuildServices(string connectionString, ISqlFileProvider sql) =>
        new StubServiceProvider(
            (typeof(IPostgresConnectionFactory), new StubConnectionFactory(connectionString)),
            (typeof(ISqlFileProvider), sql));
}
