using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.SplitLayout.Models;

public sealed class SplitResponsiveOptions
{
    public LayoutDirection? Direction { get; set; }

    public bool? Reverse { get; set; }

    public string? Gap { get; set; }

    public string? Ratio { get; set; }

    public string? Width { get; set; }
    public string? Height { get; set; }

    public string? MinWidth { get; set; }
    public string? MaxWidth { get; set; }

    public string? MinHeight { get; set; }
    public string? MaxHeight { get; set; }
}