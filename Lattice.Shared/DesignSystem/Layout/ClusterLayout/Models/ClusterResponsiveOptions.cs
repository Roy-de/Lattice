using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.ClusterLayout.Models;

public sealed class ClusterResponsiveOptions
{
    public LayoutWrap? Wrap { get; set; }

    public bool? Reverse { get; set; }

    public LayoutAlignment? AlignItems { get; set; }

    public LayoutJustification? Justification { get; set; }

    public LayoutContentAlignment? AlignContent { get; set; }

    public string? Gap { get; set; }

    public string? RowGap { get; set; }

    public string? ColumnGap { get; set; }

    public string? Width { get; set; }

    public string? Height { get; set; }

    public string? MinWidth { get; set; }

    public string? MaxWidth { get; set; }

    public string? MinHeight { get; set; }

    public string? MaxHeight { get; set; }
}