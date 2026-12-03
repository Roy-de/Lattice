using System.Globalization;
using Lattice.Shared.DesignSystem.Components.Input.Model;
using Lattice.Shared.DesignSystem.Components.Input.States;
using Lattice.Shared.DesignSystem.Components.Text.Highlight.Model;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Lattice.Shared.DesignSystem.Components.Text;

public partial class TextArea : InputBase<string>
{
    // Appearance
    [Parameter] public string? Label { get; set; }
    [Parameter] public string? Placeholder { get; set; }
    [Parameter] public InputSize Size { get; set; } = InputSize.Medium;
    [Parameter] public string? HelperText { get; set; }
    [Parameter] public string? ValidationMessage { get; set; }
    [Parameter] public InputValidationState? ValidationState { get; set; }
    [Parameter] public string? Class { get; set; }
    [Parameter] public string? Style { get; set; }

    // Content
    [Parameter] public RenderFragment? LeadingContent { get; set; }
    [Parameter] public RenderFragment? TrailingContent { get; set; }

    // Behavior
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public bool ReadOnly { get; set; }
    [Parameter] public bool Required { get; set; }
    [Parameter] public bool Clearable { get; set; }
    [Parameter] public bool Resizable { get; set; } = true;
    [Parameter] public bool SpellCheck { get; set; } = true;

    // Dimensions
    [Parameter] public int Rows { get; set; } = 4;
    [Parameter] public int? MaxLength { get; set; }

    // Character count
    [Parameter] public bool ShowCharacterCount { get; set; }

    // Requirements
    [Parameter]
    public IReadOnlyList<InputRequirement> Requirements { get; set; }
        = Array.Empty<InputRequirement>();

    // Accessibility
    [Parameter] public string? Id { get; set; }

    private readonly string _generatedId =
        $"lattice-textarea-{Guid.NewGuid():N}";
    
    protected int CharacterCount => CurrentValueAsString?.Length ?? 0;
    
    [Parameter]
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