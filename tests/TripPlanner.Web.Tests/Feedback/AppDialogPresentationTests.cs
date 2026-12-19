using Bunit;
using Microsoft.AspNetCore.Components;
using TripPlanner.Web.Components.Shared;
using Xunit;

namespace TripPlanner.Web.Tests.Feedback;

public class AppDialogPresentationTests : BunitContext
{
    public AppDialogPresentationTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<AppDialog> RenderDialog(AppDialog.DialogPresentation? presentation = null, AppDialog.DialogSize size = AppDialog.DialogSize.Medium) =>
        Render<AppDialog>(p =>
        {
            p.Add(x => x.IsOpen, true)
                .Add(x => x.Size, size)
                .Add(x => x.TitleId, "dialog-title")
                .Add(x => x.ChildContent, (RenderFragment)(b => b.AddMarkupContent(0, "<h2 id=\"dialog-title\">Title</h2>")));
            if (presentation is { } value) p.Add(x => x.Presentation, value);
        });

    [Fact]
    public void Dialog_IsTheDefault_AndKeepsItsSizeClass()
    {
        var dialog = RenderDialog(size: AppDialog.DialogSize.Large).Find("dialog");

        Assert.Contains("tp-dialog-lg", dialog.ClassList);
        Assert.DoesNotContain("tp-dialog-panel", dialog.ClassList);
    }

    [Fact]
    public void Panel_IsASheetThatStillExposesANamedModalDialog()
    {
        var dialog = RenderDialog(AppDialog.DialogPresentation.Panel).Find("dialog");

        Assert.Contains("tp-dialog", dialog.ClassList);
        Assert.Contains("tp-dialog-panel", dialog.ClassList);
        Assert.DoesNotContain("tp-dialog-md", dialog.ClassList);
        Assert.Equal("dialog", dialog.GetAttribute("role"));
        Assert.Equal("dialog-title", dialog.GetAttribute("aria-labelledby"));
    }
}
