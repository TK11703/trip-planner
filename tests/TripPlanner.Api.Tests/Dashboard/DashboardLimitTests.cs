using Microsoft.Extensions.Primitives;
using TripPlanner.Api.Features.Dashboard;

namespace TripPlanner.Api.Tests.Dashboard;

public sealed class DashboardLimitTests
{
    [Fact]
    public void Absent_GivesDefault()
    {
        Assert.True(DashboardLimit.TryParse(StringValues.Empty, out var limit));
        Assert.Equal(6, limit);
    }

    [Theory]
    [InlineData("0", 6)]
    [InlineData("-5", 6)]
    [InlineData("1", 1)]
    [InlineData("6", 6)]
    [InlineData("12", 12)]
    [InlineData("13", 12)]
    [InlineData("99999999999", 12)]
    [InlineData("-99999999999", 6)]
    [InlineData("+6", 6)]
    [InlineData("+13", 12)]
    [InlineData("007", 7)]
    public void WholeNumbers_AreCoerced(string value, int expected)
    {
        Assert.True(DashboardLimit.TryParse(new StringValues(value), out var limit));
        Assert.Equal(expected, limit);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("1.5")]
    [InlineData("6,7")]
    [InlineData(" 6")]
    [InlineData("6 ")]
    [InlineData("0x10")]
    [InlineData("+")]
    [InlineData("-")]
    [InlineData("--6")]
    [InlineData("６")]
    public void NonIntegers_AreFailures_NotExceptions(string value)
    {
        Assert.False(DashboardLimit.TryParse(new StringValues(value), out _));
    }

    [Fact]
    public void RepeatedValues_AreAFailure()
    {
        Assert.False(DashboardLimit.TryParse(new StringValues(new[] { "6", "7" }), out _));
        Assert.False(DashboardLimit.TryParse(new StringValues(new[] { "6", "6" }), out _));
    }
}
