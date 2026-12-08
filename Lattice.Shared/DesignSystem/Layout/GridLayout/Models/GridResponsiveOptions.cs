using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.GridLayout.Models;

public sealed class GridResponsiveOptions
{
    public int? Columns { get; set; }
    public string? TemplateColumns { get; set; }
    public string? TemplateRows { get; set; }

    public string? AutoRows { get; set; }
    public string? AutoColumns { get; set; }
    public GridAutoFlow? AutoFlow { get; set; }

    public string? Gap { get; set; }
    public string? RowGap { get; set; }
    public string? ColumnGap { get; set; }

    public LayoutAlignment? AlignItems { get; set; }
    public LayoutAlignment? JustifyItems { get; set; }

    public LayoutContentAlignment? AlignContent { get; set; }
    public LayoutContentAlignment? JustifyContent { get; set; }

    public string? Width { get; set; }
    public string? Height { get; set; }
    public string? MinWidth { get; set; }
    public string? MaxWidth { get; set; }
    public string? MinHeight { get; set; }
    public string? MaxHeight { get; set; }
}