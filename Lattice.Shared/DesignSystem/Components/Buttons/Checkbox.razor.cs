using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.Buttons;

public partial class Checkbox : ComponentBase, IAsyncDisposable
{
    
    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private ElementReference _inputElement;
    private IJSObjectReference? _jsModule;
    private bool? _lastIndeterminate;
    
    // Appearance

    [Parameter]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;

    [Parameter]
    public ButtonSize Size { get; set; } = ButtonSize.Medium;

    [Parameter]
    public CheckboxShape Shape { get; set; } = CheckboxShape.Rounded;

    // Content

    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // State

    [Parameter]
    public bool Checked { get; set; }

    [Parameter]
    public EventCallback<bool> CheckedChanged { get; set; }

    // Behavior

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public bool Required { get; set; }

    // HTML form attributes

    [Parameter]
    public string? Id { get; set; }

    [Parameter]
    public string? Name { get; set; }

    [Parameter]
    public string? Value { get; set; }

    // Accessibility

    [Parameter]
    public string? AccessibleLabel { get; set; }

    [Parameter]
    public string? AriaDescribedBy { get; set; }

    // Customization

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }
    
    [Parameter]
    public bool Indeterminate { get; set; }
    private bool IsIndeterminate => Indeterminate && !Checked;

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }
    
    private string IconName => IsIndeterminate ? "minus" : "check";

    private string CssClass => string.Join(" ",
        new[]
        {
            "checkbox",
            $"checkbox--{Variant.ToString().ToLowerInvariant()}",
            $"checkbox--{Size.ToString().ToLowerInvariant()}",
            $"checkbox--{Shape.ToString().ToLowerInvariant()}",
            Checked ? "is-checked" : null,
            IsIndeterminate ? "is-indeterminate" : null,
            Disabled ? "is-disabled" : null,
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));
    
    private string IconSize => Size switch
    {
        ButtonSize.Small => "9",
        ButtonSize.Medium => "12",
        ButtonSize.Large => "17",
        _ => "12"
    };

    private async Task HandleChangeAsync(ChangeEventArgs args)
    {
        if (Disabled)
            return;

        var nextValue = args.Value is bool value && value;

        await CheckedChanged.InvokeAsync(nextValue);
    }
    
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_lastIndeterminate == IsIndeterminate)
            return;

        try
        {
            _jsModule ??= await JS.InvokeAsync<IJSObjectReference>(
                "import",
                "./_content/Lattice.Shared/DesignSystem/Components/Buttons/Checkbox.razor.js"
            );

            await _jsModule.InvokeVoidAsync(
                "setIndeterminate",
                _inputElement,
                IsIndeterminate
            );

            _lastIndeterminate = IsIndeterminate;
        }
        catch (JSDisconnectedException)
        {
            // The Blazor circuit has disconnected.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_jsModule is not null)
        {
            try
            {
                await _jsModule.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The Blazor circuit has disconnected.
            }
        }
    }
}