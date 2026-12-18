using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Web.Components.Layout;
using TripPlanner.Web.Features.Feedback;
using Xunit;

namespace TripPlanner.Web.Tests.Feedback;

public class FeedbackHostTests : BunitContext
{
    private readonly FeedbackService _service = new();

    public FeedbackHostTests()
    {
        Services.AddSingleton<IFeedbackService>(_service);
    }

    private IRenderedComponent<FeedbackHost> RenderHost(TimeSpan? lifetime = null) =>
        Render<FeedbackHost>(p => p.Add(x => x.QuietLifetime, lifetime ?? TimeSpan.FromSeconds(30)));

    [Fact]
    public void Region_IsNamed_AndEmptyUntilSomethingHappens()
    {
        var cut = RenderHost();

        Assert.Equal("Notifications", cut.Find("section.feedback-host").GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll(".feedback-notice"));
    }

    [Fact]
    public void Success_IsAPoliteStatus_WithIconTextAndDismiss()
    {
        var cut = RenderHost();

        cut.InvokeAsync(() => _service.Show(FeedbackKind.Success, "Leg saved"));

        var notice = cut.Find(".feedback-notice");
        Assert.Equal("status", notice.GetAttribute("role"));
        Assert.Contains("feedback-notice-success", notice.ClassList);
        Assert.Contains("Leg saved", notice.TextContent);
        Assert.NotNull(notice.QuerySelector("svg"));
        Assert.Equal("Dismiss notice", notice.QuerySelector(".btn-close")!.GetAttribute("aria-label"));
    }

    [Theory]
    [InlineData(FeedbackKind.Warning)]
    [InlineData(FeedbackKind.Error)]
    public void WarningAndError_AreAssertiveAlerts_ThatDoNotExpire(FeedbackKind kind)
    {
        var cut = RenderHost(TimeSpan.FromMilliseconds(40));

        cut.InvokeAsync(() => _service.Show(kind, "Could not save"));
        Task.Delay(200).Wait();
        cut.Render();

        Assert.Equal("alert", cut.Find(".feedback-notice").GetAttribute("role"));
        Assert.Contains("Could not save", cut.Find(".feedback-notice").TextContent);
    }

    [Fact]
    public void Success_DisappearsOnItsOwn()
    {
        var cut = RenderHost(TimeSpan.FromMilliseconds(60));

        cut.InvokeAsync(() => _service.Show(FeedbackKind.Success, "Item saved"));

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".feedback-notice")), TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void HoveringOrFocusing_PausesTheTimer_UntilThePointerLeaves()
    {
        var cut = RenderHost(TimeSpan.FromMilliseconds(120));
        cut.InvokeAsync(() => _service.Show(FeedbackKind.Info, "Heads up"));

        cut.Find(".feedback-notice").MouseEnter();
        Task.Delay(400).Wait();
        Assert.Single(cut.FindAll(".feedback-notice"));

        cut.Find(".feedback-notice").MouseLeave();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".feedback-notice")), TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void DismissButton_RemovesTheNotice()
    {
        var cut = RenderHost();
        cut.InvokeAsync(() => _service.Show(FeedbackKind.Error, "Could not save"));

        cut.Find(".feedback-notice .btn-close").Click();

        Assert.Empty(cut.FindAll(".feedback-notice"));
    }

    [Fact]
    public void Action_RunsOnce_AndDismissesTheNotice()
    {
        var runs = 0;
        var cut = RenderHost();
        cut.InvokeAsync(() => _service.Show(FeedbackKind.Success, "Added to Rome", new FeedbackAction("View trip", () =>
        {
            runs++;
            return Task.CompletedTask;
        })));

        cut.Find(".feedback-notice-action").Click();

        Assert.Equal(1, runs);
        Assert.Empty(cut.FindAll(".feedback-notice"));
    }

    [Fact]
    public void NoticesRaisedBeforeTheHostRendered_AreShown()
    {
        _service.Show(FeedbackKind.Success, "Trip created");

        var cut = RenderHost();

        Assert.Contains("Trip created", cut.Find(".feedback-notice").TextContent);
    }
}
