using TripPlanner.Contracts.Common;

namespace TripPlanner.Api.Tests.Dashboard;

public sealed class DashboardQueryLimitsTests
{
    [Theory]
    [InlineData(int.MinValue, 6)]
    [InlineData(-5, 6)]
    [InlineData(0, 6)]
    [InlineData(1, 1)]
    [InlineData(6, 6)]
    [InlineData(12, 12)]
    [InlineData(13, 12)]
    [InlineData(int.MaxValue, 12)]
    public void CoerceDashboardTripLimit_AppliesDefaultAndCap(int requested, int expected)
    {
        Assert.Equal(expected, QueryLimits.CoerceDashboardTripLimit(requested));
    }
}
