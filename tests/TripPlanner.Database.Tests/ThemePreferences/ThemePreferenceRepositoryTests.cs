using TripPlanner.Contracts.Theme;
using TripPlanner.Database.Sql;
using TripPlanner.Database.ThemePreferences;
using TripPlanner.Database.Tests.Infrastructure;
using Xunit;

namespace TripPlanner.Database.Tests.ThemePreferences;

/// <summary>
/// A theme preference belongs to exactly one traveler, and saving again replaces rather than
/// accumulates. Both claims are about what the table enforces, so both are checked against a
/// real PostgreSQL instance.
/// </summary>
[Trait("Category", "DatabaseIntegration")]
[Collection(SharedPostgres.Name)]
public class ThemePreferenceRepositoryTests
{
    private readonly ThemePreferenceRepository _repository;
    private readonly string _connectionString;

    public ThemePreferenceRepositoryTests(PostgresFixture fixture)
    {
        _connectionString = fixture.ConnectionString;
        _repository = new ThemePreferenceRepository(
            new StubConnectionFactory(fixture.ConnectionString), new SqlFileProvider());
    }

    private static string NewTraveler() => $"traveler-{Guid.NewGuid():N}";

    [Fact]
    public async Task Upsert_PersistsOnePreferencePerTraveler()
    {
        var traveler = NewTraveler();
        var now = DateTimeOffset.UtcNow;

        var first = await _repository.UpsertAsync(traveler, ThemeMode.Dark, now);
        Assert.Equal(ThemeMode.Dark, first.ThemeMode);

        // Saving again is a correction, not a second opinion.
        var second = await _repository.UpsertAsync(traveler, ThemeMode.Light, now.AddMinutes(5));

        Assert.Equal(ThemeMode.Light, second.ThemeMode);
        Assert.Equal(traveler, second.TravelerId);

        var read = await _repository.GetAsync(traveler);
        Assert.NotNull(read);
        Assert.Equal(ThemeMode.Light, read!.ThemeMode);
    }

    [Fact]
    public async Task Get_ReturnsOnlyRequestedTravelerPreference()
    {
        var mine = NewTraveler();
        var theirs = NewTraveler();

        await _repository.UpsertAsync(mine, ThemeMode.Dark, DateTimeOffset.UtcNow);
        await _repository.UpsertAsync(theirs, ThemeMode.Light, DateTimeOffset.UtcNow);

        Assert.Equal(ThemeMode.Dark, (await _repository.GetAsync(mine))!.ThemeMode);
        Assert.Equal(ThemeMode.Light, (await _repository.GetAsync(theirs))!.ThemeMode);
    }

    [Fact]
    public async Task Get_ReturnsNullForATravelerWhoNeverChose()
    {
        Assert.Null(await _repository.GetAsync(NewTraveler()));
    }

    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    [InlineData(ThemeMode.System)]
    public async Task Upsert_RoundTripsEveryMode(ThemeMode mode)
    {
        var traveler = NewTraveler();

        var saved = await _repository.UpsertAsync(traveler, mode, DateTimeOffset.UtcNow);

        Assert.Equal(mode, saved.ThemeMode);
        Assert.Equal(mode, (await _repository.GetAsync(traveler))!.ThemeMode);
    }

    [Fact]
    public async Task Upsert_CanMoveFromAFixedModeBackToSystem()
    {
        var traveler = NewTraveler();
        await _repository.UpsertAsync(traveler, ThemeMode.Dark, DateTimeOffset.UtcNow);

        var back = await _repository.UpsertAsync(traveler, ThemeMode.System, DateTimeOffset.UtcNow.AddMinutes(1));

        Assert.Equal(ThemeMode.System, back.ThemeMode);
    }

    [Fact]
    public async Task TableRejectsAModeOutsideLightDarkAndSystem()
    {
        await using var connection = await new StubConnectionFactory(_connectionString).CreateOpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO theme_preferences (traveler_id, theme_mode) VALUES (@id, 'sepia')";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "id";
        parameter.Value = NewTraveler();
        command.Parameters.Add(parameter);

        var failure = await Assert.ThrowsAnyAsync<Npgsql.PostgresException>(() => command.ExecuteNonQueryAsync());

        Assert.Equal(Npgsql.PostgresErrorCodes.CheckViolation, failure.SqlState);
    }
}
