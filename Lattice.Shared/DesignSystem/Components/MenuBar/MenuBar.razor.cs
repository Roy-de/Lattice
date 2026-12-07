using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.MenuBar;

public partial class MenuBar :ComponentBase, IAsyncDisposable
{
    private ElementReference _rootElement;
    private IJSObjectReference? _module;
    private bool _disposed;

    private string? _activeItemId;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public string AriaLabel { get; set; } = "Application menu";

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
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