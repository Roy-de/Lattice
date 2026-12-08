using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.StackLayout;

public partial class Stack : ComponentBase
{
    [Parameter] public RenderFragment? ChildContent { get; set; }

    // Container properties

    [Parameter]
    public LayoutDirection Direction { get; set; }
        = LayoutDirection.Vertical;

    [Parameter] public bool Reverse { get; set; }

    [Parameter]
    public LayoutWrap Wrap { get; set; }
        = LayoutWrap.NoWrap;

    [Parameter]
    public LayoutJustification JustifyContent { get; set; }
        = LayoutJustification.Start;

    [Parameter]
    public LayoutAlignment AlignItems { get; set; }
        = LayoutAlignment.Stretch;

    [Parameter]
    public LayoutContentAlignment AlignContent { get; set; }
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

    // Responsive configurations

    [Parameter] public StackResponsiveOptions? Small { get; set; }

    [Parameter] public StackResponsiveOptions? Medium { get; set; }

    [Parameter] public StackResponsiveOptions? Large { get; set; }

    [Parameter] public StackResponsiveOptions? ExtraLarge { get; set; }

    [Parameter] public StackResponsiveOptions? ExtraExtraLarge { get; set; }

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
                $"--stack-display: {(Inline ? "inline-flex" : "flex")}",
                $"--stack-direction: {GetDirection(Direction, Reverse)}",
                $"--stack-wrap: {GetWrap(Wrap)}",
                $"--stack-justify: {GetJustification(JustifyContent)}",
                $"--stack-align: {GetAlignment(AlignItems)}",
                $"--stack-align-content: {GetContentAlignment(AlignContent)}"
            };
            
            var effectiveDirection = Direction;
            var effectiveReverse = Reverse;

            AddVariable(styles, "--stack-gap", Gap);
            AddVariable(styles, "--stack-row-gap", RowGap);
            AddVariable(styles, "--stack-column-gap", ColumnGap);

            AddVariable(styles, "--stack-width", Width);
            AddVariable(styles, "--stack-height", Height);
            AddVariable(styles, "--stack-min-width", MinWidth);
            AddVariable(styles, "--stack-max-width", MaxWidth);
            AddVariable(styles, "--stack-min-height", MinHeight);
            AddVariable(styles, "--stack-max-height", MaxHeight);

            AddResponsiveVariables(styles, "sm", Small, ref effectiveDirection, ref effectiveReverse);

            AddResponsiveVariables(styles, "md", Medium, ref effectiveDirection, ref effectiveReverse);

            AddResponsiveVariables(styles, "lg", Large, ref effectiveDirection, ref effectiveReverse);

            AddResponsiveVariables(styles, "xl", ExtraLarge, ref effectiveDirection, ref effectiveReverse);

            AddResponsiveVariables(styles, "xxl", ExtraExtraLarge, ref effectiveDirection, ref effectiveReverse);

            // Flex-item properties of this Stack when nested
            AddVariable(styles, "--stack-flex", Flex);
            AddVariable(styles, "--stack-flex-grow", Format(FlexGrow));
            AddVariable(styles, "--stack-flex-shrink", Format(FlexShrink));
            AddVariable(styles, "--stack-flex-basis", FlexBasis);

            if (AlignSelf.HasValue)
                AddVariable(styles, "--stack-align-self", GetAlignment(AlignSelf.Value));

            if (Order.HasValue)
                AddVariable(styles, "--stack-order", Order.ToString());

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

    private static void AddResponsiveVariables(
        ICollection<string> styles,
        string breakpoint,
        StackResponsiveOptions? options,
        ref LayoutDirection effectiveDirection,
        ref bool effectiveReverse)
    {
        if (options is null)
            return;

        var prefix = $"--stack-{breakpoint}-";

        if (options.Direction.HasValue)
            effectiveDirection = options.Direction.Value;

        if (options.Reverse.HasValue)
            effectiveReverse = options.Reverse.Value;

        if (options.Direction.HasValue || options.Reverse.HasValue)
        {
            AddVariable(
                styles,
                prefix + "direction",
                GetDirection(effectiveDirection, effectiveReverse));
        }

        if (options.Wrap.HasValue)
            AddVariable(styles, prefix + "wrap", GetWrap(options.Wrap.Value));

        if (options.JustifyContent.HasValue)
            AddVariable(styles, prefix + "justify",
                GetJustification(options.JustifyContent.Value));

        if (options.AlignItems.HasValue)
            AddVariable(styles, prefix + "align",
                GetAlignment(options.AlignItems.Value));

        if (options.AlignContent.HasValue)
            AddVariable(styles, prefix + "align-content",
                GetContentAlignment(options.AlignContent.Value));

        AddVariable(styles, prefix + "gap", options.Gap);
        AddVariable(styles, prefix + "row-gap", options.RowGap);
        AddVariable(styles, prefix + "column-gap", options.ColumnGap);

        AddVariable(styles, prefix + "width", options.Width);
        AddVariable(styles, prefix + "height", options.Height);
        AddVariable(styles, prefix + "min-width", options.MinWidth);
        AddVariable(styles, prefix + "max-width", options.MaxWidth);
        AddVariable(styles, prefix + "min-height", options.MinHeight);
        AddVariable(styles, prefix + "max-height", options.MaxHeight);
        
        AddVariable(styles, prefix + "flex", options.Flex);
        AddVariable(styles, prefix + "flex-grow", Format(options.FlexGrow));
        AddVariable(styles, prefix + "flex-shrink", Format(options.FlexShrink));
        AddVariable(styles, prefix + "flex-basis", options.FlexBasis);

        if (options.AlignSelf.HasValue)
        {
            AddVariable(
                styles,
                prefix + "align-self",
                GetAlignment(options.AlignSelf.Value));
        }

        if (options.Order.HasValue)
        {
            AddVariable(
                styles,
                prefix + "order",
                options.Order.Value.ToString(
                    System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    private static void AddVariable(
        ICollection<string> styles,
        string name,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            styles.Add($"{name}: {value.Trim()}");
    }

    private static string? Format(double? value) =>
        value?.ToString(
            System.Globalization.CultureInfo.InvariantCulture);

    private static string GetDirection(
        LayoutDirection direction,
        bool reverse = false)
    {
        return (direction, reverse) switch
        {
            (LayoutDirection.Horizontal, false) => "row",
            (LayoutDirection.Horizontal, true) => "row-reverse",
            (LayoutDirection.Vertical, false) => "column",
            (LayoutDirection.Vertical, true) => "column-reverse",
            _ => "column"
        };
    }

    private static string GetWrap(LayoutWrap wrap) => wrap switch
    {
        LayoutWrap.Wrap => "wrap",
        LayoutWrap.WrapReverse => "wrap-reverse",
        _ => "nowrap"
    };

    private static string GetJustification(
        LayoutJustification value) => value switch
    {
        LayoutJustification.End => "flex-end",
        LayoutJustification.Center => "center",
        LayoutJustification.SpaceBetween => "space-between",
        LayoutJustification.SpaceAround => "space-around",
        LayoutJustification.SpaceEvenly => "space-evenly",
        _ => "flex-start"
    };

    private static string GetAlignment(LayoutAlignment value) => value switch
    {
        LayoutAlignment.Start => "flex-start",
        LayoutAlignment.End => "flex-end",
        LayoutAlignment.Center => "center",
        LayoutAlignment.Baseline => "baseline",
        _ => "stretch"
    };

    private static string GetAlignment(LayoutSelfAlignment value) => value switch
    {
        LayoutSelfAlignment.Auto => "auto",
        LayoutSelfAlignment.Start => "flex-start",
        LayoutSelfAlignment.End => "flex-end",
        LayoutSelfAlignment.Center => "center",
        LayoutSelfAlignment.Baseline => "baseline",
        _ => "stretch"
    };

    private static string GetContentAlignment(
        LayoutContentAlignment value) => value switch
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