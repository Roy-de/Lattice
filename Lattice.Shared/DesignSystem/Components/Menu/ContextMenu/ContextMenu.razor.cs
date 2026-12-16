using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Menu.ContextMenu.Model;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.Menu.ContextMenu;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "ContextMenu",
    Description = "Provides context-specific actions from a menu.",
    Category = "Navigation",
    Icon = "mouse-pointer-2")]
public partial class ContextMenu : LatticeComponentBase, IAsyncDisposable
{
    private ElementReference _rootElement;
    private ElementReference _triggerElement;
    private ElementReference _contextTargetElement;
    private ElementReference _menuElement;

    private IJSObjectReference? _jsModule;
    private DotNetObjectReference<ContextMenu>? _dotNetReference;

    private int _menuId;

    private bool _isOpen;
    private bool _isAttached;
    private bool _disposed;

    private bool _openedByContext;
    private bool _restoreFocusOnClose;

    private double? _contextX;
    private double? _contextY;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    // Content

    [Parameter, LatticeParameter("Renders the content that opens the context menu.")]
    public RenderFragment? TriggerContent { get; set; }

    [Parameter, LatticeParameter("Renders content shown when the context menu is opened.")]
    public RenderFragment? ContextContent { get; set; }

    [Parameter, LatticeParameter("Renders the context menu's items.")]
    public RenderFragment? ChildContent { get; set; }
    [Parameter, LatticeParameter(
         "Renders content in the context menu's header card.")]
    public RenderFragment? HeaderContent { get; set; }

    [Parameter, LatticeParameter(
         "Renders content in the context menu's footer card.")]
    public RenderFragment? FooterContent { get; set; }

    // Visibility

    [Parameter, LatticeParameter("Sets whether the context menu is open in controlled mode.")]
    public bool? Open { get; set; }

    [Parameter, LatticeParameter("Notifies when the open state changes.")]
    public EventCallback<bool> OpenChanged { get; set; }

    [Parameter, LatticeParameter("Prevents the context menu from being opened.")]
    public bool Disabled { get; set; }

    // Positioning

    [Parameter, LatticeParameter("Sets the preferred position of the context menu.")]
    public ContextMenuPosition Position { get; set; }
        = ContextMenuPosition.Auto;

    [Parameter, LatticeParameter("Sets the alignment of the context menu relative to its position.")]
    public ContextMenuAlignment Alignment { get; set; }
        = ContextMenuAlignment.Start;

    // Behavior

    [Parameter, LatticeParameter("Closes the context menu after an item is selected.")]
    public bool CloseOnSelect { get; set; } = true;

    [Parameter, LatticeParameter("Sets the accessible label for the context menu.")]
    public string AriaLabel { get; set; } = "Context menu";

    // Styling

    [Parameter, LatticeParameter("Adds CSS classes to the context menu root element.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the context menu root element.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the context menu root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    // State

    private bool IsOpen => Open ?? _isOpen;

    private string RootClass => string.Join(" ", new[]
    {
        "context-menu",
        IsOpen ? "context-menu--open" : null,
        Disabled ? "context-menu--disabled" : null,
        Class
    }.Where(x => !string.IsNullOrWhiteSpace(x)));
    
    private string SurfaceClass =>
        IsOpen
            ? "context-menu__surface is-open"
            : "context-menu__surface";

    private string RootStyle => Style ?? string.Empty;

    // Lifecycle

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
            return;

        try
        {
            if (_jsModule is null)
            {
                _jsModule = await JS.InvokeAsync<IJSObjectReference>(
                    "import",
                    "./_content/Lattice.Shared/DesignSystem/Components/Menu/ContextMenu/ContextMenu.razor.js");

                _dotNetReference = DotNetObjectReference.Create(this);
            }

            if (!_isAttached)
            {
                var contextTarget = ContextContent is not null
                    ? _contextTargetElement
                    : TriggerContent is not null
                        ? _triggerElement
                        : default;

                _menuId = await _jsModule.InvokeAsync<int>(
                    "attach",
                    _rootElement,
                    TriggerContent is not null ? _triggerElement : null,
                    contextTarget,
                    _dotNetReference);

                _isAttached = true;
            }

            await _jsModule.InvokeVoidAsync(
                "update",
                _menuId,
                IsOpen,
                IsOpen ? _menuElement : null,
                Position.ToString().ToLowerInvariant(),
                Alignment.ToString().ToLowerInvariant(),
                _openedByContext,
                _contextX,
                _contextY,
                CloseOnSelect,
                _restoreFocusOnClose,
                Disabled);

            _restoreFocusOnClose = false;
        }
        catch (JSDisconnectedException)
        {
            // The Blazor circuit or WebView is shutting down.
        }
        catch (ObjectDisposedException)
        {
            // The component or JS runtime has already been disposed.
        }
    }

    // Trigger

    private async Task ToggleAsync()
    {
        if (Disabled)
            return;

        if (IsOpen)
        {
            await SetOpenAsync(false);
            return;
        }

        _openedByContext = false;
        _contextX = null;
        _contextY = null;

        await SetOpenAsync(true);
    }

    // JavaScript callbacks

    [JSInvokable]
    public async Task HandleContextMenu(double x, double y)
    {
        if (Disabled)
            return;

        _openedByContext = true;
        _contextX = x;
        _contextY = y;

        await SetOpenAsync(true);
    }

    [JSInvokable]
    public async Task HandleCloseFromJs(bool restoreFocus)
    {
        if (!IsOpen)
            return;

        _restoreFocusOnClose = restoreFocus;

        await SetOpenAsync(false);
    }

    // State updates

    private async Task SetOpenAsync(bool value)
    {
        if (IsOpen == value)
            return;

        if (Open.HasValue)
        {
            await OpenChanged.InvokeAsync(value);
        }
        else
        {
            _isOpen = value;
        }

        StateHasChanged();
    }

    // Disposal

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        try
        {
            if (_isAttached && _jsModule is not null)
            {
                await _jsModule.InvokeVoidAsync("detach", _menuId);
                _isAttached = false;
            }

            _dotNetReference?.Dispose();

            if (_jsModule is not null)
            {
                await _jsModule.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
            // Runtime already disconnected.
        }
        catch (ObjectDisposedException)
        {
            // Runtime already disposed.
        }
    }
}