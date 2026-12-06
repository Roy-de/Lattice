using System.Globalization;
using Lattice.Shared.DesignSystem.Components.Separator.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Separator;

public partial class Separator : ComponentBase
{
    [Parameter] public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public SeparatorOrientation Orientation { get; set; }
        = SeparatorOrientation.Horizontal;

    [Parameter]
    public SeparatorVariant Variant { get; set; }
        = SeparatorVariant.Solid;

    [Parameter]
    public SeparatorTextPosition TextPosition { get; set; }
        = SeparatorTextPosition.Center;

    [Parameter] public double Thickness { get; set; } = 1;

    [Parameter] public double Spacing { get; set; }

    [Parameter] public bool Decorative { get; set; }

    [Parameter] public string? Class { get; set; }

    [Parameter] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass => string.Join(" ", new[]
    {
        "separator",
        $"separator--{Orientation.ToString().ToLowerInvariant()}",
        $"separator--{Variant.ToString().ToLowerInvariant()}",
        $"separator--{TextPosition.ToString().ToLowerInvariant()}",
        ChildContent is not null ? "separator--with-content" : null,
        Class
    }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string RootStyle =>
        $"--separator-thickness: {Thickness.ToString("0.###", CultureInfo.InvariantCulture)}px;" +
        $"--separator-spacing: {Spacing.ToString("0.###", CultureInfo.InvariantCulture)}px;" +
        Style;

    protected override void OnParametersSet()
    {
        if (Thickness <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(Thickness), "Thickness must be greater than zero.");

        if (Spacing < 0)
            throw new ArgumentOutOfRangeException(
                nameof(Spacing), "Spacing cannot be negative.");
    }
}