using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.StackLayout;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "StackItem",
    Description = "Represents an item in a stack layout.",
    Category = "Layout",
    Icon = "rows-2")]
public partial class StackItem : LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders the content inside the stack item.")] public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the stack item's flex shorthand.")] public string? Flex { get; set; }

    [Parameter, LatticeParameter("Sets the stack item's flex-grow factor.")] public double? FlexGrow { get; set; }

    [Parameter, LatticeParameter("Sets the stack item's flex-shrink factor.")] public double? FlexShrink { get; set; }

    [Parameter, LatticeParameter("Sets the stack item's flex-basis.")] public string? FlexBasis { get; set; }

    [Parameter, LatticeParameter("Sets the item's alignment within the stack.")] public LayoutSelfAlignment AlignSelf { get; set; }
        = LayoutSelfAlignment.Auto;

    [Parameter, LatticeParameter("Sets the item's order within the stack.")] public int? Order { get; set; }

    [Parameter, LatticeParameter("Sets the stack item width.")] public string? Width { get; set; }

    [Parameter, LatticeParameter("Sets the stack item height.")] public string? Height { get; set; }

    [Parameter, LatticeParameter("Sets the minimum stack item width.")] public string? MinWidth { get; set; }

    [Parameter, LatticeParameter("Sets the maximum stack item width.")] public string? MaxWidth { get; set; }

    [Parameter, LatticeParameter("Sets the minimum stack item height.")] public string? MinHeight { get; set; }

    [Parameter, LatticeParameter("Sets the maximum stack item height.")] public string? MaxHeight { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the stack item.")] public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the stack item.")] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the stack item root element.")]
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