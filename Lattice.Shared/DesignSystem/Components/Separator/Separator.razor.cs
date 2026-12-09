using System.Globalization;
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Separator.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Separator;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Separator",
    Description = "Separates adjacent content into distinct sections.",
    Category = "Layout",
    Icon = "separator-horizontal")]
public partial class Separator : LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders content alongside the separator.")] public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets whether the separator is horizontal or vertical.")]
    public SeparatorOrientation Orientation { get; set; }
        = SeparatorOrientation.Horizontal;

    [Parameter, LatticeParameter("Sets the separator's visual style.")]
    public SeparatorVariant Variant { get; set; }
        = SeparatorVariant.Solid;

    [Parameter, LatticeParameter("Sets the position of content along the separator.")]
    public SeparatorTextPosition TextPosition { get; set; }
        = SeparatorTextPosition.Center;

    [Parameter, LatticeParameter("Sets the separator thickness in pixels.")] public double Thickness { get; set; } = 1;

    [Parameter, LatticeParameter("Sets the spacing around the separator content in pixels.")] public double Spacing { get; set; }

    [Parameter, LatticeParameter("Marks the separator as decorative for assistive technology.")] public bool Decorative { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the separator.")] public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the separator.")] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the separator root element.")]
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