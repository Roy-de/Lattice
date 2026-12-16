using System.Globalization;
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Input.Model;
using Lattice.Shared.DesignSystem.Components.Input.States;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Lattice.Shared.DesignSystem.Components.Input;

[LatticeComponent(
    Name = "InputC",
    Description = "Captures a single-line value with configurable appearance and validation.",
    Category = "Forms",
    Icon = "text-cursor-input")]
public partial class InputC<TValue> : LatticeInputBase<TValue>
{
    protected InputState State { get; } = new();

    // Appearance

    [Parameter]
    [LatticeParameter("This contains the actual label of the field users will see " +
                      "before filling in the input details")]
    public string? Label { get; set; }

    [Parameter, LatticeParameter("Sets the placeholder shown when the input is empty.")]
    public string? Placeholder { get; set; }

    [Parameter, LatticeParameter("Sets the HTML input type.")]
    public InputType Type { get; set; } = InputType.Text;

    [Parameter, LatticeParameter("Sets the input's size.")]
    public InputSize Size { get; set; } = InputSize.Medium;

    [Parameter, LatticeParameter("Sets the icon displayed before the input.")]
    public string? LeadingIcon { get; set; }

    [Parameter, LatticeParameter("Sets the icon displayed after the input.")]
    public string? TrailingIcon { get; set; }

    [Parameter, LatticeParameter("Displays helper text below the input.")]
    public string? HelperText { get; set; }

    [Parameter, LatticeParameter("Sets a validation message to display for the input.")]
    public string? ValidationMessage { get; set; }

    [Parameter, LatticeParameter("Sets the input's validation state.")]
    public InputValidationState? ValidationState { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the input.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the input.")]
    public string? Style { get; set; }

    // Behavior

    [Parameter, LatticeParameter("Prevents the input from being changed.")]
    public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Allows the input value to be viewed but not edited.")]
    public bool ReadOnly { get; set; }

    [Parameter, LatticeParameter("Marks the input as required.")]
    public bool Required { get; set; }

    [Parameter, LatticeParameter("Displays a control for clearing the input value.")]
    public bool Clearable { get; set; }

    [Parameter, LatticeParameter("Displays password strength feedback for password inputs.")]
    public bool ShowPasswordStrength { get; set; }

    [Parameter, LatticeParameter("Provides requirements used to evaluate the input value.")]
    public IReadOnlyList<InputRequirement> Requirements { get; set; } = Array.Empty<InputRequirement>();

    [Parameter, LatticeParameter("Renders custom content before the input control.")]
    public RenderFragment? LeadingContent { get; set; }

    [Parameter, LatticeParameter("Renders custom content after the input control.")]
    public RenderFragment? TrailingContent { get; set; }

    [Parameter, LatticeParameter("Displays a control for copying the input value.")]
    public bool Copyable { get; set; }

    [Parameter, LatticeParameter("Sets the accessible label for the copy control.")]
    public string CopyLabel { get; set; } = "Copy";

    [Parameter, LatticeParameter("Sets the label displayed after the value is copied.")]
    public string CopiedLabel { get; set; } = "Copied";

    [Parameter]
    [LatticeParameter("Controls whether contextual footer content is displayed.")]
    public bool FooterVisible { get; set; } = true;

    [Parameter]
    [LatticeParameter("Optional title displayed in the input footer.")]
    public string? FooterTitle { get; set; }

    [Parameter]
    [LatticeParameter("Optional description displayed in the input footer.")]
    public string? FooterDescription { get; set; }

    [Parameter]
    [LatticeParameter("Optional icon displayed in the input footer.")]
    public string? FooterIcon { get; set; }

    private string FooterVariant =>
        EffectiveValidationState switch
        {
            InputValidationState.Valid => "success",
            InputValidationState.Warning => "warning",
            InputValidationState.Invalid => "error",
            InputValidationState.Info => "info",
            _ => "default"
        };

    private string FooterClass =>
        $"input-footer{(ShowFooterContent ? string.Empty : " is-footer-hidden")}";

    private string InputShellClass =>
        $"input-shell{(EffectiveValidationState == InputValidationState.Invalid ? " has-error" : string.Empty)}" +
        $"{(EffectiveValidationState == InputValidationState.Valid ? " has-success" : string.Empty)}";

    private bool ShowFooterContent =>
        FooterVisible &&
        (
            !string.IsNullOrWhiteSpace(ResolvedFooterTitle) ||
            !string.IsNullOrWhiteSpace(ResolvedFooterDescription) ||
            Requirements.Count > 0 ||
            (Type == InputType.Password && ShowPasswordStrength)
        );

    private string? ResolvedFooterTitle =>
        FooterTitle ??
        (EffectiveValidationState switch
        {
            InputValidationState.Invalid => "Invalid input",
            InputValidationState.Warning => "Check this value",
            InputValidationState.Valid => "Validation successful",
            _ => !string.IsNullOrWhiteSpace(HelperText) ? "Helpful information" : null
        });

    private string? ResolvedFooterDescription =>
        FooterDescription ??
        EffectiveValidationMessage ??
        HelperText;

    private string ResolvedFooterIcon =>
        !string.IsNullOrWhiteSpace(FooterIcon)
            ? FooterIcon
            : FooterVariant switch
            {
                "success" => "check-circle",
                "warning" => "alert-triangle",
                "error" => "x-circle",
                _ => "info"
            };

    private string ResolvedIconSize =>
        Size == InputSize.Large ? "18" :
        Size == InputSize.Medium ? "16" : "14";

    private string FooterContentId => $"{ResolvedId}-footer";
    private string FooterDescriptionId => $"{ResolvedId}-footer-description";

    // Derived state

    protected bool IsFilled => State.IsFilled;

    protected bool IsPasswordVisible => State.IsPasswordVisible;

    protected bool HasValidationErrors => EditContext?.GetValidationMessages(FieldIdentifier).Any() ?? false;

    // Accessibility

    [Parameter, LatticeParameter("Sets the input element's id.")]
    public string? Id { get; set; }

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

    private string GetRequirementClass(InputRequirement requirement)
    {
        return IsRequirementSatisfied(requirement)
            ? "requirement is-passed"
            : "requirement";
    }
}