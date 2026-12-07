using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.StackLayout;

public partial class StackItem : ComponentBase
{
    [Parameter] public RenderFragment? ChildContent { get; set; }

    [Parameter] public string? Flex { get; set; }

    [Parameter] public double? FlexGrow { get; set; }

    [Parameter] public double? FlexShrink { get; set; }

    [Parameter] public string? FlexBasis { get; set; }

    [Parameter] public LayoutSelfAlignment AlignSelf { get; set; }
        = LayoutSelfAlignment.Auto;

    [Parameter] public int? Order { get; set; }

    [Parameter] public string? Width { get; set; }

    [Parameter] public string? Height { get; set; }

    [Parameter] public string? MinWidth { get; set; }

    [Parameter] public string? MaxWidth { get; set; }

    [Parameter] public string? MinHeight { get; set; }

    [Parameter] public string? MaxHeight { get; set; }

    [Parameter] public string? Class { get; set; }

    [Parameter] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        string.IsNullOrWhiteSpace(Class)
            ? "lattice-stack-item"
            : $"lattice-stack-item {Class}";

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>
            {
                $"align-self: {GetAlignment(AlignSelf)}",
                "min-width: 0",
                "min-height: 0"
            };

            AddStyle(styles, "flex", Flex);
            AddStyle(styles, "flex-grow", FlexGrow);
            AddStyle(styles, "flex-shrink", FlexShrink);
            AddStyle(styles, "flex-basis", FlexBasis);

            if (Order.HasValue)
                AddStyle(styles, "order", Order);

            AddStyle(styles, "width", Width);
            AddStyle(styles, "height", Height);
            AddStyle(styles, "min-width", MinWidth);
            AddStyle(styles, "max-width", MaxWidth);
            AddStyle(styles, "min-height", MinHeight);
            AddStyle(styles, "max-height", MaxHeight);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join("; ", styles) + ";";
        }
    }

    private static string GetAlignment(LayoutSelfAlignment alignment) =>
        alignment switch
        {
            LayoutSelfAlignment.Start => "flex-start",
            LayoutSelfAlignment.End => "flex-end",
            LayoutSelfAlignment.Center => "center",
            LayoutSelfAlignment.Stretch => "stretch",
            LayoutSelfAlignment.Baseline => "baseline",
            _ => "auto"
        };

    private static void AddStyle(
        ICollection<string> styles,
        string property,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            styles.Add($"{property}: {value.Trim()}");
    }

    private static void AddStyle(
        ICollection<string> styles,
        string property,
        IFormattable? value)
    {
        if (value is not null)
        {
            styles.Add(
                $"{property}: {value.ToString(null, System.Globalization.CultureInfo.InvariantCulture)}");
        }
    }
}