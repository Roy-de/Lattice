using Lattice.Shared.DesignSystem.Layout.GridLayout.Models;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.GridLayout;

using Microsoft.AspNetCore.Components;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "GridItem",
    Description = "Defines an item placed within a grid layout.",
    Category = "Layout",
    Icon = "layout-grid")]
public partial class GridItem
{
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Renders the content placed in the grid item.")] public RenderFragment? ChildContent { get; set; }

    // Placement
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets how many grid columns the item spans.")] public int? ColumnSpan { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets how many grid rows the item spans.")] public int? RowSpan { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the grid column line where the item starts.")] public int? ColumnStart { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the grid column line where the item ends.")] public int? ColumnEnd { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the grid row line where the item starts.")] public int? RowStart { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the grid row line where the item ends.")] public int? RowEnd { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Assigns the item to a named grid area.")] public string? Area { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the item's visual order within the layout.")] public int? Order { get; set; }

    // Self alignment
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the item's alignment along the block axis.")] public LayoutSelfAlignment AlignSelf { get; set; } = LayoutSelfAlignment.Auto;
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the item's alignment along the inline axis.")] public LayoutSelfAlignment JustifySelf { get; set; } = LayoutSelfAlignment.Auto;

    // Dimensions
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the grid item's width.")] public string? Width { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the grid item's height.")] public string? Height { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the minimum grid item width.")] public string? MinWidth { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the maximum grid item width.")] public string? MaxWidth { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the minimum grid item height.")] public string? MinHeight { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the maximum grid item height.")] public string? MaxHeight { get; set; }

    // Responsive
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive grid item options for small screens.")] public GridItemResponsiveOptions? Small { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive grid item options for medium screens.")] public GridItemResponsiveOptions? Medium { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive grid item options for large screens.")] public GridItemResponsiveOptions? Large { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive grid item options for extra-large screens.")] public GridItemResponsiveOptions? ExtraLarge { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive grid item options for extra-extra-large screens.")] public GridItemResponsiveOptions? ExtraExtraLarge { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Adds CSS classes to the grid item.")] public string? Class { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets inline CSS styles on the grid item.")] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [Lattice.SDUI.Registry.LatticeParameter("Passes unmatched attributes to the grid item root element.")]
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