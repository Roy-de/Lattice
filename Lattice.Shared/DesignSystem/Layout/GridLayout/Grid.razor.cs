using Lattice.Shared.DesignSystem.Layout.GridLayout.Models;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;
namespace Lattice.Shared.DesignSystem.Layout.GridLayout;

using Microsoft.AspNetCore.Components;

public partial class Grid
{
    [Parameter] public RenderFragment? ChildContent { get; set; }

    // Grid definition
    [Parameter] public int Columns { get; set; } = 1;
    [Parameter] public string? TemplateColumns { get; set; }
    [Parameter] public string? Rows { get; set; }

    [Parameter] public string? AutoRows { get; set; }
    [Parameter] public string? AutoColumns { get; set; }

    [Parameter] public GridAutoFlow AutoFlow { get; set; } = GridAutoFlow.Row;

    // Spacing
    [Parameter] public string? Gap { get; set; }
    [Parameter] public string? RowGap { get; set; }
    [Parameter] public string? ColumnGap { get; set; }

    // Alignment
    [Parameter] public LayoutAlignment AlignItems { get; set; } = LayoutAlignment.Stretch;
    [Parameter] public LayoutAlignment JustifyItems { get; set; } = LayoutAlignment.Stretch;

    [Parameter] public LayoutContentAlignment AlignContent { get; set; } = LayoutContentAlignment.Stretch;
    [Parameter] public LayoutContentAlignment JustifyContent { get; set; } = LayoutContentAlignment.Stretch;

    // Dimensions
    [Parameter] public string? Width { get; set; } = "100%";
    [Parameter] public string? Height { get; set; }

    [Parameter] public string? MinWidth { get; set; }
    [Parameter] public string? MaxWidth { get; set; }
    [Parameter] public string? MinHeight { get; set; }
    [Parameter] public string? MaxHeight { get; set; }

    // Responsive
    [Parameter] public GridResponsiveOptions? Small { get; set; }
    [Parameter] public GridResponsiveOptions? Medium { get; set; }
    [Parameter] public GridResponsiveOptions? Large { get; set; }
    [Parameter] public GridResponsiveOptions? ExtraLarge { get; set; }
    [Parameter] public GridResponsiveOptions? ExtraExtraLarge { get; set; }

    // Presentation
    [Parameter] public bool Inline { get; set; }

    [Parameter] public string? Class { get; set; }
    [Parameter] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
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