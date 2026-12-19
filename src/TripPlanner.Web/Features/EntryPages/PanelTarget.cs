namespace TripPlanner.Web.Features.EntryPages;

public enum PanelKind { Item, Leg }

/// <summary>The record the trip page's editor panel is showing; a null id means a new record.</summary>
public sealed record PanelTarget(PanelKind Kind, Guid? Id = null, Guid? LegId = null, DateTime? StartLocal = null)
{
    public bool IsNew => Id is null;

    public static PanelTarget ForItem(Guid id) => new(PanelKind.Item, id);

    public static PanelTarget ForLeg(Guid id) => new(PanelKind.Leg, id);

    public static PanelTarget NewItem(Guid? legId = null, DateTime? startLocal = null) => new(PanelKind.Item, null, legId, startLocal);

    public static PanelTarget NewLeg() => new(PanelKind.Leg);
}
