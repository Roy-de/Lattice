using Lattice.Shared.DesignSystem.Layout.GridLayout.Models;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.GridLayout;

using Microsoft.AspNetCore.Components;

public partial class GridItem
{
    [Parameter] public RenderFragment? ChildContent { get; set; }

    // Placement
    [Parameter] public int? ColumnSpan { get; set; }
    [Parameter] public int? RowSpan { get; set; }

    [Parameter] public int? ColumnStart { get; set; }
    [Parameter] public int? ColumnEnd { get; set; }

    [Parameter] public int? RowStart { get; set; }
    [Parameter] public int? RowEnd { get; set; }

    [Parameter] public string? Area { get; set; }

    [Parameter] public int? Order { get; set; }

    // Self alignment
    [Parameter] public LayoutSelfAlignment AlignSelf { get; set; } = LayoutSelfAlignment.Auto;
    [Parameter] public LayoutSelfAlignment JustifySelf { get; set; } = LayoutSelfAlignment.Auto;

    // Dimensions
    [Parameter] public string? Width { get; set; }
    [Parameter] public string? Height { get; set; }
    [Parameter] public string? MinWidth { get; set; }
    [Parameter] public string? MaxWidth { get; set; }
    [Parameter] public string? MinHeight { get; set; }
    [Parameter] public string? MaxHeight { get; set; }

    // Responsive
    [Parameter] public GridItemResponsiveOptions? Small { get; set; }
    [Parameter] public GridItemResponsiveOptions? Medium { get; set; }
    [Parameter] public GridItemResponsiveOptions? Large { get; set; }
    [Parameter] public GridItemResponsiveOptions? ExtraLarge { get; set; }
    [Parameter] public GridItemResponsiveOptions? ExtraExtraLarge { get; set; }

    [Parameter] public string? Class { get; set; }
    [Parameter] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        $"lattice-grid-item{(string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}")}";

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            Add(styles, "--grid-item-column-span", ColumnSpan?.ToString());
            Add(styles, "--grid-item-row-span", RowSpan?.ToString());

            Add(styles, "--grid-item-column-start", ColumnStart?.ToString());
            Add(styles, "--grid-item-column-end", ColumnEnd?.ToString());

            Add(styles, "--grid-item-row-start", RowStart?.ToString());
            Add(styles, "--grid-item-row-end", RowEnd?.ToString());

            Add(styles, "--grid-item-area", Area);
            Add(styles, "--grid-item-order", Order?.ToString());

            Add(styles, "--grid-item-align-self", GetAlignment(AlignSelf));
            Add(styles, "--grid-item-justify-self", GetAlignment(JustifySelf));

            Add(styles, "--grid-item-width", Width);
            Add(styles, "--grid-item-height", Height);
            Add(styles, "--grid-item-min-width", MinWidth);
            Add(styles, "--grid-item-max-width", MaxWidth);
            Add(styles, "--grid-item-min-height", MinHeight);
            Add(styles, "--grid-item-max-height", MaxHeight);

            AddResponsive(styles, "sm", Small);
            AddResponsive(styles, "md", Medium);
            AddResponsive(styles, "lg", Large);
            AddResponsive(styles, "xl", ExtraLarge);
            AddResponsive(styles, "xxl", ExtraExtraLarge);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join(";", styles);
        }
    }

    private static void AddResponsive(
        ICollection<string> styles,
        string breakpoint,
        GridItemResponsiveOptions? options)
    {
        if (options is null)
            return;

        var prefix = $"--grid-item-{breakpoint}-";

        Add(styles, prefix + "column-span", options.ColumnSpan?.ToString());
        Add(styles, prefix + "row-span", options.RowSpan?.ToString());

        Add(styles, prefix + "column-start", options.ColumnStart?.ToString());
        Add(styles, prefix + "column-end", options.ColumnEnd?.ToString());

        Add(styles, prefix + "row-start", options.RowStart?.ToString());
        Add(styles, prefix + "row-end", options.RowEnd?.ToString());

        Add(styles, prefix + "area", options.Area);
        Add(styles, prefix + "order", options.Order?.ToString());

        if (options.AlignSelf.HasValue)
            Add(styles, prefix + "align-self", GetAlignment(options.AlignSelf.Value));

        if (options.JustifySelf.HasValue)
            Add(styles, prefix + "justify-self", GetAlignment(options.JustifySelf.Value));
    }

    private static string GetAlignment(LayoutSelfAlignment value) => value switch
    {
        LayoutSelfAlignment.Start => "start",
        LayoutSelfAlignment.End => "end",
        LayoutSelfAlignment.Center => "center",
        LayoutSelfAlignment.Stretch => "stretch",
        LayoutSelfAlignment.Baseline => "baseline",
        _ => "auto"
    };

    private static void Add(
        ICollection<string> styles,
        string name,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            styles.Add($"{name}:{value.Trim()}");
    }
}