using Lattice.Shared.DesignSystem.Components.Accordion.Models;

namespace Lattice.Shared.DesignSystem.Components.Accordion.States;

public sealed class AccordionStateChangedEventArgs : EventArgs
{
    public string? ItemId { get; }

    public IReadOnlyCollection<string> ExpandedItems { get; }

    public AccordionExpandReason Reason { get; }

    public AccordionStateChangedEventArgs(
        string? itemId,
        IEnumerable<string> expandedItems,
        AccordionExpandReason reason)
    {
        ItemId = itemId;
        ExpandedItems = Array.AsReadOnly(expandedItems.ToArray());
        Reason = reason;
    }
}