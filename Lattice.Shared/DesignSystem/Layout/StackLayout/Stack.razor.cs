using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.StackLayout;

public partial class Stack : ComponentBase
{
    [Parameter] public RenderFragment? ChildContent { get; set; }

    // Container properties

    [Parameter] public LayoutDirection Direction { get; set; }
        = LayoutDirection.Vertical;

    [Parameter] public bool Reverse { get; set; }

    [Parameter] public LayoutWrap Wrap { get; set; }
        = LayoutWrap.NoWrap;

    [Parameter] public LayoutJustification JustifyContent { get; set; }
        = LayoutJustification.Start;

    [Parameter] public LayoutAlignment AlignItems { get; set; }
        = LayoutAlignment.Stretch;

    [Parameter] public LayoutContentAlignment AlignContent { get; set; }
        = LayoutContentAlignment.Stretch;

    // Spacing

    [Parameter] public string? Gap { get; set; }

    [Parameter] public string? RowGap { get; set; }

    [Parameter] public string? ColumnGap { get; set; }

    // Dimensions

    [Parameter] public string? Width { get; set; }

    [Parameter] public string? Height { get; set; }

    [Parameter] public string? MinWidth { get; set; }

    [Parameter] public string? MaxWidth { get; set; }

    [Parameter] public string? MinHeight { get; set; }

    [Parameter] public string? MaxHeight { get; set; }

    // Flex-item properties.
    // Useful when this Stack is itself nested inside another Stack.

    [Parameter] public string? Flex { get; set; }

    [Parameter] public double? FlexGrow { get; set; }

    [Parameter] public double? FlexShrink { get; set; }

    [Parameter] public string? FlexBasis { get; set; }

    [Parameter] public LayoutSelfAlignment? AlignSelf { get; set; }

    [Parameter] public int? Order { get; set; }

    // Display

    [Parameter] public bool Inline { get; set; }

    // Customization

    [Parameter] public string? Class { get; set; }

    [Parameter] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass
    {
        get
        {
            var classes = new List<string>
            {
                "lattice-stack"
            };

            if (!string.IsNullOrWhiteSpace(Class))
                classes.Add(Class);

            return string.Join(" ", classes);
        }
    }

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>
            {
                $"display: {(Inline ? "inline-flex" : "flex")}",
                $"flex-direction: {GetDirection()}",
                $"flex-wrap: {GetWrap()}",
                $"justify-content: {GetJustification()}",
                $"align-items: {GetAlignment(AlignItems)}",
                $"align-content: {GetContentAlignment()}"
            };

            AddStyle(styles, "gap", Gap);
            AddStyle(styles, "row-gap", RowGap);
            AddStyle(styles, "column-gap", ColumnGap);

            AddStyle(styles, "width", Width);
            AddStyle(styles, "height", Height);
            AddStyle(styles, "min-width", MinWidth);
            AddStyle(styles, "max-width", MaxWidth);
            AddStyle(styles, "min-height", MinHeight);
            AddStyle(styles, "max-height", MaxHeight);

            AddStyle(styles, "flex", Flex);
            AddStyle(styles, "flex-grow", FlexGrow);
            AddStyle(styles, "flex-shrink", FlexShrink);
            AddStyle(styles, "flex-basis", FlexBasis);

            if (AlignSelf.HasValue)
                AddStyle(styles, "align-self", GetAlignment(AlignSelf.Value));

            if (Order.HasValue)
                AddStyle(styles, "order", Order);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join("; ", styles) + ";";
        }
    }

    private string GetDirection()
    {
        return (Direction, Reverse) switch
        {
            (LayoutDirection.Horizontal, false) => "row",
            (LayoutDirection.Horizontal, true) => "row-reverse",
            (LayoutDirection.Vertical, false) => "column",
            (LayoutDirection.Vertical, true) => "column-reverse",
            _ => "column"
        };
    }

    private string GetWrap() => Wrap switch
    {
        LayoutWrap.Wrap => "wrap",
        LayoutWrap.WrapReverse => "wrap-reverse",
        _ => "nowrap"
    };

    private string GetJustification() => JustifyContent switch
    {
        LayoutJustification.End => "flex-end",
        LayoutJustification.Center => "center",
        LayoutJustification.SpaceBetween => "space-between",
        LayoutJustification.SpaceAround => "space-around",
        LayoutJustification.SpaceEvenly => "space-evenly",
        _ => "flex-start"
    };

    private string GetAlignment(LayoutAlignment alignment) => alignment switch
    {
        LayoutAlignment.Start => "flex-start",
        LayoutAlignment.End => "flex-end",
        LayoutAlignment.Center => "center",
        LayoutAlignment.Baseline => "baseline",
        _ => "stretch"
    };

    private string GetAlignment(LayoutSelfAlignment alignment) => alignment switch
    {
        LayoutSelfAlignment.Auto => "auto",
        LayoutSelfAlignment.Start => "flex-start",
        LayoutSelfAlignment.End => "flex-end",
        LayoutSelfAlignment.Center => "center",
        LayoutSelfAlignment.Baseline => "baseline",
        _ => "stretch"
    };

    private string GetContentAlignment() => AlignContent switch
    {
        LayoutContentAlignment.Start => "flex-start",
        LayoutContentAlignment.End => "flex-end",
        LayoutContentAlignment.Center => "center",
        LayoutContentAlignment.SpaceBetween => "space-between",
        LayoutContentAlignment.SpaceAround => "space-around",
        LayoutContentAlignment.SpaceEvenly => "space-evenly",
        _ => "stretch"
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