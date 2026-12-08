namespace Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

public sealed class StackResponsiveOptions
{
    public LayoutDirection? Direction { get; set; }

    public bool? Reverse { get; set; }

    public LayoutWrap? Wrap { get; set; }

    public LayoutJustification? JustifyContent { get; set; }

    public LayoutAlignment? AlignItems { get; set; }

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
    
    public string? Flex { get; set; }

    public double? FlexGrow { get; set; }

    public double? FlexShrink { get; set; }

    public string? FlexBasis { get; set; }

    public LayoutSelfAlignment? AlignSelf { get; set; }

    public int? Order { get; set; }
}