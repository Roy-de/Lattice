using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.OverlayLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.OverlayLayout;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Overlay",
    Description = "Provides a layered container for overlay content.",
    Category = "Overlays",
    Icon = "layers")]
public partial class Overlay : LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders content within the overlay container.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the overlay width.")]
    public string? Width { get; set; }

    [Parameter, LatticeParameter("Sets the overlay height.")]
    public string? Height { get; set; }

    [Parameter, LatticeParameter("Sets the minimum overlay width.")]
    public string? MinWidth { get; set; }

    [Parameter, LatticeParameter("Sets the maximum overlay width.")]
    public string? MaxWidth { get; set; }

    [Parameter, LatticeParameter("Sets the minimum overlay height.")]
    public string? MinHeight { get; set; }

    [Parameter, LatticeParameter("Sets the maximum overlay height.")]
    public string? MaxHeight { get; set; }

    [Parameter, LatticeParameter("Sets how overflowing overlay content is handled.")]
    public OverlayOverflow Overflow { get; set; }
        = OverlayOverflow.Visible;

    [Parameter, LatticeParameter("Adds CSS classes to the overlay.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the overlay.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the overlay root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        string.IsNullOrWhiteSpace(Class)
            ? "lattice-overlay"
            : $"lattice-overlay {Class}";

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>
            {
                $"overflow: {GetOverflow(Overflow)}"
            };

            AddStyle(styles, "width", Width);
            AddStyle(styles, "height", Height);

            AddStyle(styles, "min-width", MinWidth);
            AddStyle(styles, "max-width", MaxWidth);

            AddStyle(styles, "min-height", MinHeight);
            AddStyle(styles, "max-height", MaxHeight);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join("; ", styles) + ";";
        }
    }

    private static string GetOverflow(OverlayOverflow overflow) =>
        overflow switch
        {
            OverlayOverflow.Hidden => "hidden",
            OverlayOverflow.Auto => "auto",
            OverlayOverflow.Scroll => "scroll",
            _ => "visible"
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