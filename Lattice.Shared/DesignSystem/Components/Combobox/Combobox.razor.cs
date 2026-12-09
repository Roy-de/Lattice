using System.Globalization;
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Combobox.Models;
using Lattice.Shared.DesignSystem.Components.Menu.MenuOption.Models;
using Lattice.Shared.DesignSystem.Components.Select.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;

namespace Lattice.Shared.DesignSystem.Components.Combobox;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Combobox",
    Description = "Provides a searchable input for choosing from available options.",
    Category = "Forms",
    Icon = "list-filter")]
public partial class Combobox<TValue> : LatticeInputBase<TValue>
{
    private readonly List<SelectOption<TValue>> _filteredOptions = [];

    private bool _isOpen;
    private int _highlightedIndex = -1;
    private string _searchText = string.Empty;

    [Parameter, LatticeParameter("Provides the options available for selection.")]
    public IReadOnlyList<SelectOption<TValue>> Options { get; set; } = [];

    [Parameter, LatticeParameter("Sets the combobox label.")]
    public string? Label { get; set; }

    [Parameter, LatticeParameter("Sets the placeholder shown when no option is selected.")]
    public string Placeholder { get; set; } = "Search options";

    [Parameter, LatticeParameter("Displays helper text below the combobox.")]
    public string? HelperText { get; set; }

    [Parameter, LatticeParameter("Sets the combobox's visual appearance.")]
    public SelectAppearance Appearance { get; set; } = SelectAppearance.Outline;

    [Parameter, LatticeParameter("Sets the combobox's visual variant.")]
    public SelectVariant Variant { get; set; } = SelectVariant.Default;

    [Parameter, LatticeParameter("Sets how the combobox is presented within its context.")]
    public SelectPresentation Presentation { get; set; } = SelectPresentation.Standalone;

    [Parameter, LatticeParameter("Sets the combobox's size.")]
    public SelectSize Size { get; set; } = SelectSize.Medium;

    [Parameter, LatticeParameter("Sets the combobox's shape.")]
    public SelectShape Shape { get; set; } = SelectShape.Rounded;

    [Parameter, LatticeParameter("Sets how typed text is matched against options.")]
    public ComboBoxFilterMode FilterMode { get; set; } =
        ComboBoxFilterMode.Contains;

    [Parameter, LatticeParameter("Determines whether users can filter options by typing.")]
    public bool Filterable { get; set; } = true;

    [Parameter, LatticeParameter("Allows values that are not present in the options list.")]
    public bool AllowCustomValue { get; set; }

    [Parameter, LatticeParameter("Prevents the combobox from being changed.")]
    public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Allows the current value to be viewed but not edited.")]
    public bool ReadOnly { get; set; }

    [Parameter, LatticeParameter("Marks the combobox as required.")]
    public bool Required { get; set; }

    [Parameter, LatticeParameter("Displays a control for clearing the current selection.")]
    public bool Clearable { get; set; }

    [Parameter, LatticeParameter("Sets the minimum number of characters before filtering options.")]
    public int MinCharacters { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the combobox.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the combobox.")]
    public string? Style { get; set; }

    [Parameter, LatticeParameter("Sets the combobox input's id.")]
    public string? Id { get; set; }

    [Parameter, LatticeParameter("Renders each option using a custom template.")]
    public RenderFragment<SelectOption<TValue>>? OptionTemplate { get; set; }

    [Parameter, LatticeParameter("Renders custom content when there are no matching options.")]
    public RenderFragment? NoOptionsContent { get; set; }

    private readonly string _generatedId = $"combobox-{Guid.NewGuid():N}";

    private string InputId => Id ?? _generatedId;

    private string LabelId => $"{InputId}-label";

    private string ListboxId => $"{InputId}-listbox";

    private string ValidationMessageId => $"{InputId}-validation";

    private bool IsOpen => _isOpen;

    private string InputText =>
        IsOpen || !string.IsNullOrEmpty(_searchText)
            ? _searchText
            : SelectedOption?.Label ?? string.Empty;

    private SelectOption<TValue>? SelectedOption =>
        Options.FirstOrDefault(option =>
            EqualityComparer<TValue>.Default.Equals(
                option.Value,
                CurrentValue));

    private IReadOnlyList<SelectOption<TValue>> FilteredOptions =>
        _filteredOptions;

    private string? ActiveOptionId =>
        IsOpen && _highlightedIndex >= 0
            ? GetOptionId(_highlightedIndex)
            : null;

    private bool CanClear =>
        Clearable &&
        (!typeof(TValue).IsValueType ||
         Nullable.GetUnderlyingType(typeof(TValue)) is not null);

    private IReadOnlyList<string> ValidationMessages =>
        EditContext?.GetValidationMessages(FieldIdentifier).ToArray()
        ?? Array.Empty<string>();

    private bool HasValidationErrors =>
        ValidationMessages.Count > 0;

    private string? DescribedBy
    {
        get
        {
            var descriptions = new List<string>();

            if (!string.IsNullOrWhiteSpace(HelperText))
                descriptions.Add($"{InputId}-helper");

            if (HasValidationErrors)
                descriptions.Add(ValidationMessageId);

            return descriptions.Count > 0
                ? string.Join(" ", descriptions)
                : null;
        }
    }

    private string RootClass =>
        string.Join(" ", new[]
        {
            "combobox",
            $"combobox--{Appearance.ToString().ToLowerInvariant()}",
            $"combobox--{Variant.ToString().ToLowerInvariant()}",
            $"combobox--{Presentation.ToString().ToLowerInvariant()}",
            $"combobox--{Size.ToString().ToLowerInvariant()}",
            $"combobox--{Shape.ToString().ToLowerInvariant()}",
            IsOpen ? "combobox--open" : null,
            Disabled ? "combobox--disabled" : null,
            ReadOnly ? "combobox--readonly" : null,
            HasValidationErrors ? "combobox--invalid" : null,
            CssClass,
            Class
        }.Where(value => !string.IsNullOrWhiteSpace(value)));

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        if (!IsOpen)
            _searchText = SelectedOption?.Label ?? string.Empty;

        UpdateFilteredOptions();
    }

    private MenuOptionSize GetMenuOptionSize() =>
        Size switch
        {
            SelectSize.Small => MenuOptionSize.Small,
            SelectSize.Medium => MenuOptionSize.Medium,
            SelectSize.Large => MenuOptionSize.Large,
            _ => MenuOptionSize.Medium
        };

    private void HandleFocus(FocusEventArgs args)
    {
        if (Disabled || ReadOnly)
            return;

        _searchText = string.Empty;
        Open();
    }

    private void HandleInput(ChangeEventArgs args)
    {
        if (Disabled || ReadOnly)
            return;

        _searchText = args.Value?.ToString() ?? string.Empty;

        Open();
        UpdateFilteredOptions();
        HighlightFirstEnabled();
    }

    private void Open()
    {
        if (Disabled || ReadOnly)
            return;

        _isOpen = true;
        UpdateFilteredOptions();

        if (_highlightedIndex < 0)
            HighlightFirstEnabled();
    }

    private void Close(bool restoreSelectedText = true)
    {
        _isOpen = false;
        _highlightedIndex = -1;

        if (restoreSelectedText)
            _searchText = SelectedOption?.Label ?? string.Empty;
    }

    private void UpdateFilteredOptions()
    {
        _filteredOptions.Clear();

        if (!Filterable || string.IsNullOrWhiteSpace(_searchText))
        {
            _filteredOptions.AddRange(Options);
            return;
        }

        if (_searchText.Length < MinCharacters)
            return;

        foreach (var option in Options)
        {
            var matches = FilterMode switch
            {
                ComboBoxFilterMode.StartsWith =>
                    option.Label.StartsWith(
                        _searchText,
                        StringComparison.CurrentCultureIgnoreCase),

                _ =>
                    option.Label.Contains(
                        _searchText,
                        StringComparison.CurrentCultureIgnoreCase)
            };

            if (matches)
                _filteredOptions.Add(option);
        }
    }

    private void HighlightFirstEnabled()
    {
        _highlightedIndex = FindEnabledIndex(0, 1);
    }

    private void HighlightLastEnabled()
    {
        _highlightedIndex = FindEnabledIndex(
            _filteredOptions.Count - 1,
            -1);
    }

    private int FindEnabledIndex(int start, int direction)
    {
        for (var i = start;
             i >= 0 && i < _filteredOptions.Count;
             i += direction)
        {
            if (!_filteredOptions[i].Disabled)
                return i;
        }

        return -1;
    }

    private void MoveHighlight(int direction)
    {
        if (_filteredOptions.Count == 0)
            return;

        var index = _highlightedIndex;

        if (index < 0)
            index = direction > 0
                ? -1
                : _filteredOptions.Count;

        for (var i = 0; i < _filteredOptions.Count; i++)
        {
            index += direction;

            if (index >= _filteredOptions.Count)
                index = 0;

            if (index < 0)
                index = _filteredOptions.Count - 1;

            if (!_filteredOptions[index].Disabled)
            {
                _highlightedIndex = index;
                return;
            }
        }
    }

    private void HandleKeyDown(KeyboardEventArgs args)
    {
        if (Disabled || ReadOnly)
            return;

        switch (args.Key)
        {
            case "ArrowDown":
                if (!IsOpen)
                    Open();
                else
                    MoveHighlight(1);
                break;

            case "ArrowUp":
                if (!IsOpen)
                    Open();
                else
                    MoveHighlight(-1);
                break;

            case "Home":
                if (IsOpen)
                    HighlightFirstEnabled();
                break;

            case "End":
                if (IsOpen)
                    HighlightLastEnabled();
                break;

            case "Enter":
                if (!IsOpen)
                {
                    Open();
                }
                else if (GetHighlightedOption() is { } option)
                {
                    SelectOption(option);
                }
                else if (AllowCustomValue && !string.IsNullOrWhiteSpace(_searchText))
                {
                    CommitCustomValue();
                }
                break;

            case "Escape":
                Close();
                break;

            case "Tab":
                Close();
                break;
        }
    }

    private SelectOption<TValue>? GetHighlightedOption() =>
        _highlightedIndex >= 0 &&
        _highlightedIndex < _filteredOptions.Count &&
        !_filteredOptions[_highlightedIndex].Disabled
            ? _filteredOptions[_highlightedIndex]
            : null;

    private void SelectOption(SelectOption<TValue> option)
    {
        if (Disabled || ReadOnly || option.Disabled)
            return;

        CurrentValue = option.Value;
        _searchText = option.Label;

        Close();
    }

    private void CommitCustomValue()
    {
        if (!AllowCustomValue || string.IsNullOrWhiteSpace(_searchText))
            return;

        CurrentValueAsString = _searchText;
        Close(restoreSelectedText: false);
    }

    private void ClearSelection()
    {
        if (!CanClear || Disabled || ReadOnly)
            return;

        CurrentValue = default!;
        _searchText = string.Empty;
        Close(restoreSelectedText: false);
    }

    private bool IsSelected(SelectOption<TValue> option) =>
        EqualityComparer<TValue>.Default.Equals(
            option.Value,
            CurrentValue);

    private bool IsHighlighted(int index) =>
        _highlightedIndex == index;

    private string GetOptionId(int index) =>
        $"{ListboxId}-option-{index}";

    protected override bool TryParseValueFromString(
        string? value,
        out TValue result,
        out string? validationErrorMessage)
    {
        if (BindConverter.TryConvertTo<TValue>(
                value,
                CultureInfo.CurrentCulture,
                out var parsedValue))
        {
            result = parsedValue!;
            validationErrorMessage = null;
            return true;
        }

        result = default!;
        validationErrorMessage =
            $"The value '{value}' is not valid.";

        return false;
    }
}