using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using TripPlanner.Contracts.Timeline;
using TripPlanner.Contracts.TripItems;
using TripPlanner.Contracts.Trips;
using TripPlanner.Web.Components.Pages.Trips;
using TripPlanner.Web.Components.Trips;
using TripPlanner.Web.Features.Trips;
using TripPlanner.Web.Tests.Auth;
using Xunit;

namespace TripPlanner.Web.Tests.TripSharing;

public class TripSharingComponentTests : BunitContext
{
    public TripSharingComponentTests()
    {
        Services.AddSingleton<TripPlanner.Web.Features.Feedback.IFeedbackService, TripPlanner.Web.Features.Feedback.FeedbackService>();
    }

    [Fact]
    public void TripsIndex_ShowsOwnedAndSharedBadges()
    {
        var owned = new TripSummary(Guid.NewGuid(), "My trip", new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6), DateTimeOffset.UtcNow, 0, TripAccessLevel.Owner, true);
        var shared = new TripSummary(Guid.NewGuid(), "Partner trip", new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 6), DateTimeOffset.UtcNow, 0, TripAccessLevel.Collaborator, false);
        var client = new StubShareApiClient
        {
            Trips = new TripListResponse(new[] { owned, shared }, 1, 12, 2)
        };
        Services.AddSingleton<ITripApiClient>(client);

        var cut = Render<TripsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Owned", cut.Markup);
            Assert.Contains("Shared", cut.Markup);
            Assert.Contains("Collaborator", cut.Markup);
            Assert.Equal(2, cut.FindAll("a.trip-card").Count);
        });
    }

    [Fact]
    public void TripsIndex_EmptyState_KeepsBrandingAndCreateActionWithFacts()
    {
        Services.AddSingleton<ITripApiClient>(new StubShareApiClient());

        var cut = Render<TripsIndex>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Plan your first trip", cut.Markup);
            Assert.Contains("Create your first trip", cut.Markup);
            Assert.Contains("Travel planning tips", cut.Markup);
        });
    }

    [Fact]
    public void ShareForm_ListsCurrentMembers()
    {
        var member = new TripShareMember("user-x", "Alex Doe", "alex@example.com", TripAccessLevel.Viewer, DateTimeOffset.UtcNow);
        var client = new StubShareApiClient { Members = new[] { member } };
        Services.AddSingleton<ITripApiClient>(client);

        var cut = Render<TripSharingForm>(parameters => parameters
            .Add(p => p.TripId, Guid.NewGuid()));

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("People with access", cut.Markup);
            Assert.Contains("Alex Doe", cut.Markup);
        });
    }

    [Fact]
    public void ChangingAccess_ShowsSavedOnTheRow_ThenClearsIt()
    {
        var member = new TripShareMember("user-x", "Alex Doe", "alex@example.com", TripAccessLevel.Viewer, DateTimeOffset.UtcNow);
        Services.AddSingleton<ITripApiClient>(new StubShareApiClient { Members = new[] { member } });
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<TripSharingForm>(parameters => parameters
            .Add(p => p.TripId, Guid.NewGuid())
            .Add(p => p.SavedStatusDuration, TimeSpan.FromMilliseconds(50)));
        cut.WaitForAssertion(() => Assert.Contains("Alex Doe", cut.Markup));

        cut.Find("#level-user-x").Change(TripAccessLevel.Collaborator.ToString());

        cut.WaitForAssertion(() => Assert.Contains("Saved", cut.Find("[data-testid='share-status-user-x']").TextContent));
        cut.WaitForAssertion(() => Assert.Equal(string.Empty, cut.Find("[data-testid='share-status-user-x']").TextContent.Trim()));
    }

    [Fact]
    public void FailedAccessChange_ShowsRetryOnTheRow_AndRaisesAnError()
    {
        var member = new TripShareMember("user-x", "Alex Doe", "alex@example.com", TripAccessLevel.Viewer, DateTimeOffset.UtcNow);
        var client = new StubShareApiClient { Members = new[] { member }, UpdateAccessFailure = new HttpRequestException("offline") };
        Services.AddSingleton<ITripApiClient>(client);
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<TripSharingForm>(parameters => parameters.Add(p => p.TripId, Guid.NewGuid()));
        cut.WaitForAssertion(() => Assert.Contains("Alex Doe", cut.Markup));

        cut.Find("#level-user-x").Change(TripAccessLevel.Collaborator.ToString());

        cut.WaitForAssertion(() =>
        {
            var status = cut.Find("[data-testid='share-status-user-x']");
            Assert.Contains("Couldn't save", status.TextContent);
            Assert.Equal("Retry", status.QuerySelector("button")!.TextContent.Trim());
        });
        var notice = Assert.Single(Services.GetRequiredService<TripPlanner.Web.Features.Feedback.IFeedbackService>().Notices);
        Assert.Equal(TripPlanner.Web.Features.Feedback.FeedbackKind.Error, notice.Kind);

        client.UpdateAccessFailure = null;
        cut.Find("[data-testid='share-status-user-x'] button").Click();
        cut.WaitForAssertion(() => Assert.Contains("Saved", cut.Find("[data-testid='share-status-user-x']").TextContent));
    }

    [Fact]
    public void RemovingAPerson_AsksFirst_ThenRaisesANotice()
    {
        var member = new TripShareMember("user-x", "Alex Doe", "alex@example.com", TripAccessLevel.Viewer, DateTimeOffset.UtcNow);
        var client = new StubShareApiClient { Members = new[] { member } };
        Services.AddSingleton<ITripApiClient>(client);
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<TripSharingForm>(parameters => parameters.Add(p => p.TripId, Guid.NewGuid()));
        cut.WaitForAssertion(() => Assert.Contains("Alex Doe", cut.Markup));

        cut.Find(".btn-outline-danger").Click();
        Assert.Contains("Alex Doe", cut.Find("dialog[data-testid='share-remove-confirm']").TextContent);
        Assert.Empty(client.Removed);
        cut.Find("#share-remove-cancel").Click();
        Assert.Empty(cut.FindAll("dialog"));
        Assert.Empty(client.Removed);

        cut.Find(".btn-outline-danger").Click();
        cut.Find("#share-remove-confirm").Click();

        cut.WaitForAssertion(() => Assert.Equal("user-x", Assert.Single(client.Removed)));
        Assert.Empty(cut.FindAll("dialog"));
        Assert.Equal("Access removed for Alex Doe", Assert.Single(Services.GetRequiredService<TripPlanner.Web.Features.Feedback.IFeedbackService>().Notices).Message);
    }

    private sealed class StubShareApiClient : ITripApiClient
    {
        public Exception? UpdateAccessFailure { get; set; }
        public Exception? RemoveFailure { get; set; }
        public List<string> Removed { get; } = new();
        public TripListResponse Trips { get; set; } = new(Array.Empty<TripSummary>(), 1, 12, 0);
        public IReadOnlyList<TripShareMember> Members { get; set; } = Array.Empty<TripShareMember>();

        public Task<TripListResponse> GetTripsAsync(int page = 1, int pageSize = 12, CancellationToken ct = default) => Task.FromResult(Trips);
        public Task<IReadOnlyList<TripSummary>> GetRecentAsync(int? limit = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<TripSummary>>(Array.Empty<TripSummary>());
        public Task<TripDetail?> GetDetailAsync(Guid tripId, CancellationToken ct = default) => Task.FromResult<TripDetail?>(null);
        public Task<CreateTripResponse> CreateAsync(CreateTripRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CreateTripResponse> UpdateAsync(Guid tripId, UpdateTripRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task DeleteTripAsync(Guid tripId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task CreateLegAsync(Guid tripId, CreateTripLegRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task UpdateLegAsync(Guid tripId, Guid tripLegId, UpdateTripLegRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task DeleteLegAsync(Guid tripId, Guid tripLegId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TripLegDefaultsResponse?> GetLegDefaultsAsync(Guid tripId, CancellationToken ct = default) => Task.FromResult<TripLegDefaultsResponse?>(null);
        public Task CreateItemAsync(Guid tripId, CreateTrackedItemRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task UpdateItemAsync(Guid tripId, Guid trackedItemId, UpdateTrackedItemRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task DeleteItemAsync(Guid tripId, Guid trackedItemId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<TripTimelineResponse?> GetTimelineAsync(Guid tripId, CancellationToken ct = default) => Task.FromResult<TripTimelineResponse?>(null);
        public Task<IReadOnlyList<TripShareMember>> GetSharesAsync(Guid tripId, CancellationToken ct = default) => Task.FromResult(Members);
        public Task<IReadOnlyList<DirectoryUserResult>> SearchDirectoryUsersAsync(Guid tripId, string query, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryUserResult>>(Array.Empty<DirectoryUserResult>());
        public Task<TripShareMember> UpsertShareAsync(Guid tripId, UpsertTripShareRequest request, CancellationToken ct = default) => Task.FromResult(new TripShareMember(request.UserId, request.DisplayName, request.Email, request.AccessLevel, DateTimeOffset.UtcNow));
        public Task<TripShareMember> UpdateShareAccessAsync(Guid tripId, string userId, UpdateTripShareAccessRequest request, CancellationToken ct = default)
            => UpdateAccessFailure is { } failure
                ? Task.FromException<TripShareMember>(failure)
                : Task.FromResult(new TripShareMember(userId, null, null, request.AccessLevel, DateTimeOffset.UtcNow));
        public Task RemoveShareAsync(Guid tripId, string userId, CancellationToken ct = default)
        {
            if (RemoveFailure is { } failure)
            {
                return Task.FromException(failure);
            }

            Removed.Add(userId);
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<TripPlanner.Contracts.Places.PlaceSuggestion>> SuggestPlacesAsync(string query, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<TripPlanner.Contracts.Places.PlaceSuggestion>>(Array.Empty<TripPlanner.Contracts.Places.PlaceSuggestion>());
        public Task<TripPlanner.Contracts.Trips.TripMapResponse> GetTripMapAsync(Guid tripId, CancellationToken ct = default) => Task.FromResult(new TripPlanner.Contracts.Trips.TripMapResponse(Array.Empty<TripPlanner.Contracts.Trips.TripMapLocation>()));
    }
}
