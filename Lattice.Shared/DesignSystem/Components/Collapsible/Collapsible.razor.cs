using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Collapsible;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Collapsible",
    Description = "Shows or hides a section of content on demand.",
    Category = "Disclosure",
    Icon = "panel-top-open")]
public partial class Collapsible : LatticeComponentBase
{
    private bool _expanded;
    private bool _hasInitialized;

    [Parameter, LatticeParameter("Renders the content that toggles the collapsible section.")]
    public RenderFragment? TriggerContent { get; set; }

    [Parameter, LatticeParameter("Renders the collapsible section's content.")]
    public RenderFragment? ChildContent { get; set; }

    // Controlled state

    [Parameter, LatticeParameter("Sets whether the section is expanded in controlled mode.")]
    public bool? Expanded { get; set; }

    [Parameter, LatticeParameter("Notifies when the expanded state changes.")]
    public EventCallback<bool> ExpandedChanged { get; set; }

    // Uncontrolled state

    [Parameter, LatticeParameter("Sets the initial expanded state in uncontrolled mode.")]
    public bool DefaultExpanded { get; set; }

    // Behavior

    [Parameter, LatticeParameter("Prevents the section from being expanded or toggled.")]
    public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Determines whether an expanded section can be collapsed.")]
    public bool AllowCollapse { get; set; } = true;

    // Identity

    [Parameter, LatticeParameter("Sets the id used for the collapsible content panel.")]
    public string? Id { get; set; }

    // Styling

    [Parameter, LatticeParameter("Adds CSS classes to the collapsible root element.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the collapsible root element.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the collapsible root element.")]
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