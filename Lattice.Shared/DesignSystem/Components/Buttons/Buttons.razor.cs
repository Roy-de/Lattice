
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
    private bool _pendingWidthAnimation;
    private bool _hasPreviousLabel;
    private bool _disposed;

    // Appearance

    [Parameter]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;

    [Parameter]
    public ButtonAppearance Appearance { get; set; } =
        ButtonAppearance.Solid;

    [Parameter]
    public ButtonSize Size { get; set; } = ButtonSize.Medium;

    [Parameter]
    public ButtonShape Shape { get; set; } = ButtonShape.Pill;

    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public string? LeadingIcon { get; set; }

    [Parameter]
    public string? TrailingIcon { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public string? AccessibleLabel { get; set; }

    // Behavior

    [Parameter]
    public string Type { get; set; } = "button";

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public bool Loading { get; set; }

    [Parameter]
    public bool FullWidth { get; set; }

    [Parameter]
    public EventCallback OnClick { get; set; }

    // Customization

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>?
        AdditionalAttributes { get; set; }

    // Derived values
    
    private string TypographyClass => Size switch
    {
        ButtonSize.Small => "button3",
        ButtonSize.Medium => "button2",
        ButtonSize.Large => "button1",
        _ => "button2"
    };

    private string IconSize => Size switch
    {
        ButtonSize.Small => "12",
        ButtonSize.Medium => "16",
        ButtonSize.Large => "24",
        _ => "16"
    };
    
    private string StrokeSize => Size switch
    {
        _ => "2.5"
    };

    private string SizeStyle => Size switch
    {
        ButtonSize.Small => IsIconOnly
            ? "padding: 8px; gap: 0;"
            : "padding: 8px 24px; gap: 8px;",

        ButtonSize.Medium => IsIconOnly
            ? "padding: 12px; gap: 0;"
            : "padding: 12px 32px; gap: 12px;",

        ButtonSize.Large => IsIconOnly
            ? "padding: 16px; gap: 0;"
            : "padding: 16px 38px; gap: 16px;",

        _ => IsIconOnly
            ? "padding: 12px; gap: 0;"
            : "padding: 12px 24px; gap: 8px;"
    };
    
    private string CssClass =>
        string.Join(" ",
            "button",
            $"button--{Variant.ToString().ToLowerInvariant()}",
            $"button--{Appearance.ToString().ToLowerInvariant()}",
            $"button--{Size.ToString().ToLowerInvariant()}",
            $"button--{Shape.ToString().ToLowerInvariant()}",
            IsIconOnly ? "button--icon-only" : "",
            FullWidth ? "button--full-width" : "",
            Disabled || Loading ? "is-disabled" : "",
            Class
        );

    private bool IsIconOnly =>
        string.IsNullOrWhiteSpace(Label) &&
        ChildContent is null &&
        !string.IsNullOrWhiteSpace(LeadingIcon) &&
        string.IsNullOrWhiteSpace(TrailingIcon);


    private async Task HandleClickAsync()
    {
        if (!Disabled && !Loading)
        {
            await OnClick.InvokeAsync();
        }
    }

    // JavaScript initialization

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _jsModule = await JsRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                "./_content/Lattice.Shared/DesignSystem/Components/Buttons/Buttons.razor.js"
            );

            await _jsModule.InvokeVoidAsync(
                "initialize",
                _buttonElement
            );
        }

        // Execute after every render that requires width animation.
        if (_pendingWidthAnimation && _jsModule is not null)
        {
            _pendingWidthAnimation = false;

            await _jsModule.InvokeVoidAsync(
                "animateWidth",
                _buttonElement
            );
        }
    }
    protected override async Task OnParametersSetAsync()
    {
        var currentLabel = Label;

        if (_hasPreviousLabel &&
            currentLabel != _previousLabel &&
            _jsModule is not null)
        {
            await _jsModule.InvokeVoidAsync(
                "captureWidth",
                _buttonElement
            );

            _pendingWidthAnimation = true;
        }

        _previousLabel = currentLabel;
        _hasPreviousLabel = true;
    }
    // Cleanup

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_jsModule is not null)
        {
            try
            {
                await _jsModule.InvokeVoidAsync(
                    "dispose",
                    _buttonElement
                );

                await _jsModule.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The Blazor circuit or browser connection has ended.
            }
        }
    }
}