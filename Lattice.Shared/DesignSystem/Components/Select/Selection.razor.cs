
    using System.Globalization;
    using Lattice.SDUI.Registry;
    using Lattice.Shared.DesignSystem.Components.Menu.MenuOption.Models;
    using Microsoft.AspNetCore.Components;
    using Microsoft.AspNetCore.Components.Forms;
    using Microsoft.AspNetCore.Components.Web;
    using Lattice.Shared.DesignSystem.Components.Select.Models;
    using Lattice.Shared.DesignSystem.Components.Select.States;

    namespace Lattice.Shared.DesignSystem.Components.Select;

    [Lattice.SDUI.Registry.LatticeComponent(
        Name = "Selection",
        Description = "Selects an option from a list with form binding support.",
        Category = "Forms",
        Icon = "list-checks")]
    public partial class Selection<TValue> : LatticeInputBase<TValue>
    {
        private readonly SelectState<TValue> _state = new();

        [Parameter, LatticeParameter("Provides the options available for selection.")]
        public IReadOnlyList<SelectOption<TValue>> Options { get; set; } = [];

        [Parameter, LatticeParameter("Sets the selection label.")]
        public string? Label { get; set; }

        [Parameter, LatticeParameter("Sets the placeholder shown when no option is selected.")]
        public string Placeholder { get; set; } = "Select an option";

        [Parameter, LatticeParameter("Displays helper text below the selection control.")]
        public string? HelperText { get; set; }

        [Parameter, LatticeParameter("Sets the selection control's visual appearance.")]
        public SelectAppearance Appearance { get; set; } = SelectAppearance.Outline;

        [Parameter, LatticeParameter("Sets the selection control's visual variant.")]
        public SelectVariant Variant { get; set; } = SelectVariant.Default;

        [Parameter, LatticeParameter("Sets how the selection control is presented within its context.")]
        public SelectPresentation Presentation { get; set; } = SelectPresentation.Standalone;

        [Parameter, LatticeParameter("Sets the selection control's size.")]
        public SelectSize Size { get; set; } = SelectSize.Medium;

        [Parameter, LatticeParameter("Sets the selection control's shape.")]
        public SelectShape Shape { get; set; } = SelectShape.Rounded;

        [Parameter, LatticeParameter("Prevents the selection control from being changed.")]
        public bool Disabled { get; set; }

        [Parameter, LatticeParameter("Marks the selection control as required.")]
        public bool Required { get; set; }

        [Parameter, LatticeParameter("Displays a control for clearing the current selection.")]
        public bool Clearable { get; set; }

        [Parameter, LatticeParameter("Adds CSS classes to the selection control.")]
        public string? Class { get; set; }

        [Parameter, LatticeParameter("Sets inline CSS styles on the selection control.")]
        public string? Style { get; set; }

        [Parameter, LatticeParameter("Sets the selection control's id.")]
        public string? Id { get; set; }

        [Parameter, LatticeParameter("Renders each option using a custom template.")]
        public RenderFragment<SelectOption<TValue>>? OptionTemplate { get; set; }

        [Parameter, LatticeParameter("Renders the selected value using a custom template.")]
        public RenderFragment<SelectOption<TValue>>? SelectedValueTemplate { get; set; }
        
        private readonly string _generatedId = $"select-{Guid.NewGuid():N}";
        
        private string TriggerId => Id ?? _generatedId;

        private string LabelId => $"{TriggerId}-label";

        private string ListboxId => $"{TriggerId}-listbox";

        private bool IsOpen => _state.IsOpen;

        private bool IsDisabled => Disabled || base.EditContext is null && Disabled;
        
        private string ValidationMessageId => $"{TriggerId}-validation";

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
                    descriptions.Add($"{TriggerId}-helper");

                if (HasValidationErrors)
                    descriptions.Add(ValidationMessageId);

                return descriptions.Count > 0
                    ? string.Join(" ", descriptions)
                    : null;
            }
        }
        
        private string? ActiveOptionId =>
            IsOpen && _state.HighlightedIndex >= 0
                ? GetOptionId(_state.HighlightedIndex)
                : null;

        private SelectOption<TValue>? SelectedOption =>
            Options.FirstOrDefault(option =>
                EqualityComparer<TValue>.Default.Equals(option.Value, CurrentValue));

        private bool CanClear =>
            Clearable &&
            (!typeof(TValue).IsValueType ||
             Nullable.GetUnderlyingType(typeof(TValue)) is not null);

        private string RootClass =>
            string.Join(" ", new[]
            {
                "select",
                $"select--{Appearance.ToString().ToLowerInvariant()}",
                $"select--{Variant.ToString().ToLowerInvariant()}",
                $"select--{Presentation.ToString().ToLowerInvariant()}",
                $"select--{Size.ToString().ToLowerInvariant()}",
                $"select--{Shape.ToString().ToLowerInvariant()}",
                IsOpen ? "select--open" : null,
                Disabled ? "select--disabled" : null,
                CssClass,
                Class
            }.Where(value => !string.IsNullOrWhiteSpace(value)));

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            _state.SetOptions(Options);
        }
        
        private MenuOptionSize GetMenuOptionSize() =>
            Size switch
            {
                SelectSize.Small => MenuOptionSize.Small,
                SelectSize.Medium => MenuOptionSize.Medium,
                SelectSize.Large => MenuOptionSize.Large,
                _ => MenuOptionSize.Medium
            };

        private void ToggleOpen()
        {
            if (Disabled)
                return;

            if (IsOpen)
            {
                Close();
                return;
            }

            Open();
        }

        private void Open()
        {
            _state.Open(FindSelectedIndex());
        }

        private void Close()
        {
            _state.Close();
        }
        
        private int FindSelectedIndex()
        {
            for (var i = 0; i < Options.Count; i++)
            {
                if (IsSelected(Options[i]))
                    return i;
            }

            return -1;
        }

        private void SelectOption(SelectOption<TValue> option)
        {
            if (Disabled || option.Disabled)
                return;

            CurrentValue = option.Value;
            Close();
        }

        private void ClearSelection()
        {
            if (!CanClear || Disabled)
                return;

            CurrentValue = default!;
            Close();
        }

        private string GetOptionClass(
            int index,
            SelectOption<TValue> option)
        {
            return string.Join(" ", new[]
            {
                "select__option",
                IsHighlighted(index) ? "select__option--highlighted" : null,
                IsSelected(option) ? "select__option--selected" : null,
                option.Disabled ? "select__option--disabled" : null
            }.Where(value => !string.IsNullOrWhiteSpace(value)));
        }
        private void HandleKeyDown(KeyboardEventArgs args)
        {
            if (Disabled)
                return;

            switch (args.Key)
            {
                case "ArrowDown":
                    if (!IsOpen)
                        Open();
                    else
                        _state.HighlightNext();
                    break;

                case "ArrowUp":
                    if (!IsOpen)
                        Open();
                    else
                        _state.HighlightPrevious();
                    break;

                case "Home":
                    if (IsOpen)
                        _state.HighlightFirstEnabled();
                    break;

                case "End":
                    if (IsOpen)
                        _state.HighlightLastEnabled();
                    break;

                case "Enter":
                case " ":
                    if (!IsOpen)
                    {
                        Open();
                    }
                    else if (_state.GetHighlightedOption() is { } option)
                    {
                        SelectOption(option);
                    }
                    break;

                case "Escape":
                    Close();
                    break;
            }
        }

        private string GetOptionId(int index) =>
            $"{ListboxId}-option-{index}";

        private bool IsHighlighted(int index) =>
            _state.HighlightedIndex == index;

        private bool IsSelected(SelectOption<TValue> option) => EqualityComparer<TValue>.Default.Equals(option.Value, CurrentValue);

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
                $"The selected value '{value}' is not valid.";

            return false;
        }
    }
