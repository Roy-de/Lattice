using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.GridLayout.Models;

public sealed class GridItemResponsiveOptions
{
    public int? ColumnSpan { get; set; }
    public int? RowSpan { get; set; }

    public int? ColumnStart { get; set; }
    public int? ColumnEnd { get; set; }

    public int? RowStart { get; set; }
    public int? RowEnd { get; set; }

    public string? Area { get; set; }

    public LayoutSelfAlignment? AlignSelf { get; set; }
    public LayoutSelfAlignment? JustifySelf { get; set; }

    public int? Order { get; set; }
}