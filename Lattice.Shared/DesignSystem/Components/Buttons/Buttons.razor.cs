using Lattice.Shared.DesignSystem.Components.Buttons;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.Buttons;

public partial class Buttons : ComponentBase, IAsyncDisposable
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
    
    [Parameter]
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

    [Parameter]
    public ButtonGroupPosition Position { get; set; } = ButtonGroupPosition.Standalone;
    // ── Appearance ─────────────────────────────────────

    [Parameter] public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
    [Parameter] public ButtonAppearance Appearance { get; set; } = ButtonAppearance.Solid;
    [Parameter] public ButtonSize Size { get; set; } = ButtonSize.Medium;
    [Parameter] public ButtonShape Shape { get; set; } = ButtonShape.Pill;

    // ── Content ────────────────────────────────────────

    [Parameter] public string? Label { get; set; }
    [Parameter] public string? LeadingIcon { get; set; }
    [Parameter] public string? TrailingIcon { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }

    // ── State ──────────────────────────────────────────

    [Parameter] public bool Toggle { get; set; }
    [Parameter] public bool Pressed { get; set; }
    [Parameter] public EventCallback<bool> PressedChanged { get; set; }

    // ── Content extras ─────────────────────────────────

    [Parameter] public string? Badge { get; set; }
    [Parameter] public string? BadgeVariant { get; set; }
    [Parameter] public string? Tooltip { get; set; }

    // ── Loading ────────────────────────────────────────

    [Parameter] public bool Loading { get; set; }
    [Parameter] public string? LoadingText { get; set; }
    [Parameter] public RenderFragment? LoadingContent { get; set; }

    // ── Behavior ───────────────────────────────────────

    [Parameter] public string Type { get; set; } = "button";
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public bool FullWidth { get; set; }

    [Parameter] public bool PreventDoubleClick { get; set; } = true;

    [Parameter] public EventCallback OnClick { get; set; }
    
    private bool IsRadioOption =>
        ParentGroup?.SelectionMode == ButtonGroupSelectionMode.Single;

    private bool IsMultipleOption =>
        ParentGroup?.SelectionMode == ButtonGroupSelectionMode.Multiple;

    private string ResolvedRole =>
        IsRadioOption ? "radio" : "button";

    private bool? ResolvedAriaChecked =>
        IsRadioOption ? IsGroupSelected : null;

    private bool? ResolvedAriaPressed =>
        IsMultipleOption ? IsGroupSelected :
        Toggle ? Pressed : null;

    private int ResolvedTabIndex =>
        IsRadioOption
            ? IsGroupSelected ? 0 : -1
            : TabIndex ?? 0;

    // ── HTML form semantics ────────────────────────────

    [Parameter] public string? Name { get; set; }
    [Parameter] public string? Value { get; set; }
    [Parameter] public string? Form { get; set; }

    // ── Accessibility ──────────────────────────────────

    [Parameter] public string? AccessibleLabel { get; set; }
    [Parameter] public string? AriaDescribedBy { get; set; }
    [Parameter] public string? AriaLabelledBy { get; set; }
    [Parameter] public string? AriaControls { get; set; }
    [Parameter] public bool? AriaExpanded { get; set; }
    [Parameter] public string? AriaHasPopup { get; set; }

    [Parameter] public int? TabIndex { get; set; }
    [Parameter] public bool AutoFocus { get; set; }

    // ── Customization ──────────────────────────────────

    [Parameter] public string? Class { get; set; }
    [Parameter] public string? Style { get; set; }
    [Parameter] public string? IconColor { get; set; }
    [Parameter] public string? IconSizeOverride { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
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
            IsGroupSelected
                ? "button--group-selected"
                : null,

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
            new[] { SizeStyle, Style }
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
