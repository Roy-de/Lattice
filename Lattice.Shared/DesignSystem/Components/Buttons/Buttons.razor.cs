using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.Buttons;

[LatticeComponent(
    Name = "Button",
    Description = "Triggers an action or navigation when activated.",
    Category = "Actions",
    Icon = "mouse-pointer-click")]
public partial class Buttons : LatticeComponentBase, IAsyncDisposable
{
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = null!;

    private ElementReference _buttonElement;
    private IJSObjectReference? _jsModule;

    private string? _previousLabel;
    private string? _previousBadge;
    private string? _previousLoadingText;
    private string? _previousLeadingIcon;
    private string? _previousTrailingIcon;

    private bool _previousLoading;
    private bool _pendingWidthAnimation;
    private bool _hasPreviousSnapshot;
    private bool _isExecuting;
    private bool _disposed;
    
    [CascadingParameter]
    public ButtonGroup? ParentGroup { get; set; }
    
    [Parameter, LatticeParameter("Provides the value used to select this button within a group.")]
    public string? SelectionValue { get; set; }

// Group settings take precedence when the button is inside a group.
    private ButtonVariant ResolvedVariant => ParentGroup?.Variant ?? Variant;
    

    private bool IsGroupSelected => ParentGroup?.IsSelected(SelectionValue) == true;

    private ButtonAppearance ResolvedAppearance =>
        ParentGroup is not null && ParentGroup.SelectionMode != ButtonGroupSelectionMode.None
            ? IsGroupSelected
                ? ParentGroup.SelectedAppearance
                : ParentGroup.UnselectedAppearance
            : ParentGroup?.Appearance ?? Appearance;

    private ButtonSize ResolvedSize => ParentGroup?.Size ?? Size;

    private ButtonShape ResolvedShape => ParentGroup?.Shape ?? Shape;

    [Parameter, LatticeParameter("Sets the button's position within a button group.")]
    public ButtonGroupPosition Position { get; set; } = ButtonGroupPosition.Standalone;
    // ── Appearance ─────────────────────────────────────

    [Parameter, LatticeParameter("Sets the button's visual variant.")] public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
    [Parameter, LatticeParameter("Sets the button's appearance style.")] public ButtonAppearance Appearance { get; set; } = ButtonAppearance.Solid;
    [Parameter, LatticeParameter("Sets the button's size.")] public ButtonSize Size { get; set; } = ButtonSize.Medium;
    [Parameter, LatticeParameter("Sets the button's shape.")] public ButtonShape Shape { get; set; } = ButtonShape.Pill;

    // ── Content ────────────────────────────────────────

    [Parameter, LatticeParameter("Sets the button's text label.")] public string? Label { get; set; }
    [Parameter, LatticeParameter("Sets the icon displayed before the button label.")] public string? LeadingIcon { get; set; }
    [Parameter, LatticeParameter("Sets the icon displayed after the button label.")] public string? TrailingIcon { get; set; }
    [Parameter, LatticeParameter("Renders custom content inside the button.")] public RenderFragment? ChildContent { get; set; }

    // ── State ──────────────────────────────────────────

    [Parameter, LatticeParameter("Enables toggle-button behavior.")] public bool Toggle { get; set; }
    [Parameter, LatticeParameter("Sets whether the toggle button is pressed.")] public bool Pressed { get; set; }
    [Parameter, LatticeParameter("Notifies when the pressed state changes.")] public EventCallback<bool> PressedChanged { get; set; }

    // ── Content extras ─────────────────────────────────

    [Parameter, LatticeParameter("Displays a badge with the supplied text on the button.")] public string? Badge { get; set; }
    [Parameter, LatticeParameter("Sets the visual variant for the button badge.")] public string? BadgeVariant { get; set; }
    [Parameter, LatticeParameter("Sets explanatory text displayed as a tooltip.")] public string? Tooltip { get; set; }

    // ── Loading ────────────────────────────────────────

    [Parameter, LatticeParameter("Displays the button in its loading state.")] public bool Loading { get; set; }
    [Parameter, LatticeParameter("Sets the accessible text shown while loading.")] public string? LoadingText { get; set; }
    [Parameter, LatticeParameter("Renders custom content while the button is loading.")] public RenderFragment? LoadingContent { get; set; }

    // ── Behavior ───────────────────────────────────────

    [Parameter, LatticeParameter("Sets the button's HTML type.")] public string Type { get; set; } = "button";
    [Parameter, LatticeParameter("Prevents the button from being activated.")] public bool Disabled { get; set; }
    [Parameter, LatticeParameter("Makes the button fill its available width.")] public bool FullWidth { get; set; }

    [Parameter, LatticeParameter("Prevents repeated clicks while an action is executing.")] public bool PreventDoubleClick { get; set; } = true;

    [Parameter, LatticeParameter("Notifies when the button is clicked.")] public EventCallback OnClick { get; set; }
    
    // ── Surface and elevation ─────────────────────────────

    [Parameter, LatticeParameter("Sets the button's elevation.")]
    public ButtonElevation Elevation { get; set; } = ButtonElevation.Flat;

    [Parameter, LatticeParameter("Enables a gradient background on solid buttons.")]
    public bool Gradient { get; set; }

    [Parameter, LatticeParameter("Sets the gradient's starting color.")]
    public string? GradientStart { get; set; }

    [Parameter, LatticeParameter("Sets the gradient's ending color.")]
    public string? GradientEnd { get; set; }

    [Parameter, LatticeParameter("Sets the gradient's direction.")]
    public string GradientAngle { get; set; } = "135deg";

    [Parameter, LatticeParameter("Sets the gradient button text color.")]
    public string? GradientTextColor { get; set; }

    [Parameter, LatticeParameter("Sets the gradient button icon color.")]
    public string? GradientIconColor { get; set; }
    
    private bool IsRadioOption => ParentGroup?.SelectionMode == ButtonGroupSelectionMode.Single;

    private bool IsMultipleOption => ParentGroup?.SelectionMode == ButtonGroupSelectionMode.Multiple;

    private string ResolvedRole => IsRadioOption ? "radio" : "button";

    private bool? ResolvedAriaChecked =>
        IsRadioOption ? IsGroupSelected : null;

    private bool? ResolvedAriaPressed =>
        IsMultipleOption ? IsGroupSelected :
        Toggle ? Pressed : null;
    
    private ButtonElevation ResolvedElevation =>
        ParentGroup is not null && !IsGroupSelected
            ? ButtonElevation.Flat
            : Elevation;

    private bool ResolvedGradient =>
        Gradient || ResolvedVariant == ButtonVariant.Gradient;

    private int ResolvedTabIndex =>
        IsRadioOption
            ? IsGroupSelected ? 0 : -1
            : TabIndex ?? 0;

    // ── HTML form semantics ────────────────────────────

    [Parameter, LatticeParameter("Sets the button's form field name.")] public string? Name { get; set; }
    [Parameter, LatticeParameter("Sets the value submitted with the button.")] public string? Value { get; set; }
    [Parameter, LatticeParameter("Associates the button with a form by its id.")] public string? Form { get; set; }

    // ── Accessibility ──────────────────────────────────

    [Parameter, LatticeParameter("Sets the accessible name of the button.")] public string? AccessibleLabel { get; set; }
    [Parameter, LatticeParameter("References elements that describe the button.")] public string? AriaDescribedBy { get; set; }
    [Parameter, LatticeParameter("References the element that labels the button.")] public string? AriaLabelledBy { get; set; }
    [Parameter, LatticeParameter("References the element controlled by the button.")] public string? AriaControls { get; set; }
    [Parameter, LatticeParameter("Sets whether the controlled element is expanded.")] public bool? AriaExpanded { get; set; }
    [Parameter, LatticeParameter("Sets the type of popup the button controls.")] public string? AriaHasPopup { get; set; }

    [Parameter, LatticeParameter("Sets the button's tab order position.")] public int? TabIndex { get; set; }
    [Parameter, LatticeParameter("Focuses the button automatically when rendered.")] public bool AutoFocus { get; set; }

    // ── Customization ──────────────────────────────────

    [Parameter, LatticeParameter("Adds CSS classes to the button.")] public string? Class { get; set; }
    [Parameter, LatticeParameter("Sets inline CSS styles on the button.")] public string? Style { get; set; }
    [Parameter, LatticeParameter("Sets the color used by button icons.")] public string? IconColor { get; set; }
    [Parameter, LatticeParameter("Overrides the default size of button icons.")] public string? IconSizeOverride { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the button element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    // ── Derived state ──────────────────────────────────

    private bool IsBusy => Loading || _isExecuting;
    
    private ButtonGroupPosition ResolvedPosition =>
        ParentGroup?.Layout == ButtonGroupLayout.Tabbed
            ? ButtonGroupPosition.Standalone
            : Position;

    private bool IsDisabled =>
        Disabled ||
        Loading ||
        (PreventDoubleClick && _isExecuting);

    private bool IsIconOnly =>
        string.IsNullOrWhiteSpace(Label) &&
        ChildContent is null &&
        !string.IsNullOrWhiteSpace(LeadingIcon) &&
        string.IsNullOrWhiteSpace(TrailingIcon);


    private string TypographyClass => ResolvedSize switch
    {
        ButtonSize.Small => "button3",
        ButtonSize.Medium => "button2",
        ButtonSize.Large => "button1",
        _ => "button2"
    };

    private string DefaultIconSize => ResolvedSize switch
    {
        ButtonSize.Small => "12",
        ButtonSize.Medium => "16",
        ButtonSize.Large => "24",
        _ => "16"
    };

    private string ResolvedIconSize =>
        string.IsNullOrWhiteSpace(IconSizeOverride)
            ? DefaultIconSize
            : IconSizeOverride;

    private string StrokeSize => "3";

    private string SizeStyle => ResolvedSize switch
    {
        ButtonSize.Small => IsIconOnly
            ? "width: 28px; height: 28px; padding: 0; gap: 0;"
            : "padding: 6px 10px; gap: 4px;",

        ButtonSize.Medium => IsIconOnly
            ? "width: 36px; height: 36px; padding: 0; gap: 0;"
            : "padding: 8px 14px; gap: 6px;",

        ButtonSize.Large => IsIconOnly
            ? "width: 48px; height: 48px; padding: 0; gap: 0;"
            : "padding: 10px 24px; gap: 8px;",

        _ => "padding: 8px 14px; gap: 6px;"
    };
    
    private string CssClass => string.Join(" ",
        new[]
        {
            "button",
            $"button--{ResolvedVariant.ToString().ToLowerInvariant()}",
            $"button--{ResolvedAppearance.ToString().ToLowerInvariant()}",
            $"button--{ResolvedSize.ToString().ToLowerInvariant()}",
            $"button--{ResolvedShape.ToString().ToLowerInvariant()}",
            $"button--group-{ResolvedPosition.ToString().ToLowerInvariant()}",
            ParentGroup is not null ? "button--group-item" : null,
            ParentGroup?.SelectionMode != ButtonGroupSelectionMode.None &&
            IsGroupSelected ? "button--group-selected" : null,

            IsIconOnly ? "button--icon-only" : null,
            FullWidth ? "button--full-width" : null,
            Toggle ? "button--toggle" : null,
            Toggle && Pressed ? "is-selected" : null,
            Loading ? "is-loading" : null,
            IsBusy ? "is-busy" : null,
            IsDisabled ? "is-disabled" : null,

            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string ResolvedStyle =>
        string.Join(" ",
            new[]
                {
                    SizeStyle,

                    ResolvedGradient
                        ? $"--button-gradient-start: {GradientStart ?? "var(--button-gradient-start-default)"};"
                        : null,

                    ResolvedGradient
                        ? $"--button-gradient-end: {GradientEnd ?? "var(--button-gradient-end-default)"};"
                        : null,

                    ResolvedGradient
                        ? $"--button-gradient-angle: {GradientAngle};"
                        : null,

                    !string.IsNullOrWhiteSpace(GradientTextColor)
                        ? $"--button-gradient-text-color: {GradientTextColor};"
                        : null,

                    !string.IsNullOrWhiteSpace(GradientIconColor)
                        ? $"--button-gradient-icon-color: {GradientIconColor};"
                        : null,

                    Style
                }
                .Where(x => !string.IsNullOrWhiteSpace(x)));


    // ── Click handling ─────────────────────────────────

    private async Task HandleClickAsync()
    {
        if (IsDisabled)
            return;

        // Handle group selection independently of button execution.
        if (ParentGroup is not null &&
            ParentGroup.SelectionMode != ButtonGroupSelectionMode.None)
        {
            await ParentGroup.SelectAsync(SelectionValue);
        }

        // Handle individual toggle state.
        if (Toggle)
        {
            await PressedChanged.InvokeAsync(!Pressed);
        }

        // No execution lock is necessary when there is no click handler.
        if (!OnClick.HasDelegate)
            return;

        // Prevent concurrent execution of the click handler.
        if (PreventDoubleClick && _isExecuting)
            return;

        _isExecuting = true;

        try
        {
            StateHasChanged();

            await OnClick.InvokeAsync();
        }
        finally
        {
            _isExecuting = false;

            await InvokeAsync(StateHasChanged);
        }
    }

    // ── Parameter change tracking ──────────────────────

    protected override async Task OnParametersSetAsync()
    {
        bool contentChanged =
            Label != _previousLabel ||
            Badge != _previousBadge ||
            LoadingText != _previousLoadingText ||
            LeadingIcon != _previousLeadingIcon ||
            TrailingIcon != _previousTrailingIcon ||
            Loading != _previousLoading;

        if (_hasPreviousSnapshot &&
            contentChanged &&
            _jsModule is not null)
        {
            await _jsModule.InvokeVoidAsync(
                "captureWidth",
                _buttonElement);

            _pendingWidthAnimation = true;
        }

        _previousLabel = Label;
        _previousBadge = Badge;
        _previousLoadingText = LoadingText;
        _previousLeadingIcon = LeadingIcon;
        _previousTrailingIcon = TrailingIcon;
        _previousLoading = Loading;

        _hasPreviousSnapshot = true;
    }

    // ── JavaScript initialization ──────────────────────

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _jsModule = await JsRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                "./_content/Lattice.Shared/DesignSystem/Components/Buttons/Buttons.razor.js");

            await _jsModule.InvokeVoidAsync(
                "initialize",
                _buttonElement);

            if (AutoFocus)
            {
                await _jsModule.InvokeVoidAsync(
                    "focus",
                    _buttonElement);
            }
        }

        if (_pendingWidthAnimation && _jsModule is not null)
        {
            _pendingWidthAnimation = false;

            await _jsModule.InvokeVoidAsync(
                "animateWidth",
                _buttonElement);
        }
    }

    // ── Cleanup ────────────────────────────────────────

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_jsModule is null)
            return;

        try
        {
            await _jsModule.InvokeVoidAsync(
                "dispose",
                _buttonElement);

            await _jsModule.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The Blazor circuit has already disconnected.
        }
    }
}
