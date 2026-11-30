using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Buttons;

public partial class Toggle : ComponentBase
{
    // Appearance configuration

    [Parameter]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;

    [Parameter]
    public ButtonSize Size { get; set; } = ButtonSize.Medium;

    [Parameter]
    public ButtonShape Shape { get; set; } = ButtonShape.Pill;

    // Content

    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // State

    [Parameter]
    public bool Pressed { get; set; }

    [Parameter]
    public EventCallback<bool> PressedChanged { get; set; }

    // Behavior

    [Parameter]
    public bool Disabled { get; set; }

    // Accessibility

    [Parameter]
    public string? AccessibleLabel { get; set; }

    [Parameter]
    public string? Tooltip { get; set; }

    // Customization

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string AriaChecked => Pressed ? "true" : "false";

    private string CssClass => string.Join(" ",
        new[]
        {
            "toggle",
            $"toggle--{Variant.ToString().ToLowerInvariant()}",
            $"toggle--{Size.ToString().ToLowerInvariant()}",
            $"toggle--{Shape.ToString().ToLowerInvariant()}",
            Pressed ? "is-on" : "is-off",
            Disabled ? "is-disabled" : null,
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private async Task HandleClickAsync()
    {
        if (Disabled)
            return;

        await PressedChanged.InvokeAsync(!Pressed);
    }
}