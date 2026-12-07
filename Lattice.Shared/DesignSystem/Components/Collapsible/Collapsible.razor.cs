using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Collapsible;

public partial class Collapsible : ComponentBase
{
    private bool _expanded;
    private bool _hasInitialized;

    [Parameter]
    public RenderFragment? TriggerContent { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // Controlled state

    [Parameter]
    public bool? Expanded { get; set; }

    [Parameter]
    public EventCallback<bool> ExpandedChanged { get; set; }

    // Uncontrolled state

    [Parameter]
    public bool DefaultExpanded { get; set; }

    // Behavior

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public bool AllowCollapse { get; set; } = true;

    // Identity

    [Parameter]
    public string? Id { get; set; }

    // Styling

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string PanelId =>
        !string.IsNullOrWhiteSpace(Id)
            ? Id
            : _generatedPanelId;

    private readonly string _generatedPanelId =
        $"collapsible-{Guid.NewGuid():N}";

    private bool IsExpanded => Expanded ?? _expanded;

    private string RootClass => string.Join(" ", new[]
    {
        "collapsible",
        IsExpanded ? "collapsible--expanded" : null,
        Disabled ? "collapsible--disabled" : null,
        Class
    }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string RootStyle => Style ?? string.Empty;

    protected override void OnParametersSet()
    {
        if (!_hasInitialized)
        {
            _expanded = DefaultExpanded;
            _hasInitialized = true;
        }
    }

    public async Task ExpandAsync()
    {
        if (Disabled || IsExpanded)
            return;

        await SetExpandedAsync(true);
    }

    public async Task CollapseAsync()
    {
        if (!AllowCollapse || !IsExpanded)
            return;

        await SetExpandedAsync(false);
    }

    public async Task ToggleAsync()
    {
        if (Disabled)
            return;

        if (IsExpanded)
        {
            if (!AllowCollapse)
                return;

            await SetExpandedAsync(false);
        }
        else
        {
            await SetExpandedAsync(true);
        }
    }

    private async Task SetExpandedAsync(bool value)
    {
        if (IsExpanded == value)
            return;

        if (Expanded.HasValue)
        {
            await ExpandedChanged.InvokeAsync(value);
        }
        else
        {
            _expanded = value;
        }
    }
}