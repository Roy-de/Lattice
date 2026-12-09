using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;
using Lattice.Shared.DesignSystem.Layout.OverlayLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.OverlayLayout;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "OverlayItem",
    Description = "Positions an individual item within an overlay.",
    Category = "Overlays",
    Icon = "layers-2")]
public partial class OverlayItem : LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders the content positioned within the overlay.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the stacking layer of the overlay item.")]
    public int Layer { get; set; }

    [Parameter, LatticeParameter("Sets whether the item is positioned relative to the overlay or absolutely.")]
    public OverlayPosition Position { get; set; }
        = OverlayPosition.Relative;

    [Parameter, LatticeParameter("Sets the horizontal alignment of the item content.")]
    public LayoutAlignment HorizontalAlignment { get; set; }
        = LayoutAlignment.Stretch;

    [Parameter, LatticeParameter("Sets the vertical alignment of the item content.")]
    public LayoutAlignment VerticalAlignment { get; set; }
        = LayoutAlignment.Stretch;

    [Parameter, LatticeParameter("Makes the item fill the available overlay area.")]
    public bool Fill { get; set; }

    [Parameter, LatticeParameter("Sets the overlay item width.")]
    public string? Width { get; set; }

    [Parameter, LatticeParameter("Sets the overlay item height.")]
    public string? Height { get; set; }

    [Parameter, LatticeParameter("Sets the minimum overlay item width.")]
    public string? MinWidth { get; set; }

    [Parameter, LatticeParameter("Sets the maximum overlay item width.")]
    public string? MaxWidth { get; set; }

    [Parameter, LatticeParameter("Sets the minimum overlay item height.")]
    public string? MinHeight { get; set; }

    [Parameter, LatticeParameter("Sets the maximum overlay item height.")]
    public string? MaxHeight { get; set; }

    [Parameter, LatticeParameter("Sets the item's distance from the top edge.")]
    public string? Top { get; set; }

    [Parameter, LatticeParameter("Sets the item's distance from the right edge.")]
    public string? Right { get; set; }

    [Parameter, LatticeParameter("Sets the item's distance from the bottom edge.")]
    public string? Bottom { get; set; }

    [Parameter, LatticeParameter("Sets the item's distance from the left edge.")]
    public string? Left { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the overlay item.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the overlay item.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the overlay item root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        string.IsNullOrWhiteSpace(Class)
            ? "lattice-overlay-item"
            : $"lattice-overlay-item {Class}";

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>
            {
                $"position: {GetPosition(Position)}",
                $"z-index: {Layer}",
                "display: flex",
                $"justify-content: {GetJustification(HorizontalAlignment)}",
                $"align-items: {GetAlignment(VerticalAlignment)}",
                "min-width: 0",
                "min-height: 0"
            };

            if (Position == OverlayPosition.Absolute)
                styles.Add("inset: 0");

            if (Fill)
            {
                AddStyle(styles, "width", "100%");
                AddStyle(styles, "height", "100%");
            }

            AddStyle(styles, "width", Width);
            AddStyle(styles, "height", Height);

            AddStyle(styles, "min-width", MinWidth);
            AddStyle(styles, "max-width", MaxWidth);

            AddStyle(styles, "min-height", MinHeight);
            AddStyle(styles, "max-height", MaxHeight);

            AddStyle(styles, "top", Top);
            AddStyle(styles, "right", Right);
            AddStyle(styles, "bottom", Bottom);
            AddStyle(styles, "left", Left);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join("; ", styles) + ";";
        }
    }

    private static string GetPosition(OverlayPosition position) =>
        position switch
        {
            OverlayPosition.Absolute => "absolute",
            _ => "relative"
        };

    private static string GetJustification(LayoutAlignment alignment) =>
        alignment switch
        {
            LayoutAlignment.Start => "flex-start",
            LayoutAlignment.End => "flex-end",
            LayoutAlignment.Center => "center",
            _ => "stretch"
        };

    private static string GetAlignment(LayoutAlignment alignment) =>
        alignment switch
        {
            LayoutAlignment.Start => "flex-start",
            LayoutAlignment.End => "flex-end",
            LayoutAlignment.Center => "center",
            LayoutAlignment.Stretch => "stretch",
            LayoutAlignment.Baseline => "baseline",
            _ => "stretch"
        };

    private static void AddStyle(
        ICollection<string> styles,
        string property,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            styles.Add($"{property}: {value.Trim()}");
    }
}