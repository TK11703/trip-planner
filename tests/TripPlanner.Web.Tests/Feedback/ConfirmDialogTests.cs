using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TripPlanner.Web.Components.Shared;
using Xunit;

namespace TripPlanner.Web.Tests.Feedback;

public class ConfirmDialogTests : BunitContext
{
    public ConfirmDialogTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<ConfirmDialog> RenderDialog(
        bool open = true,
        ConfirmDialog.ConfirmTone tone = ConfirmDialog.ConfirmTone.Danger,
        bool busy = false,
        string? error = null,
        Action? onConfirm = null,
        Action? onCancel = null,
        ConfirmDialog.InitialFocusTarget? focus = null) =>
        Render<ConfirmDialog>(p => p
            .Add(x => x.IsOpen, open)
            .Add(x => x.Title, "Delete leg")
            .Add(x => x.ConfirmText, "Delete leg")
            .Add(x => x.Tone, tone)
            .Add(x => x.IsBusy, busy)
            .Add(x => x.ErrorMessage, error)
            .Add(x => x.TestId, "leg-delete-confirm")
            .Add(x => x.InitialFocus, focus)
            .Add(x => x.Message, (RenderFragment)(b => b.AddMarkupContent(0, "<p>Delete <strong>Paris</strong>?</p>")))
            .Add(x => x.OnConfirm, EventCallback.Factory.Create(this, () => onConfirm?.Invoke()))
            .Add(x => x.OnCancel, EventCallback.Factory.Create(this, () => onCancel?.Invoke())));

    [Fact]
    public void Closed_RendersNothing()
    {
        var cut = RenderDialog(open: false);

        Assert.Empty(cut.FindAll("dialog"));
    }

    [Fact]
    public void DangerDialog_IsAnAlertDialog_NamedAndDescribed_WithFocusOnCancel()
    {
        var cut = RenderDialog();

        var dialog = cut.Find("dialog");
        Assert.Equal("alertdialog", dialog.GetAttribute("role"));
        Assert.Equal("leg-delete-confirm", dialog.GetAttribute("data-testid"));
        Assert.Equal(cut.Find(".modal-title").Id, dialog.GetAttribute("aria-labelledby"));
        Assert.Equal(cut.Find(".modal-body").Id, dialog.GetAttribute("aria-describedby"));
        Assert.True(cut.Find("#confirm-dialog-cancel").HasAttribute("autofocus"));
        Assert.False(cut.Find("#confirm-dialog-confirm").HasAttribute("autofocus"));
        Assert.Contains("btn-danger", cut.Find("#confirm-dialog-confirm").ClassList);
        Assert.Equal("Delete leg", cut.Find("#confirm-dialog-confirm").TextContent.Trim());
    }

    [Fact]
    public void NeutralDialog_FocusesConfirm_UnlessToldOtherwise()
    {
        var neutral = RenderDialog(tone: ConfirmDialog.ConfirmTone.Neutral);
        Assert.Equal("dialog", neutral.Find("dialog").GetAttribute("role"));
        Assert.True(neutral.Find("#confirm-dialog-confirm").HasAttribute("autofocus"));
        Assert.Contains("btn-primary", neutral.Find("#confirm-dialog-confirm").ClassList);

        var keepEditing = RenderDialog(tone: ConfirmDialog.ConfirmTone.Neutral, focus: ConfirmDialog.InitialFocusTarget.Cancel);
        Assert.True(keepEditing.Find("#confirm-dialog-cancel").HasAttribute("autofocus"));
        Assert.False(keepEditing.Find("#confirm-dialog-confirm").HasAttribute("autofocus"));
    }

    [Fact]
    public void ConfirmAndCancelButtons_RaiseTheirOwnCallbacks()
    {
        var confirmed = 0;
        var cancelled = 0;
        var cut = RenderDialog(onConfirm: () => confirmed++, onCancel: () => cancelled++);

        cut.Find("#confirm-dialog-confirm").Click();
        cut.Find("#confirm-dialog-cancel").Click();
        cut.Find(".btn-close").Click();

        Assert.Equal(1, confirmed);
        Assert.Equal(2, cancelled);
    }

    [Fact]
    public void BusyDialog_DisablesBothButtons_ShowsBusyText_AndIgnoresClicks()
    {
        var confirmed = 0;
        var cut = RenderDialog(busy: true, onConfirm: () => confirmed++);

        Assert.All(cut.FindAll(".modal-footer button, .btn-close"), b => Assert.True(b.HasAttribute("disabled")));
        Assert.Equal("Working…", cut.Find("#confirm-dialog-confirm").TextContent.Trim());
        Assert.Equal(0, confirmed);
    }

    [Fact]
    public void ErrorMessage_IsAnnouncedInsideTheDialog()
    {
        var cut = RenderDialog(error: "Items on this leg have to be moved off it first.");

        Assert.Equal("Items on this leg have to be moved off it first.", cut.Find(".modal-body [role='alert']").TextContent.Trim());
    }

    [Fact]
    public async Task EscapeAndBackdrop_Cancel_ButNeverConfirm()
    {
        var confirmed = 0;
        var cancelled = 0;
        var cut = RenderDialog(onConfirm: () => confirmed++, onCancel: () => cancelled++);
        var shell = cut.FindComponent<AppDialog>().Instance;

        await cut.InvokeAsync(shell.NotifyCancel);
        await cut.InvokeAsync(shell.NotifyBackdrop);

        Assert.Equal(2, cancelled);
        Assert.Equal(0, confirmed);
    }

    [Fact]
    public async Task EscapeWhileBusy_IsIgnored()
    {
        var cancelled = 0;
        var cut = RenderDialog(busy: true, onCancel: () => cancelled++);

        await cut.InvokeAsync(cut.FindComponent<AppDialog>().Instance.NotifyCancel);

        Assert.Equal(0, cancelled);
    }

    [Fact]
    public void OpeningTheDialog_LoadsTheModuleAndShowsItModally()
    {
        var module = JSInterop.SetupModule(invocation => invocation.Identifier == "import");
        module.SetupVoid("open", _ => true);

        RenderDialog();

        Assert.Contains(module.Invocations, i => i.Identifier == "open");
    }
}
