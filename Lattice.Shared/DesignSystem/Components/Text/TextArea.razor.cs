using System.Globalization;
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Input.Model;
using Lattice.Shared.DesignSystem.Components.Input.States;
using Lattice.Shared.DesignSystem.Components.Text.Highlight.Model;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Lattice.Shared.DesignSystem.Components.Text;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "TextArea",
    Description = "Captures multi-line text with form binding and validation support.",
    Category = "Forms",
    Icon = "text-cursor-input")]
public partial class TextArea : LatticeInputBase<string>
{
    // Appearance
    [Parameter, LatticeParameter("Sets the text area label.")] public string? Label { get; set; }
    [Parameter, LatticeParameter("Sets the placeholder shown when the text area is empty.")] public string? Placeholder { get; set; }
    [Parameter, LatticeParameter("Sets the text area's size.")] public InputSize Size { get; set; } = InputSize.Medium;
    [Parameter, LatticeParameter("Displays helper text below the text area.")] public string? HelperText { get; set; }
    [Parameter, LatticeParameter("Sets a validation message to display for the text area.")] public string? ValidationMessage { get; set; }
    [Parameter, LatticeParameter("Sets the text area's validation state.")] public InputValidationState? ValidationState { get; set; }
    [Parameter, LatticeParameter("Adds CSS classes to the text area.")] public string? Class { get; set; }
    [Parameter, LatticeParameter("Sets inline CSS styles on the text area.")] public string? Style { get; set; }

    // Content
    [Parameter, LatticeParameter("Renders custom content before the text area.")] public RenderFragment? LeadingContent { get; set; }
    [Parameter, LatticeParameter("Renders custom content after the text area.")] public RenderFragment? TrailingContent { get; set; }

    // Behavior
    [Parameter, LatticeParameter("Prevents the text area from being changed.")] public bool Disabled { get; set; }
    [Parameter, LatticeParameter("Allows the text to be viewed but not edited.")] public bool ReadOnly { get; set; }
    [Parameter, LatticeParameter("Marks the text area as required.")] public bool Required { get; set; }
    [Parameter, LatticeParameter("Displays a control for clearing the text area value.")] public bool Clearable { get; set; }
    [Parameter, LatticeParameter("Allows the text area to be resized by the user.")] public bool Resizable { get; set; } = true;
    [Parameter, LatticeParameter("Enables browser spell checking for the text area.")] public bool SpellCheck { get; set; } = true;

    // Dimensions
    [Parameter, LatticeParameter("Sets the number of visible text rows.")] public int Rows { get; set; } = 4;
    [Parameter, LatticeParameter("Sets the maximum number of characters allowed.")] public int? MaxLength { get; set; }

    // Character count
    [Parameter, LatticeParameter("Displays the current character count.")] public bool ShowCharacterCount { get; set; }

    // Requirements
    [Parameter, LatticeParameter("Provides requirements used to evaluate the text area value.")]
    public IReadOnlyList<InputRequirement> Requirements { get; set; }
        = Array.Empty<InputRequirement>();

    // Accessibility
    [Parameter, LatticeParameter("Sets the text area element's id.")] public string? Id { get; set; }

    private readonly string _generatedId =
        $"lattice-textarea-{Guid.NewGuid():N}";
    
    protected int CharacterCount => CurrentValueAsString?.Length ?? 0;
    
    [Parameter, LatticeParameter("Sets the visual style for text that exceeds the maximum length.")]
    public HighlightVariant OverflowVariant { get; set; } = HighlightVariant.Error;

    protected int ExcessCharacterCount =>
        MaxLength.HasValue
            ? Math.Max(0, CharacterCount - MaxLength.Value)
            : 0;

    protected bool IsOverLimit => ExcessCharacterCount > 0;

    protected string ResolvedId =>
        Id
        ?? AdditionalAttributes?.GetValueOrDefault("id")?.ToString()
        ?? _generatedId;

    protected string HelperTextId => $"{ResolvedId}-helper";
    protected string ValidationMessageId => $"{ResolvedId}-validation";
    protected string RequirementsId => $"{ResolvedId}-requirements";
    protected string CharacterCountId => $"{ResolvedId}-character-count";

    protected string? EffectiveValidationMessage
    {
        get
        {
            var formMessage = EditContext?
                .GetValidationMessages(FieldIdentifier)
                .FirstOrDefault();

            return formMessage ?? ValidationMessage;
        }
    }

    protected bool HasValidationErrors =>
        EditContext?.GetValidationMessages(FieldIdentifier).Any() ?? false;

    protected InputValidationState EffectiveValidationState
    {
        get
        {
            if (ValidationState.HasValue)
                return ValidationState.Value;

            if (!string.IsNullOrWhiteSpace(EffectiveValidationMessage))
                return InputValidationState.Invalid;

            if (HasValidationErrors)
                return InputValidationState.Invalid;

            return InputValidationState.None;
        }
    }

    protected string? DescribedBy
    {
        get
        {
            var descriptions = new List<string>();

            if (!string.IsNullOrWhiteSpace(EffectiveValidationMessage))
                descriptions.Add(ValidationMessageId);
            else if (!string.IsNullOrWhiteSpace(HelperText))
                descriptions.Add(HelperTextId);

            if (Requirements.Count > 0)
                descriptions.Add(RequirementsId);

            if (ShowCharacterCount)
                descriptions.Add(CharacterCountId);

            return descriptions.Count > 0
                ? string.Join(" ", descriptions)
                : null;
        }
    }

    protected string RootClass =>
        string.Join(
            " ",
            new[]
            {
                "textarea",
                $"textarea--{Size.ToString().ToLowerInvariant()}",
                $"textarea--{EffectiveValidationState.ToString().ToLowerInvariant()}",
                Disabled ? "is-disabled" : null,
                ReadOnly ? "is-readonly" : null,
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

    protected bool CanClear =>
        Clearable &&
        !string.IsNullOrEmpty(CurrentValueAsString) &&
        !Disabled &&
        !ReadOnly;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        if (Rows < 1)
            Rows = 1;
    }

    protected void HandleInput(ChangeEventArgs args)
    {
        if (Disabled || ReadOnly)
            return;

        CurrentValueAsString = args.Value?.ToString();
    }

    protected void ClearValue()
    {
        if (Disabled || ReadOnly)
            return;

        CurrentValue = string.Empty;
    }

    protected bool IsRequirementSatisfied(InputRequirement requirement)
    {
        return InputRequirementEvaluator.IsSatisfied(
            CurrentValueAsString,
            requirement);
    }

    protected string GetRequirementClass(InputRequirement requirement)
    {
        return IsRequirementSatisfied(requirement)
            ? "textarea__requirement is-satisfied"
            : "textarea__requirement";
    }

    protected override bool TryParseValueFromString(string? value, out string result, out string? validationErrorMessage)
    {
        result = value ?? string.Empty;
        validationErrorMessage = null;

        return true;
    }
}