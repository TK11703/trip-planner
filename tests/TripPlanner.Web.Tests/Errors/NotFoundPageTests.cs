using Bunit;
using TripPlanner.Web.Components.Pages;

namespace TripPlanner.Web.Tests.Errors;

public class NotFoundPageTests : BunitContext
{
    [Fact]
    public void NotFoundPage_RendersFriendlyMessageAndHomeLink()
    {
        var cut = Render<NotFound>();

        Assert.Equal("Page Not Found", cut.Find("#not-found-heading").TextContent);
        Assert.Equal("404", cut.Find("[aria-label='Error 404']").TextContent);
        Assert.Contains("wandered off the map", cut.Markup);
        Assert.Contains("doesn't exist or may have moved", cut.Markup);
        Assert.Equal("/", cut.Find("a.btn-primary").GetAttribute("href"));
        Assert.Equal("Go home", cut.Find("a.btn-primary").TextContent);
    }

    [Fact]
    public void NotFoundPage_CentersContentAcrossAllColumns()
    {
        var cut = Render<NotFound>();

        var panel = cut.Find("section[aria-labelledby='not-found-heading']");
        Assert.Contains("col-12", panel.ClassList);
        Assert.DoesNotContain("col-lg-6", panel.ClassList);
        Assert.Contains("align-items-center", panel.ClassList);
        Assert.Contains("justify-content-center", panel.ClassList);
        Assert.Contains("text-center", panel.ClassList);
    }

    [Fact]
    public void NotFoundPage_KeepsIllustrationDecorativeAndBreadcrumbsAvailable()
    {
        var cut = Render<NotFound>();

        var illustration = cut.Find(".not-found-illustration");
        Assert.Equal("true", illustration.GetAttribute("aria-hidden"));
        Assert.Equal("false", illustration.GetAttribute("focusable"));
        Assert.Equal("/", cut.Find("nav[aria-label='Breadcrumb'] a").GetAttribute("href"));
        Assert.Contains("Not Found", cut.Find("h1").TextContent);
    }
}
