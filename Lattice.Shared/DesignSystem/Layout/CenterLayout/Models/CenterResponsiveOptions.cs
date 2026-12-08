namespace Lattice.Shared.DesignSystem.Layout.CenterLayout.Models;

public sealed class CenterResponsiveOptions
{
    public CenterHorizontalAlignment? HorizontalAlignment { get; set; }

    public CenterVerticalAlignment? VerticalAlignment { get; set; }

    public string? Width { get; set; }

    public string? Height { get; set; }

    public string? MinWidth { get; set; }

    public string? MaxWidth { get; set; }

    public string? MinHeight { get; set; }

    public string? MaxHeight { get; set; }
}