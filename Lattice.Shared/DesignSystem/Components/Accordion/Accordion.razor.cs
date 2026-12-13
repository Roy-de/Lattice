
using System.Text;
using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.Accordion.Models;
using Lattice.Shared.DesignSystem.Components.Accordion.States;

namespace Lattice.Shared.DesignSystem.Components.Accordion;

[LatticeComponent(
    Name = "Accordion",
    Description = "Displays collapsible sections of related content.",
    Category = "Disclosure",
    Icon = "list-collapse")]
public partial class Accordion : LatticeComponentBase, IDisposable
{
    private AccordionState? _subscribedState;

    private readonly string _generatedId =
        $"accordion-{Guid.NewGuid():N}";

    [Parameter, EditorRequired]
    [LatticeParameter("Provides the accordion state and item configuration.")]
    public AccordionState State { get; set; } = default!;

    [Parameter]
    [LatticeParameter("Sets the visual appearance of the accordion.")]
    public AccordionAppearance Appearance { get; set; } =
        AccordionAppearance.Separated;

    [Parameter]
    [LatticeParameter("Controls whether item leading icons are displayed.")]
    public bool ShowLeadingIcons { get; set; } = true;

    [Parameter]
    [LatticeParameter("Controls whether item descriptions are displayed.")]
    public bool ShowDescriptions { get; set; } = true;

    [Parameter]
    [LatticeParameter("Centers the accordion header content.")]
    public bool CenterContent { get; set; }

    [Parameter]
    [LatticeParameter("Sets the accordion root element's id.")]
    public string? Id { get; set; }

    [Parameter]
    [LatticeParameter("Adds CSS classes to the accordion root element.")]
    public string? Class { get; set; }

    [Parameter]
    [LatticeParameter("Sets inline CSS styles on the accordion root element.")]
    public string? Style { get; set; }

    [Parameter]
    [LatticeParameter("Renders custom content for each accordion item.")]
    public RenderFragment<AccordionItem>? ItemContent { get; set; }

    [Parameter]
    [LatticeParameter("Renders custom actions for each accordion item.")]
    public RenderFragment<AccordionItem>? ItemActions { get; set; }

    [Parameter]
    [LatticeParameter("Renders custom content before each accordion item header.")]
    public RenderFragment<AccordionItem>? HeaderLeadingContent { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the accordion root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootId =>
        string.IsNullOrWhiteSpace(Id) ? _generatedId : Id;

    private string RootClass =>
        string.Join(
            ' ',
            new[]
            {
                "accordion",
                $"accordion--{Appearance.ToString().ToLowerInvariant()}",
                CenterContent ? "accordion--center" : null,
                Class
            }.Where(value => !string.IsNullOrWhiteSpace(value)));

    private string RootStyle
    {
        get
        {
            var duration = Math.Max(0, State.Options.AnimationDuration);
            var animationStyle = $"--accordion-motion: {duration}ms;";

            return string.IsNullOrWhiteSpace(Style)
                ? animationStyle
                : $"{animationStyle} {Style}";
        }
    }

    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(State);

        if (ReferenceEquals(_subscribedState, State))
            return;

        UnsubscribeFromState();

        _subscribedState = State;

        _subscribedState.ItemsChanged += HandleItemsChanged;
        _subscribedState.StateChanged += HandleStateChanged;
    }

    private void ToggleItem(string itemId)
    {
        State.Toggle(itemId);
    }

    private bool CanToggle(AccordionItem item)
    {
        if (State.Options.Disabled || item.Disabled)
            return false;

        return !State.IsExpanded(item.Id) ||
               State.Options.AllowCollapse;
    }

    private void HandleItemsChanged(object? sender, EventArgs args)
    {
        _ = InvokeAsync(StateHasChanged);
    }

    private void HandleStateChanged(
        object? sender,
        AccordionStateChangedEventArgs args)
    {
        _ = InvokeAsync(StateHasChanged);
    }

    private string GetTriggerId(string itemId) =>
        $"{RootId}-trigger-{EncodeId(itemId)}";

    private string GetPanelId(string itemId) =>
        $"{RootId}-panel-{EncodeId(itemId)}";

    private static string EncodeId(string value)
    {
        return Convert.ToBase64String(
                Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string ToAria(bool value) =>
        value ? "true" : "false";

    private void UnsubscribeFromState()
    {
        if (_subscribedState is null)
            return;

        _subscribedState.ItemsChanged -= HandleItemsChanged;
        _subscribedState.StateChanged -= HandleStateChanged;

        _subscribedState = null;
    }

    public void Dispose()
    {
        UnsubscribeFromState();
    }
}
