using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.MenuBar;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "MenuBar",
    Description = "Organizes top-level navigation and commands into menus.",
    Category = "Navigation",
    Icon = "menu")]
public partial class MenuBar :LatticeComponentBase, IAsyncDisposable
{
    private ElementReference _rootElement;
    private IJSObjectReference? _module;
    private bool _disposed;

    private string? _activeItemId;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Parameter, LatticeParameter("Renders the menu bar's items.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the accessible label for the menu bar.")]
    public string AriaLabel { get; set; } = "Application menu";

    [Parameter, LatticeParameter("Adds CSS classes to the menu bar.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the menu bar.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the menu bar root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    public bool HasOpenMenu => _activeItemId is not null;

    private string RootClass =>
        string.Join(" ",
            new[]
            {
                "menu-bar",
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

    public bool IsItemOpen(string itemId) =>
        _activeItemId == itemId;

    public async Task SetActiveItemAsync(string? itemId)
    {
        if (_activeItemId == itemId)
            return;

        _activeItemId = itemId;

        await InvokeAsync(StateHasChanged);
    }

    public async Task ActivateOnFocusAsync(string itemId)
    {
        if (!HasOpenMenu || IsItemOpen(itemId))
            return;

        await SetActiveItemAsync(itemId);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
            return;

        try
        {
            if (_module is null)
            {
                _module = await JS.InvokeAsync<IJSObjectReference>(
                    "import",
                    "./_content/Lattice.Shared/DesignSystem/Components/MenuBar/MenuBar.razor.js");

                await _module.InvokeVoidAsync(
                    "initialize",
                    _rootElement);
            }
        }
        catch (JSDisconnectedException)
        {
            // Runtime may already be disconnected.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_module is null)
            return;

        try
        {
            await _module.InvokeVoidAsync(
                "dispose",
                _rootElement);

            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // Ignore disposal after runtime disconnection.
        }
    }
}