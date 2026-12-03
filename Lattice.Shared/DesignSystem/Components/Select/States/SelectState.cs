
using Lattice.Shared.DesignSystem.Components.Select.Models;

namespace Lattice.Shared.DesignSystem.Components.Select.States;

public sealed class SelectState<TValue>
{
    private readonly List<SelectOption<TValue>> _options = [];

    public IReadOnlyList<SelectOption<TValue>> Options => _options;

    public int HighlightedIndex { get; private set; } = -1;

    public bool IsOpen { get; private set; }

    public void SetOptions(IEnumerable<SelectOption<TValue>>? options)
    {
        _options.Clear();

        if (options is not null)
            _options.AddRange(options);

        if (HighlightedIndex >= _options.Count ||
            HighlightedIndex < 0 ||
            _options[HighlightedIndex].Disabled)
        {
            HighlightedIndex = -1;
        }
    }

    public void Open(int selectedIndex)
    {
        IsOpen = true;

        if (IsEnabledIndex(selectedIndex))
        {
            HighlightedIndex = selectedIndex;
            return;
        }

        HighlightFirstEnabled();
    }

    public void Close()
    {
        IsOpen = false;
        HighlightedIndex = -1;
    }

    public bool HighlightNext() => MoveHighlight(1);

    public bool HighlightPrevious() => MoveHighlight(-1);

    public void HighlightFirstEnabled()
    {
        HighlightedIndex = FindEnabledIndex(0, 1);
    }

    public void HighlightLastEnabled()
    {
        HighlightedIndex = FindEnabledIndex(_options.Count - 1, -1);
    }

    public SelectOption<TValue>? GetHighlightedOption()
    {
        return IsEnabledIndex(HighlightedIndex)
            ? _options[HighlightedIndex]
            : null;
    }

    private bool MoveHighlight(int direction)
    {
        if (_options.Count == 0)
            return false;

        var index = HighlightedIndex;

        if (index < 0)
            index = direction > 0 ? -1 : _options.Count;

        for (var i = 0; i < _options.Count; i++)
        {
            index += direction;

            if (index >= _options.Count)
                index = 0;

            if (index < 0)
                index = _options.Count - 1;

            if (IsEnabledIndex(index))
            {
                HighlightedIndex = index;
                return true;
            }
        }

        return false;
    }

    private int FindEnabledIndex(int start, int direction)
    {
        for (var i = start; i >= 0 && i < _options.Count; i += direction)
        {
            if (!_options[i].Disabled)
                return i;
        }

        return -1;
    }

    private bool IsEnabledIndex(int index)
    {
        return index >= 0 &&
               index < _options.Count &&
               !_options[index].Disabled;
    }
}
