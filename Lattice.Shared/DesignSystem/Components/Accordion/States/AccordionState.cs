
using Lattice.Shared.DesignSystem.Components.Accordion.Models;

namespace Lattice.Shared.DesignSystem.Components.Accordion.States;

public sealed class AccordionState
{
    private readonly AccordionOptions _options;

    private readonly List<AccordionItem> _items = [];

    private readonly HashSet<string> _expandedItems =
        new(StringComparer.Ordinal);

    public event EventHandler<AccordionStateChangedEventArgs>?
        StateChanged;

    public AccordionOptions Options => _options;

    public IReadOnlyList<AccordionItem> Items => _items.AsReadOnly();
    
    public event EventHandler? ItemsChanged;

    public IReadOnlyCollection<string> ExpandedItems =>
        Array.AsReadOnly(_items
            .Where(item => _expandedItems.Contains(item.Id))
            .Select(item => item.Id)
            .ToArray());

    public bool IsExpanded(string itemId) =>
        _expandedItems.Contains(itemId);

    public AccordionState(
        IEnumerable<AccordionItem>? items = null,
        AccordionOptions? options = null)
    {
        _options = options ?? new AccordionOptions();

        SetItems(items ?? []);
    }

    // Replace the item collection while preserving valid expansion state.
    public void SetItems(IEnumerable<AccordionItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var newItems = items.ToList();

        var duplicateId = newItems
            .GroupBy(item => item.Id, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);

        if (duplicateId is not null)
        {
            throw new ArgumentException(
                $"Duplicate accordion item ID: '{duplicateId.Key}'.",
                nameof(items));
        }

        if (newItems.Any(item =>
                string.IsNullOrWhiteSpace(item.Id) ||
                string.IsNullOrWhiteSpace(item.Title)))
        {
            throw new ArgumentException(
                "Every accordion item must have a valid ID and title.",
                nameof(items));
        }

        var previousExpanded = _expandedItems.ToHashSet();

        var previousItemIds = _items
            .Select(item => item.Id)
            .ToHashSet(StringComparer.Ordinal);

        _items.Clear();
        _items.AddRange(newItems);

        var validIds = _items
            .Select(item => item.Id)
            .ToHashSet(StringComparer.Ordinal);

        _expandedItems.IntersectWith(validIds);

        // Apply defaults only to items that were not previously registered.
        foreach (var item in _items)
        {
            if (!previousItemIds.Contains(item.Id) &&
                item.DefaultExpanded &&
                !item.Disabled)
            {
                if (_options.SelectionMode ==
                    AccordionSelectionMode.Single &&
                    _expandedItems.Count > 0)
                {
                    continue;
                }

                _expandedItems.Add(item.Id);
            }
        }
        ItemsChanged?.Invoke(this, EventArgs.Empty);

        NotifyIfChanged(
            previousExpanded,
            null,
            AccordionExpandReason.Initialization);
    }

    // Toggle an item through user interaction.
    public void Toggle(string itemId)
    {
        var item = FindItem(itemId);

        if (!CanInteract(item))
            return;

        if (_expandedItems.Contains(itemId))
        {
            if (!_options.AllowCollapse)
                return;

            CollapseInternal(
                itemId,
                AccordionExpandReason.UserInteraction);

            return;
        }

        ExpandInternal(
            itemId,
            AccordionExpandReason.UserInteraction);
    }

    // Expand an item programmatically.
    public void Expand(string itemId)
    {
        var item = FindItem(itemId);

        if (_options.Disabled || item.Disabled)
            return;

        ExpandInternal(
            itemId,
            AccordionExpandReason.Programmatic);
    }

    // Collapse an item programmatically.
    public void Collapse(string itemId)
    {
        FindItem(itemId);

        CollapseInternal(
            itemId,
            AccordionExpandReason.Programmatic);
    }

    // Explicitly replace the expanded item collection.
    public void SetExpanded(
        IEnumerable<string> itemIds,
        AccordionExpandReason reason =
            AccordionExpandReason.Programmatic)
    {
        ArgumentNullException.ThrowIfNull(itemIds);

        var requestedIds = itemIds.ToHashSet(StringComparer.Ordinal);

        foreach (var id in requestedIds)
            FindItem(id);

        if (reason == AccordionExpandReason.UserInteraction)
        {
            if (_options.Disabled)
                return;

            if (requestedIds.Any(id => FindItem(id).Disabled))
                return;

            if (!_options.AllowCollapse &&
                _expandedItems.Any(id => !requestedIds.Contains(id)))
                return;
        }

        if (_options.SelectionMode == AccordionSelectionMode.Single &&
            requestedIds.Count > 1)
        {
            throw new InvalidOperationException(
                "Single selection mode allows only one expanded item.");
        }

        if (requestedIds.Any(id => FindItem(id).Disabled))
        {
            throw new InvalidOperationException(
                "Disabled accordion items cannot be expanded.");
        }

        var previous = _expandedItems.ToHashSet();

        _expandedItems.Clear();
        _expandedItems.UnionWith(requestedIds);

        NotifyIfChanged(previous, null, reason);
    }

    // Collapse every item.
    public void CollapseAll()
    {
        var previous = _expandedItems.ToHashSet();

        _expandedItems.Clear();

        NotifyIfChanged(
            previous,
            null,
            AccordionExpandReason.Programmatic);
    }

    // Restore the initial expansion configuration.
    public void Reset()
    {
        var previous = _expandedItems.ToHashSet();

        _expandedItems.Clear();

        foreach (var item in _items)
        {
            if (!item.DefaultExpanded || item.Disabled)
                continue;

            if (_options.SelectionMode ==
                AccordionSelectionMode.Single &&
                _expandedItems.Count > 0)
            {
                break;
            }

            _expandedItems.Add(item.Id);
        }

        NotifyIfChanged(
            previous,
            null,
            AccordionExpandReason.Reset);
    }

    private void ExpandInternal(
        string itemId,
        AccordionExpandReason reason)
    {
        if (_expandedItems.Contains(itemId))
            return;

        var previous = _expandedItems.ToHashSet();

        if (_options.SelectionMode == AccordionSelectionMode.Single)
            _expandedItems.Clear();

        _expandedItems.Add(itemId);

        NotifyIfChanged(previous, itemId, reason);
    }

    private void CollapseInternal(
        string itemId,
        AccordionExpandReason reason)
    {
        if (!_expandedItems.Contains(itemId))
            return;

        var previous = _expandedItems.ToHashSet();

        _expandedItems.Remove(itemId);

        NotifyIfChanged(previous, itemId, reason);
    }

    private AccordionItem FindItem(string itemId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);

        return _items.FirstOrDefault(
                   item => string.Equals(
                       item.Id,
                       itemId,
                       StringComparison.Ordinal))
               ?? throw new KeyNotFoundException(
                   $"Accordion item '{itemId}' was not found.");
    }

    private bool CanInteract(AccordionItem item)
    {
        return !_options.Disabled && !item.Disabled;
    }

    private void NotifyIfChanged(
        HashSet<string> previous,
        string? itemId,
        AccordionExpandReason reason)
    {
        if (previous.SetEquals(_expandedItems))
            return;

        StateChanged?.Invoke(
            this,
            new AccordionStateChangedEventArgs(
                itemId,
                ExpandedItems,
                reason));
    }
}
