using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Layout.SpacerLayout;

public partial class Spacer
{
    // Flex behavior
    [Parameter] public double FlexGrow { get; set; } = 1;
    [Parameter] public double FlexShrink { get; set; } = 1;
    [Parameter] public string FlexBasis { get; set; } = "0px";

    // Optional minimum dimensions
    [Parameter] public string? MinWidth { get; set; }
    [Parameter] public string? MinHeight { get; set; }

    // Presentation
    [Parameter] public string? Class { get; set; }
    [Parameter] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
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