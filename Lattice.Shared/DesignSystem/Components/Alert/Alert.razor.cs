
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Alert.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Alert;

[LatticeComponent(
    Name = "Alert",
    Description = "Displays a contextual message with optional actions, footer and dismissal.",
    Category = "Feedback",
    Icon = "triangle-alert")]
public partial class Alert : LatticeComponentBase
{
    private const int EnterDuration = 700;
    private const int ExitDuration = 380;

    private bool _isVisible = true;
    private bool _isDismissing;

    private string _animationState = "entering";

    [Parameter, LatticeParameter("Sets the alert's visual style and semantic tone.")]
    public AlertVariant Variant { get; set; } = AlertVariant.Default;

    [Parameter, LatticeParameter("Selects the alert presentation mode.")]
    public AlertMode Mode { get; set; } = AlertMode.Standard;

    [Parameter, LatticeParameter("Sets the alert's footer position.")]
    public AlertFooterPosition FooterPosition { get; set; } =
        AlertFooterPosition.Bottom;

    [Parameter, LatticeParameter("Sets the alert heading."), EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter, LatticeParameter("Sets the supporting description.")]
    public string? Description { get; set; }

    [Parameter, LatticeParameter("Overrides the icon selected from the alert variant.")]
    public string? Icon { get; set; }

    [Parameter, LatticeParameter("Determines whether the alert can be dismissed.")]
    public bool Dismissible { get; set; } = true;

    [Parameter, LatticeParameter("Sets the dismiss button's accessible label.")]
    public string DismissLabel { get; set; } = "Dismiss alert";

    [Parameter, LatticeParameter("Sets the primary action button label.")]
    public string? PrimaryActionLabel { get; set; }

    [Parameter, LatticeParameter("Sets the secondary action button label.")]
    public string? SecondaryActionLabel { get; set; }

    [Parameter, LatticeParameter("Handles the primary action.")]
    public EventCallback OnPrimaryAction { get; set; }

    [Parameter, LatticeParameter("Handles the secondary action.")]
    public EventCallback OnSecondaryAction { get; set; }

    [Parameter, LatticeParameter("Disables the alert action buttons.")]
    public bool ActionsDisabled { get; set; }

    [Parameter, LatticeParameter("Sets the footer's supporting text.")]
    public string? FooterText { get; set; }

    [Parameter, LatticeParameter("Sets the footer link label.")]
    public string? FooterLinkLabel { get; set; }

    [Parameter, LatticeParameter("Sets the footer link URL.")]
    public string? FooterLinkUrl { get; set; }

    [Parameter, LatticeParameter("Sets the footer link target.")]
    public string FooterLinkTarget { get; set; } = "_self";

    [Parameter, LatticeParameter("Notifies when the alert is dismissed.")]
    public EventCallback OnDismiss { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the alert root element.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the alert root element.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the alert root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private bool HasActions =>
        !string.IsNullOrWhiteSpace(PrimaryActionLabel) ||
        !string.IsNullOrWhiteSpace(SecondaryActionLabel);

    private bool HasFooter =>
        FooterPosition != AlertFooterPosition.None &&
        (
            !string.IsNullOrWhiteSpace(FooterText) ||
            (
                !string.IsNullOrWhiteSpace(FooterLinkLabel) &&
                !string.IsNullOrWhiteSpace(FooterLinkUrl)
            )
        );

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

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        await Task.Delay(EnterDuration);

        if (!_isVisible || _isDismissing)
            return;

        _animationState = "open";

        await InvokeAsync(StateHasChanged);
    }

    private async Task HandlePrimaryActionAsync()
    {
        if (ActionsDisabled)
            return;

        await OnPrimaryAction.InvokeAsync();
    }

    private async Task HandleSecondaryActionAsync()
    {
        if (ActionsDisabled)
            return;

        await OnSecondaryAction.InvokeAsync();
    }

    private async Task DismissAsync()
    {
        if (!_isVisible || _isDismissing)
            return;

        _isDismissing = true;
        _animationState = "closing";

        await InvokeAsync(StateHasChanged);

        await Task.Delay(ExitDuration);

        _isVisible = false;

        await InvokeAsync(StateHasChanged);

        await OnDismiss.InvokeAsync();
    }
}
