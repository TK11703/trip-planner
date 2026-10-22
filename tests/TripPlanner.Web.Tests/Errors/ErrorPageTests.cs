using System.Diagnostics;
using Bunit;
using Microsoft.AspNetCore.Http;
using TripPlanner.Web.Components.Pages;

namespace TripPlanner.Web.Tests.Errors;

public class ErrorPageTests : BunitContext
{
    [Fact]
    public void ErrorPage_RendersRecoveryContentCenteredAcrossAllColumns()
    {
        var cut = Render<Error>();

        Assert.Equal("Internal Server Error", cut.Find("#server-error-heading").TextContent);
        Assert.Equal("500", cut.Find("[aria-label='Error 500']").TextContent);
        Assert.Equal("/", cut.Find("a.btn-primary").GetAttribute("href"));
        var panel = cut.Find("section[aria-labelledby='server-error-heading']");
        Assert.Contains("col-12", panel.ClassList);
        Assert.DoesNotContain("col-lg-6", panel.ClassList);
        Assert.Contains("align-items-center", panel.ClassList);
        Assert.Contains("justify-content-center", panel.ClassList);
        Assert.Contains("Please try again later.", cut.Markup);
        Assert.DoesNotContain("Development Mode", cut.Markup);
        Assert.DoesNotContain("ASPNETCORE_ENVIRONMENT", cut.Markup);
    }

    [Theory]
    [InlineData("request-123")]
    [InlineData("")]
    public void ErrorPage_UsesHttpRequestIdWhenNoActivity(string requestId)
    {
        var previousActivity = Activity.Current;
        Activity.Current = null;
        try
        {
            var context = new DefaultHttpContext { TraceIdentifier = requestId };
            var cut = Render<Error>(parameters => parameters.AddCascadingValue<HttpContext>(context));

            if (string.IsNullOrEmpty(requestId))
            {
                Assert.Empty(cut.FindAll(".error-request-id"));
            }
            else
            {
                Assert.Equal(requestId, cut.Find(".error-request-id code").TextContent);
            }
        }
        finally
        {
            Activity.Current = previousActivity;
        }
    }

    [Fact]
    public void ErrorPage_PrefersActivityIdOverHttpRequestId()
    {
        using var activity = new Activity("ErrorPageTest").Start();
        var context = new DefaultHttpContext { TraceIdentifier = "http-request-id" };

        var cut = Render<Error>(parameters => parameters.AddCascadingValue<HttpContext>(context));

        Assert.Equal(activity.Id, cut.Find(".error-request-id code").TextContent);
        Assert.DoesNotContain("http-request-id", cut.Markup);
    }
}
