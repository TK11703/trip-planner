namespace TripPlanner.Web.Features.Dashboard;

/// <summary>Why the Now area has no trip to show.</summary>
public enum NowEmptyKind
{
    /// <summary>The account has no trips at all.</summary>
    NoTrips,

    /// <summary>There are trips, but none is in progress or upcoming.</summary>
    NoUpcoming
}
