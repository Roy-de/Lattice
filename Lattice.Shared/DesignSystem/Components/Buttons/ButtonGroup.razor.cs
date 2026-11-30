
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Buttons;

public partial class ButtonGroup : ComponentBase
{
    // ── Appearance ─────────────────────────────────────

    [Parameter]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
    
    [Parameter]
    public ButtonGroupLayout Layout { get; set; } = ButtonGroupLayout.Connected;

    [Parameter]
    public ButtonAppearance Appearance { get; set; } =
        ButtonAppearance.Solid;

    [Parameter]
    public ButtonSize Size { get; set; } = ButtonSize.Medium;

    [Parameter]
    public ButtonShape Shape { get; set; } = ButtonShape.Pill;

    // ── Layout ─────────────────────────────────────────

    [Parameter]
    public ButtonGroupOrientation Orientation { get; set; } = ButtonGroupOrientation.Horizontal;

    [Parameter]
    public int Gap { get; set; } = 0;

    [Parameter]
    public bool FullWidth { get; set; }

    [Parameter]
    public bool StretchItems { get; set; }

    [Parameter]
    public bool Wrap { get; set; }

    // ── Content ────────────────────────────────────────

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // ── Customization ──────────────────────────────────

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }
    
    [Parameter]
    public string? AccessibleLabel { get; set; }

    [Parameter]
    public string? AriaLabelledBy { get; set; }

    private string ResolvedRole =>
        SelectionMode == ButtonGroupSelectionMode.Single
            ? "radiogroup"
            : "group";

    [Parameter]
    public string? SelectedValue { get; set; }
    
    [Parameter]
    public ButtonGroupSelectionMode SelectionMode { get; set; } = ButtonGroupSelectionMode.None;

    [Parameter]
    public EventCallback<string?> SelectedValueChanged { get; set; }
    
    
    [Parameter]
    public IReadOnlyCollection<string> SelectedValues { get; set; } = Array.Empty<string>();
    
    [Parameter]
    public EventCallback<IReadOnlyCollection<string>> SelectedValuesChanged { get; set; }

    [Parameter]
    public ButtonAppearance SelectedAppearance { get; set; } = ButtonAppearance.Solid;

    [Parameter]
    public ButtonAppearance UnselectedAppearance { get; set; } = ButtonAppearance.Outline;

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes
    {
        get;
        set;
    }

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
        string.Join(" ",
            new[]
            {
                Gap > 0 ? $"--button-group-gap: {Gap}px;" : null,
                Style
            }.Where(x => !string.IsNullOrWhiteSpace(x)));
    
    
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

}
