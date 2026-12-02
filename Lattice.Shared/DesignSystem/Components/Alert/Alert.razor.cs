
using Lattice.Shared.DesignSystem.Components.Alert.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Alert;

public partial class Alert
{
    private bool _isVisible = true;

    [Parameter]
    public AlertVariant Variant { get; set; } = AlertVariant.Default;

    [Parameter]
    public AlertMode Mode { get; set; } = AlertMode.Standard;

    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    public RenderFragment? Description { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public RenderFragment? Actions { get; set; }

    [Parameter]
    public string? Icon { get; set; }

    [Parameter]
    public bool Dismissible { get; set; } = true;

    [Parameter]
    public EventCallback OnDismiss { get; set; }

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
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
