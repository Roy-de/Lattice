using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Layout.SpacerLayout;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Spacer",
    Description = "Adds configurable spacing between layout items.",
    Category = "Layout",
    Icon = "move-vertical")]
public partial class Spacer
{
    // Flex behavior
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the flex-grow factor for the spacer.")] public double FlexGrow { get; set; } = 1;
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the flex-shrink factor for the spacer.")] public double FlexShrink { get; set; } = 1;
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the flex-basis for the spacer.")] public string FlexBasis { get; set; } = "0px";

    // Optional minimum dimensions
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the minimum spacer width.")] public string? MinWidth { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the minimum spacer height.")] public string? MinHeight { get; set; }

    // Presentation
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Adds CSS classes to the spacer.")] public string? Class { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets inline CSS styles on the spacer.")] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [Lattice.SDUI.Registry.LatticeParameter("Passes unmatched attributes to the spacer root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        $"lattice-spacer" +
        (string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}");

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>
            {
                $"flex-grow:{Format(FlexGrow)}",
                $"flex-shrink:{Format(FlexShrink)}",
                $"flex-basis:{FlexBasis}"
            };

            Add(styles, "min-width", MinWidth);
            Add(styles, "min-height", MinHeight);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join(";", styles);
        }
    }

    private static string Format(double value) =>
        Math.Max(0, value).ToString(CultureInfo.InvariantCulture);

    private static void Add(
        ICollection<string> styles,
        string property,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            styles.Add($"{property}:{value.Trim()}");
    }
}