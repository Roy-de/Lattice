using Lattice.Shared.DesignSystem.Layout.GridLayout.Models;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;
namespace Lattice.Shared.DesignSystem.Layout.GridLayout;

using Microsoft.AspNetCore.Components;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Grid",
    Description = "Arranges content in a responsive grid.",
    Category = "Layout",
    Icon = "grid-2x2")]
public partial class Grid
{
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Renders the items arranged in the grid.")] public RenderFragment? ChildContent { get; set; }

    // Grid definition
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the number of grid columns.")] public int Columns { get; set; } = 1;
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the CSS grid template for columns.")] public string? TemplateColumns { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the CSS grid template for rows.")] public string? Rows { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the size of automatically created rows.")] public string? AutoRows { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the size of automatically created columns.")] public string? AutoColumns { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets how auto-placed grid items flow.")] public GridAutoFlow AutoFlow { get; set; } = GridAutoFlow.Row;

    // Spacing
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the gap between grid rows and columns.")] public string? Gap { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the gap between grid rows.")] public string? RowGap { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the gap between grid columns.")] public string? ColumnGap { get; set; }

    // Alignment
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets item alignment along the grid's block axis.")] public LayoutAlignment AlignItems { get; set; } = LayoutAlignment.Stretch;
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets item alignment along the grid's inline axis.")] public LayoutAlignment JustifyItems { get; set; } = LayoutAlignment.Stretch;

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets how grid tracks are aligned along the block axis.")] public LayoutContentAlignment AlignContent { get; set; } = LayoutContentAlignment.Stretch;
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets how grid tracks are aligned along the inline axis.")] public LayoutContentAlignment JustifyContent { get; set; } = LayoutContentAlignment.Stretch;

    // Dimensions
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the grid width.")] public string? Width { get; set; } = "100%";
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the grid height.")] public string? Height { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the minimum grid width.")] public string? MinWidth { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the maximum grid width.")] public string? MaxWidth { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the minimum grid height.")] public string? MinHeight { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the maximum grid height.")] public string? MaxHeight { get; set; }

    // Responsive
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive grid options for small screens.")] public GridResponsiveOptions? Small { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive grid options for medium screens.")] public GridResponsiveOptions? Medium { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive grid options for large screens.")] public GridResponsiveOptions? Large { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive grid options for extra-large screens.")] public GridResponsiveOptions? ExtraLarge { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive grid options for extra-extra-large screens.")] public GridResponsiveOptions? ExtraExtraLarge { get; set; }

    // Presentation
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Displays the grid as an inline layout.")] public bool Inline { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Adds CSS classes to the grid.")] public string? Class { get; set; }
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets inline CSS styles on the grid.")] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [Lattice.SDUI.Registry.LatticeParameter("Passes unmatched attributes to the grid root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        $"lattice-grid{(Inline ? " lattice-grid--inline" : "")}" +
        (string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}");

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            Add(styles, "--grid-columns", GetColumns(Columns));
            Add(styles, "--grid-template-columns", TemplateColumns);
            Add(styles, "--grid-template-rows", Rows);

            Add(styles, "--grid-auto-rows", AutoRows);
            Add(styles, "--grid-auto-columns", AutoColumns);
            Add(styles, "--grid-auto-flow", GetAutoFlow(AutoFlow));

            Add(styles, "--grid-gap", Gap);
            Add(styles, "--grid-row-gap", RowGap);
            Add(styles, "--grid-column-gap", ColumnGap);

            Add(styles, "--grid-align-items", GetAlignment(AlignItems));
            Add(styles, "--grid-justify-items", GetAlignment(JustifyItems));

            Add(styles, "--grid-align-content", GetContentAlignment(AlignContent));
            Add(styles, "--grid-justify-content", GetContentAlignment(JustifyContent));

            Add(styles, "--grid-width", Width);
            Add(styles, "--grid-height", Height);
            Add(styles, "--grid-min-width", MinWidth);
            Add(styles, "--grid-max-width", MaxWidth);
            Add(styles, "--grid-min-height", MinHeight);
            Add(styles, "--grid-max-height", MaxHeight);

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
        GridResponsiveOptions? options)
    {
        if (options is null)
            return;

        var prefix = $"--grid-{breakpoint}-";

        if (!string.IsNullOrWhiteSpace(options.TemplateColumns))
        {
            Add(styles, prefix + "template-columns", options.TemplateColumns);
        }
        else if (options.Columns.HasValue)
        {
            Add(styles, prefix + "columns", GetColumns(options.Columns.Value));
        }

        Add(styles, prefix + "template-rows", options.TemplateRows);
        Add(styles, prefix + "auto-rows", options.AutoRows);
        Add(styles, prefix + "auto-columns", options.AutoColumns);

        if (options.AutoFlow.HasValue)
            Add(styles, prefix + "auto-flow", GetAutoFlow(options.AutoFlow.Value));

        Add(styles, prefix + "gap", options.Gap);
        Add(styles, prefix + "row-gap", options.RowGap);
        Add(styles, prefix + "column-gap", options.ColumnGap);

        if (options.AlignItems.HasValue)
            Add(styles, prefix + "align-items", GetAlignment(options.AlignItems.Value));

        if (options.JustifyItems.HasValue)
            Add(styles, prefix + "justify-items", GetAlignment(options.JustifyItems.Value));

        if (options.AlignContent.HasValue)
            Add(styles, prefix + "align-content", GetContentAlignment(options.AlignContent.Value));

        if (options.JustifyContent.HasValue)
            Add(styles, prefix + "justify-content", GetContentAlignment(options.JustifyContent.Value));

        Add(styles, prefix + "width", options.Width);
        Add(styles, prefix + "height", options.Height);
        Add(styles, prefix + "min-width", options.MinWidth);
        Add(styles, prefix + "max-width", options.MaxWidth);
        Add(styles, prefix + "min-height", options.MinHeight);
        Add(styles, prefix + "max-height", options.MaxHeight);
    }

    private static string GetColumns(int columns) =>
        $"repeat({Math.Max(1, columns)}, minmax(0, 1fr))";

    private static string GetAutoFlow(GridAutoFlow value) => value switch
    {
        GridAutoFlow.Column => "column",
        GridAutoFlow.Dense => "dense",
        GridAutoFlow.RowDense => "row dense",
        GridAutoFlow.ColumnDense => "column dense",
        _ => "row"
    };

    private static string GetAlignment(LayoutAlignment value) => value switch
    {
        LayoutAlignment.Start => "start",
        LayoutAlignment.End => "end",
        LayoutAlignment.Center => "center",
        LayoutAlignment.Baseline => "baseline",
        _ => "stretch"
    };

    private static string GetContentAlignment(LayoutContentAlignment value) => value switch
    {
        LayoutContentAlignment.Start => "start",
        LayoutContentAlignment.End => "end",
        LayoutContentAlignment.Center => "center",
        LayoutContentAlignment.SpaceBetween => "space-between",
        LayoutContentAlignment.SpaceAround => "space-around",
        LayoutContentAlignment.SpaceEvenly => "space-evenly",
        _ => "stretch"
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