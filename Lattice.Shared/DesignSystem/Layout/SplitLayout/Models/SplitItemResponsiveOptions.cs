namespace Lattice.Shared.DesignSystem.Layout.SplitLayout.Models;

public sealed class SplitItemResponsiveOptions
{
    public string? Size { get; set; }

    public double? Grow { get; set; }

    public double? Shrink { get; set; }

    public string? Basis { get; set; }

    public string? MinWidth { get; set; }
    public string? MaxWidth { get; set; }

    public string? MinHeight { get; set; }
    public string? MaxHeight { get; set; }
}