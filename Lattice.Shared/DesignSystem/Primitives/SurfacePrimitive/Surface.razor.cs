using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Primitives.SurfacePrimitive;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Surface",
    Description = "Provides a styled surface for grouping content.",
    Category = "Primitives",
    Icon = "square")]
public partial class Surface: LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders content within the surface.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the surface background color.")]
    public string? Background { get; set; }

    [Parameter, LatticeParameter("Sets the foreground color used within the surface.")]
    public string? Foreground { get; set; }

    [Parameter, LatticeParameter("Sets the surface border shorthand.")]
    public string? Border { get; set; }

    [Parameter, LatticeParameter("Sets the surface border color.")]
    public string? BorderColor { get; set; }

    [Parameter, LatticeParameter("Sets the surface border width.")]
    public string? BorderWidth { get; set; }

    [Parameter, LatticeParameter("Sets the surface border style.")]
    public string? BorderStyle { get; set; }

    [Parameter, LatticeParameter("Sets the surface corner radius.")]
    public string? Radius { get; set; }

    [Parameter, LatticeParameter("Sets the surface shadow.")]
    public string? Shadow { get; set; }

    [Parameter, LatticeParameter("Sets the surface inner padding.")]
    public string? Padding { get; set; }

    [Parameter, LatticeParameter("Sets how overflowing surface content is handled.")]
    public string? Overflow { get; set; }

    [Parameter, LatticeParameter("Sets the surface width.")]
    public string? Width { get; set; }

    [Parameter, LatticeParameter("Sets the surface height.")]
    public string? Height { get; set; }

    [Parameter, LatticeParameter("Sets the minimum surface width.")]
    public string? MinWidth { get; set; }

    [Parameter, LatticeParameter("Sets the maximum surface width.")]
    public string? MaxWidth { get; set; }

    [Parameter, LatticeParameter("Sets the minimum surface height.")]
    public string? MinHeight { get; set; }

    [Parameter, LatticeParameter("Sets the maximum surface height.")]
    public string? MaxHeight { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the surface.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the surface.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the surface root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        $"lattice-surface" +
        (string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}");

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            Add(styles, "--surface-background", Background);
            Add(styles, "--surface-foreground", Foreground);

            Add(styles, "--surface-border", Border);
            Add(styles, "--surface-border-color", BorderColor);
            Add(styles, "--surface-border-width", BorderWidth);
            Add(styles, "--surface-border-style", BorderStyle);

            Add(styles, "--surface-radius", Radius);
            Add(styles, "--surface-shadow", Shadow);
            Add(styles, "--surface-padding", Padding);
            Add(styles, "--surface-overflow", Overflow);

            Add(styles, "--surface-width", Width);
            Add(styles, "--surface-height", Height);

            Add(styles, "--surface-min-width", MinWidth);
            Add(styles, "--surface-max-width", MaxWidth);

            Add(styles, "--surface-min-height", MinHeight);
            Add(styles, "--surface-max-height", MaxHeight);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join(";", styles);
        }
    }

    private static void Add(
        ICollection<string> styles,
        string property,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            styles.Add($"{property}:{value.Trim()}");
    }
}