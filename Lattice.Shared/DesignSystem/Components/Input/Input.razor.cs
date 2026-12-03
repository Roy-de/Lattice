using System.Globalization;
using Lattice.Shared.DesignSystem.Components.Input.Model;
using Lattice.Shared.DesignSystem.Components.Input.States;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Lattice.Shared.DesignSystem.Components.Input;

public partial class Input<TValue>
{
    protected InputState State { get; } = new();

    // Appearance

    [Parameter] public string? Label { get; set; }

    [Parameter] public string? Placeholder { get; set; }

    [Parameter] public InputType Type { get; set; } = InputType.Text;

    [Parameter] public InputSize Size { get; set; } = InputSize.Medium;

    [Parameter] public string? LeadingIcon { get; set; }

    [Parameter] public string? TrailingIcon { get; set; }

    [Parameter] public string? HelperText { get; set; }

    [Parameter] public string? ValidationMessage { get; set; }

    [Parameter] public InputValidationState? ValidationState { get; set; }

    [Parameter] public string? Class { get; set; }

    [Parameter] public string? Style { get; set; }

    // Behavior

    [Parameter] public bool Disabled { get; set; }

    [Parameter] public bool ReadOnly { get; set; }

    [Parameter] public bool Required { get; set; }

    [Parameter] public bool Clearable { get; set; }

    [Parameter] public bool ShowPasswordStrength { get; set; }

    [Parameter] public IReadOnlyList<InputRequirement> Requirements { get; set; } = Array.Empty<InputRequirement>();
    
    [Parameter] public RenderFragment? LeadingContent { get; set; }

    [Parameter] public RenderFragment? TrailingContent { get; set; }
    
    [Parameter] public bool Copyable { get; set; }

    [Parameter] public string CopyLabel { get; set; } = "Copy";

    [Parameter] public string CopiedLabel { get; set; } = "Copied";

    // Derived state

    protected bool IsFilled => State.IsFilled;

    protected bool IsPasswordVisible => State.IsPasswordVisible;

    protected bool HasValidationErrors => EditContext?.GetValidationMessages(FieldIdentifier).Any() ?? false;

    // Accessibility

    [Parameter] public string? Id { get; set; }

    private readonly string _generatedId = $"lattice-input-{Guid.NewGuid():N}";


    protected int PasswordStrengthScore
    {
        get
        {
            var password = CurrentValueAsString ?? string.Empty;

            if (string.IsNullOrEmpty(password))
                return 0;

            var score = 0;

            if (password.Length >= 4)
                score++;

            if (password.Length >= 12)
                score++;

            if (password.Any(char.IsLower) &&
                password.Any(char.IsUpper))
                score++;

            if (password.Any(char.IsDigit) &&
                password.Any(c => !char.IsLetterOrDigit(c)))
                score++;

            return score;
        }
    }

    protected string PasswordStrengthLabel => PasswordStrengthScore switch
    {
        0 => string.Empty,
        1 => "Weak",
        2 => "Fair",
        3 => "Good",
        4 => "Strong",
        _ => string.Empty
    };

    protected string PasswordStrengthClass => PasswordStrengthScore switch
    {
        1 => "weak",
        2 => "fair",
        3 => "good",
        4 => "strong",
        _ => "empty"
    };

    protected string GetPasswordStrengthSegmentClass(int segment)
    {
        if (segment > PasswordStrengthScore)
            return "password-strength__segment";

        return $"password-strength__segment is-active password-strength__segment--{PasswordStrengthClass}";
    }

    protected string ResolvedId =>
        Id
        ?? AdditionalAttributes?.GetValueOrDefault("id")?.ToString()
        ?? _generatedId;

    protected string HelperTextId => $"{ResolvedId}-helper";

    protected string ValidationMessageId => $"{ResolvedId}-validation";

    protected string? DescribedBy
    {
        get
        {
            var descriptions = new List<string>();

            if (!string.IsNullOrWhiteSpace(EffectiveValidationMessage))
                descriptions.Add(ValidationMessageId);
            else if (!string.IsNullOrWhiteSpace(HelperText))
                descriptions.Add(HelperTextId);

            return descriptions.Count > 0
                ? string.Join(" ", descriptions)
                : null;
        }
    }

    protected InputValidationState EffectiveValidationState
    {
        get
        {
            if (ValidationState.HasValue)
                return ValidationState.Value;

            if (!string.IsNullOrWhiteSpace(ValidationMessage))
                return InputValidationState.Invalid;

            if (HasValidationErrors)
                return InputValidationState.Invalid;

            return InputValidationState.None;
        }
    }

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

    protected string ResolvedHtmlType =>
        Type switch
        {
            InputType.Text => "text",
            InputType.Email => "email",
            InputType.Password =>
                IsPasswordVisible ? "text" : "password",
            InputType.Number => "number",
            InputType.Search => "search",
            InputType.Telephone => "tel",
            InputType.Url => "url",
            _ => "text"
        };

    protected string RootClass =>
        string.Join(
            " ",
            new[]
            {
                "input",
                $"input--{Size.ToString().ToLowerInvariant()}",
                $"input--{EffectiveValidationState.ToString().ToLowerInvariant()}",
                State.IsHovered ? "is-hovered" : null,
                State.IsFocused ? "is-focused" : null,
                State.IsFilled ? "is-filled" : null,
                Disabled ? "is-disabled" : null,
                ReadOnly ? "is-readonly" : null,
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x))
        );

    protected string InputCssClass =>
        string.Join(
            " ",
            new[]
            {
                CssClass,
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x))
        );

    protected string? RootStyle => Style;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        State.SetDisabled(Disabled);
        State.SetReadOnly(ReadOnly);
        SynchronizeValueState();
    }

    private void SynchronizeValueState()
    {
        State.SetFilled(
            !string.IsNullOrEmpty(CurrentValueAsString)
        );
    }

    // Input events

    protected void HandleInput(ChangeEventArgs args)
    {
        CurrentValueAsString = args.Value?.ToString();

        State.SetFilled(
            !string.IsNullOrEmpty(args.Value?.ToString())
        );
    }

    protected void HandleFocus(FocusEventArgs args)
    {
        State.SetFocused(true);
    }

    // Password visibility

    protected void TogglePasswordVisibility()
    {
        if (Type != InputType.Password || Disabled)
            return;

        State.TogglePasswordVisibility();
    }

    protected void ClearValue()
    {
        if (Disabled || ReadOnly)
            return;

        CurrentValue = default!;

        SynchronizeValueState();
    }

    protected bool CanClear =>
        Clearable &&
        IsFilled &&
        !Disabled &&
        !ReadOnly;

    // Blazor value conversion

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
            $"The {FieldIdentifier.FieldName} field is not valid.";

        return false;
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
            ? "input__requirement is-satisfied"
            : "input__requirement";
    }
}