using TripPlanner.Web.Features.EntryPages;

namespace TripPlanner.Web.Tests.EntryPages;

public sealed class EntryPageUrlsSharedTests
{
    [Fact]
    public void SharedListBuildsCanonicalBoundedPageUrls()
    {
        Assert.Equal("/trips?scope=shared", EntryPageUrls.SharedList());
        Assert.Equal("/trips?page=2&pageSize=24&scope=shared", EntryPageUrls.SharedList(2, 24));
        Assert.Equal("/trips?page=100000&pageSize=100&scope=shared", EntryPageUrls.SharedList(int.MaxValue, 500));
    }

    [Theory]
    [InlineData("/shared", "/shared")]
    [InlineData("/shared?page=2&pageSize=24", "/shared?page=2&pageSize=24")]
    [InlineData("/shared?page=100001", "/trips")]
    [InlineData("/shared?page=2&page=3", "/trips")]
    [InlineData("/shared?unknown=x", "/trips")]
    [InlineData("//evil.example/shared", "/trips")]
    [InlineData("/%73hared", "/trips")]
    public void SharedReturnPathIsAcceptedOnlyWhenCanonicalAndBounded(string candidate, string expected)
        => Assert.Equal(expected, EntryPageUrls.NormalizeReturnUrl(candidate));

    [Fact]
    public void SharedFallbackIsValidatedAndPreservedOnlyWhenCanonical()
    {
        Assert.Equal("/shared?page=2&pageSize=24", EntryPageUrls.NormalizeReturnUrl("https://outside.test", "/shared?page=2&pageSize=24"));
        Assert.Equal("/trips", EntryPageUrls.NormalizeReturnUrl("https://outside.test", "/shared?pageSize=24&page=2"));
        Assert.Equal("/trips", EntryPageUrls.NormalizeReturnUrl("https://outside.test", "/shared?page=100001"));
    }
}
