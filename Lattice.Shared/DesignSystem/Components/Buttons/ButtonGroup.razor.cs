
using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.Buttons;

[LatticeComponent(
    Name = "ButtonGroup",
    Description = "Groups related buttons and coordinates their shared state.",
    Category = "Actions",
    Icon = "square")]
public partial class ButtonGroup : LatticeComponentBase, IAsyncDisposable
{
    // ── Appearance ─────────────────────────────────────

    [Parameter, LatticeParameter("Sets the default variant for grouped buttons.")]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
    
    [Parameter, LatticeParameter("Controls whether grouped buttons are connected or spaced apart.")]
    public ButtonGroupLayout Layout { get; set; } = ButtonGroupLayout.Connected;

    [Parameter, LatticeParameter("Sets the default appearance for grouped buttons.")]
    public ButtonAppearance Appearance { get; set; } =
        ButtonAppearance.Solid;

    [Parameter, LatticeParameter("Sets the default size for grouped buttons.")]
    public ButtonSize Size { get; set; } = ButtonSize.Medium;

    [Parameter, LatticeParameter("Sets the default shape for grouped buttons.")]
    public ButtonShape Shape { get; set; } = ButtonShape.Pill;

    // ── Layout ─────────────────────────────────────────

    [Parameter, LatticeParameter("Sets the direction in which buttons are arranged.")]
    public ButtonGroupOrientation Orientation { get; set; } = ButtonGroupOrientation.Horizontal;

    [Parameter, LatticeParameter("Sets the gap in pixels between grouped buttons.")]
    public int Gap { get; set; }

    [Parameter, LatticeParameter("Makes the button group fill its available width.")]
    public bool FullWidth { get; set; }

    [Parameter, LatticeParameter("Stretches buttons to share available space.")]
    public bool StretchItems { get; set; }

    [Parameter, LatticeParameter("Allows buttons to wrap onto multiple lines.")]
    public bool Wrap { get; set; }

    // ── Content ────────────────────────────────────────

    [Parameter, LatticeParameter("Renders the buttons contained in the group.")]
    public RenderFragment? ChildContent { get; set; }

    // ── Customization ──────────────────────────────────

    [Parameter, LatticeParameter("Adds CSS classes to the button group.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the button group.")]
    public string? Style { get; set; }
    
    [Parameter, LatticeParameter("Sets the accessible label for the button group.")]
    public string? AccessibleLabel { get; set; }

    [Parameter, LatticeParameter("References the element that labels the button group.")]
    public string? AriaLabelledBy { get; set; }

    private string ResolvedRole =>
        SelectionMode == ButtonGroupSelectionMode.Single
            ? "radiogroup"
            : "group";

    [Parameter, LatticeParameter("Sets the selected value when single selection is enabled.")]
    public string? SelectedValue { get; set; }
    
    [Parameter, LatticeParameter("Selects whether the group allows no, single, or multiple selection.")]
    public ButtonGroupSelectionMode SelectionMode { get; set; } = ButtonGroupSelectionMode.None;

    [Parameter, LatticeParameter("Notifies when the selected value changes.")]
    public EventCallback<string?> SelectedValueChanged { get; set; }
    
    
    [Parameter, LatticeParameter("Provides the selected values when multiple selection is enabled.")]
    public IReadOnlyCollection<string> SelectedValues { get; set; } = Array.Empty<string>();
    
    [Parameter, LatticeParameter("Notifies when the selected values change.")]
    public EventCallback<IReadOnlyCollection<string>> SelectedValuesChanged { get; set; }

    [Parameter, LatticeParameter("Sets the appearance of selected buttons.")]
    public ButtonAppearance SelectedAppearance { get; set; } = ButtonAppearance.Solid;

    [Parameter, LatticeParameter("Sets the appearance of unselected buttons.")]
    public ButtonAppearance UnselectedAppearance { get; set; } = ButtonAppearance.Outline;

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the button group root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes
    {
        get;
        set;
    }
    
    [Inject]
    private IJSRuntime Js { get; set; } = default!;

    private ElementReference _groupElement;
    private IJSObjectReference? _jsModule;
    private bool _disposed;

    // ── Cascading context ──────────────────────────────

    private string CssClass => string.Join(" ",
        new[]
        {
            "button-group",
            $"button-group--{Orientation.ToString().ToLowerInvariant()}",
            $"button-group--{Layout.ToString().ToLowerInvariant()}",
            FullWidth ? "button-group--full-width" : null,
            StretchItems ? "button-group--stretch" : null,
            Wrap ? "button-group--wrap" : null,
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string GroupStyle =>
        string.Join(" ", new[]
        {
            Gap > 0 ? $"--button-group-gap: {Gap}px;" : null,
            Layout == ButtonGroupLayout.Connected
                ? $"--button-group-radius: {GroupRadius};"
                : null,
            Style
        }.Where(x => !string.IsNullOrWhiteSpace(x)));
    
    private string GroupRadius => Shape switch
    {
        ButtonShape.Rounded => "var(--shape-radius-lg)",
        ButtonShape.Pill => "999px",
        ButtonShape.Square => "var(--shape-radius-sm)",
        ButtonShape.Sharp => "0px",
        _ => "var(--shape-radius-lg)"
    };
    
    public bool IsSelected(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        return SelectionMode switch
        {
            ButtonGroupSelectionMode.Single =>
                SelectedValue == value,

            ButtonGroupSelectionMode.Multiple =>
                SelectedValues.Contains(value),

            _ => false
        };
    }

    public async Task SelectAsync(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        switch (SelectionMode)
        {
            case ButtonGroupSelectionMode.Single:

                if (SelectedValue == value)
                    return;

                await SelectedValueChanged.InvokeAsync(value);
                break;

            case ButtonGroupSelectionMode.Multiple:

                var values = SelectedValues.ToHashSet();

                if (!values.Add(value))
                    values.Remove(value);

                await SelectedValuesChanged.InvokeAsync(values);
                break;
        }
    }
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _jsModule = await Js.InvokeAsync<IJSObjectReference>(
                "import",
                "./_content/Lattice.Shared/DesignSystem/Components/Buttons/ButtonGroup.razor.js");

            await _jsModule.InvokeVoidAsync(
                "initialize",
                _groupElement);
        }

        if (_jsModule is not null &&
            SelectionMode == ButtonGroupSelectionMode.Single)
        {
            await _jsModule.InvokeVoidAsync(
                "updateSelection",
                _groupElement);
        }
    }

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
                _groupElement);

            await _jsModule.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The Blazor circuit has already disconnected.
        }
    }
}
