using TripPlanner.Web.Features.Feedback;
using Xunit;

namespace TripPlanner.Web.Tests.Feedback;

public class FeedbackServiceTests
{
    [Fact]
    public void Show_AppendsNoticesInOrder_AndRaisesChanged()
    {
        var service = new FeedbackService();
        var changes = 0;
        service.Changed += () => changes++;

        var first = service.Show(FeedbackKind.Success, "Leg saved");
        var second = service.Show(FeedbackKind.Info, "Heads up");

        Assert.Equal(new[] { first, second }, service.Notices.Select(n => n.Id));
        Assert.Equal(2, changes);
    }

    [Fact]
    public void Show_BeyondThree_DropsOldestSuccessOrInfoFirst()
    {
        var service = new FeedbackService();
        var error = service.Show(FeedbackKind.Error, "Could not save");
        service.Show(FeedbackKind.Success, "One");
        service.Show(FeedbackKind.Success, "Two");
        service.Show(FeedbackKind.Success, "Three");

        Assert.Equal(FeedbackService.MaxVisible, service.Notices.Count);
        Assert.Contains(service.Notices, n => n.Id == error);
        Assert.DoesNotContain(service.Notices, n => n.Message == "One");
    }

    [Fact]
    public void Show_NeverDropsErrorsOrWarnings_SoAQuietNoticeYieldsWhenTheyFillTheLimit()
    {
        var service = new FeedbackService();
        service.Show(FeedbackKind.Error, "A");
        service.Show(FeedbackKind.Warning, "B");
        service.Show(FeedbackKind.Error, "C");
        service.Show(FeedbackKind.Success, "D");

        Assert.Equal(FeedbackService.MaxVisible, service.Notices.Count);
        Assert.All(service.Notices, n => Assert.True(n.Kind is FeedbackKind.Error or FeedbackKind.Warning));
    }

    [Fact]
    public void Dismiss_RemovesOnlyThatNotice_AndIgnoresUnknownIds()
    {
        var service = new FeedbackService();
        var keep = service.Show(FeedbackKind.Info, "Keep");
        var remove = service.Show(FeedbackKind.Success, "Remove");
        var changes = 0;
        service.Changed += () => changes++;

        service.Dismiss(remove);
        service.Dismiss(Guid.NewGuid());

        Assert.Equal(new[] { keep }, service.Notices.Select(n => n.Id));
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Show_RejectsBlankMessages()
    {
        var service = new FeedbackService();

        Assert.Throws<ArgumentException>(() => service.Show(FeedbackKind.Info, "  "));
    }
}
