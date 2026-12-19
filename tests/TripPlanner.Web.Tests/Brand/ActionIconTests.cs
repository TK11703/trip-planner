using Bunit;
using TripPlanner.Web.Components.Shared;
using Xunit;

namespace TripPlanner.Web.Tests.Brand;

public class ActionIconTests : BunitContext
{
    [Theory]
    [InlineData("clock")]
    [InlineData("folder")]
    [InlineData("pin")]
    [InlineData("globe")]
    [InlineData("lock")]
    [InlineData("sparkle")]
    [InlineData("close")]
    public void NewIcons_RenderDecorativeSvgWithTheirOwnGlyph(string name)
    {
        var cut = Render<ActionIcon>(p => p.Add(x => x.Name, name));

        Assert.Equal("true", cut.Find("svg").GetAttribute("aria-hidden"));
        Assert.NotEmpty(cut.FindAll("svg path, svg circle, svg rect, svg ellipse"));
        // The unknown-name fallback is the floppy disc; a named icon must not fall through to it.
        Assert.DoesNotContain("M11 2H9v3h2V2Z", cut.Markup);
    }

    [Theory]
    [InlineData("info", "info")]
    [InlineData("success", "success")]
    [InlineData("warning", "warning")]
    [InlineData("error", "warning")]
    public void StateMessage_DefaultsIconFromTone(string tone, string expectedIcon)
    {
        var cut = Render<StateMessage>(p => p.Add(x => x.Title, "Title").Add(x => x.Tone, tone));

        Assert.Equal(expectedIcon, cut.FindComponent<ActionIcon>().Instance.Name);
    }
}
