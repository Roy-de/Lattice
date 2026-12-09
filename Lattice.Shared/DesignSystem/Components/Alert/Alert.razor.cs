
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Alert.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Alert;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Alert",
    Description = "Displays a contextual message with optional dismissal.",
    Category = "Feedback",
    Icon = "triangle-alert")]
public partial class Alert: LatticeComponentBase
{
    private bool _isVisible = true;

    [Parameter, LatticeParameter("Sets the alert's visual style and semantic tone.")]
    public AlertVariant Variant { get; set; } = AlertVariant.Default;

    [Parameter, LatticeParameter("Selects the alert presentation mode.")]
    public AlertMode Mode { get; set; } = AlertMode.Standard;

    [Parameter, LatticeParameter("Sets the alert's required heading."), EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter, LatticeParameter("Renders the alert's supporting description.")]
    public RenderFragment? Description { get; set; }

    [Parameter, LatticeParameter("Renders the alert's main content.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Renders optional actions within the alert.")]
    public RenderFragment? Actions { get; set; }

    [Parameter, LatticeParameter("Overrides the icon selected from the alert variant.")]
    public string? Icon { get; set; }

    [Parameter, LatticeParameter("Determines whether the alert can be dismissed.")]
    public bool Dismissible { get; set; } = true;

    [Parameter, LatticeParameter("Notifies when the alert is dismissed.")]
    public EventCallback OnDismiss { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the alert root element.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the alert root element.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the alert root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        string.Join(
            " ",
            new[]
            {
                "alert",
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string ResolvedIcon =>
        !string.IsNullOrWhiteSpace(Icon)
            ? Icon
            : Variant switch
            {
                AlertVariant.Danger => "alert-triangle",
                AlertVariant.Success => "check-circle",
                AlertVariant.Error => "circle-x",
                AlertVariant.Info => "info",
                _ => "bell"
            };

    private string AriaRole =>
        Variant is AlertVariant.Danger or AlertVariant.Error
            ? "alert"
            : "status";

    private string AriaLive =>
        Variant is AlertVariant.Danger or AlertVariant.Error
            ? "assertive"
            : "polite";

    private async Task DismissAsync()
    {
        if (!_isVisible)
            return;

        _isVisible = false;

        await OnDismiss.InvokeAsync();
    }
}
