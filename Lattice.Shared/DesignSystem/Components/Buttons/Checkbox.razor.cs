using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.Buttons;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Checkbox",
    Description = "Captures a boolean choice with optional label and validation.",
    Category = "Forms",
    Icon = "square-check")]
public partial class Checkbox : LatticeComponentBase, IAsyncDisposable
{
    
    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private ElementReference _inputElement;
    private IJSObjectReference? _jsModule;
    private bool? _lastIndeterminate;
    
    // Appearance

    [Parameter, LatticeParameter("Sets the checkbox's visual variant.")]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;

    [Parameter, LatticeParameter("Sets the checkbox's size.")]
    public ButtonSize Size { get; set; } = ButtonSize.Medium;

    [Parameter, LatticeParameter("Sets the checkbox's shape.")]
    public CheckboxShape Shape { get; set; } = CheckboxShape.Rounded;

    // Content

    [Parameter, LatticeParameter("Sets the checkbox label.")]
    public string? Label { get; set; }

    [Parameter, LatticeParameter("Renders custom checkbox label content.")]
    public RenderFragment? ChildContent { get; set; }

    // State

    [Parameter, LatticeParameter("Sets whether the checkbox is checked.")]
    public bool Checked { get; set; }

    [Parameter, LatticeParameter("Notifies when the checked state changes.")]
    public EventCallback<bool> CheckedChanged { get; set; }

    // Behavior

    [Parameter, LatticeParameter("Prevents the checkbox from being changed.")]
    public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Marks the checkbox as required.")]
    public bool Required { get; set; }

    // HTML form attributes

    [Parameter, LatticeParameter("Sets the checkbox input's id.")]
    public string? Id { get; set; }

    [Parameter, LatticeParameter("Sets the checkbox input's form field name.")]
    public string? Name { get; set; }

    [Parameter, LatticeParameter("Sets the checkbox input's submitted value.")]
    public string? Value { get; set; }

    // Accessibility

    [Parameter, LatticeParameter("Sets an accessible label for the checkbox.")]
    public string? AccessibleLabel { get; set; }

    [Parameter, LatticeParameter("References elements that describe the checkbox.")]
    public string? AriaDescribedBy { get; set; }

    // Customization

    [Parameter, LatticeParameter("Adds CSS classes to the checkbox.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the checkbox.")]
    public string? Style { get; set; }
    
    [Parameter, LatticeParameter("Displays the checkbox in an indeterminate state when unchecked.")]
    public bool Indeterminate { get; set; }
    private bool IsIndeterminate => Indeterminate && !Checked;

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the checkbox input.")]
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