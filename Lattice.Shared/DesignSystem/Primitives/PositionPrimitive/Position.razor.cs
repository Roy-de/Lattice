using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Primitives.PositionPrimitive.Models;

namespace Lattice.Shared.DesignSystem.Primitives.PositionPrimitive;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Position",
    Description = "Positions content relative to its containing element.",
    Category = "Primitives",
    Icon = "move")]
public partial class Position: LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders the content whose position is configured.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the CSS positioning mode.")]
    public PositionMode Mode { get; set; } = PositionMode.Relative;

    [Parameter, LatticeParameter("Sets the offset from the top edge.")]
    public string? Top { get; set; }

    [Parameter, LatticeParameter("Sets the offset from the right edge.")]
    public string? Right { get; set; }

    [Parameter, LatticeParameter("Sets the offset from the bottom edge.")]
    public string? Bottom { get; set; }

    [Parameter, LatticeParameter("Sets the offset from the left edge.")]
    public string? Left { get; set; }

    [Parameter, LatticeParameter("Sets the inset applied to all positioned edges.")]
    public string? Inset { get; set; }

    [Parameter, LatticeParameter("Sets the stacking order of the positioned content.")]
    public string? ZIndex { get; set; }

    [Parameter, LatticeParameter("Sets the positioned content width.")]
    public string? Width { get; set; }

    [Parameter, LatticeParameter("Sets the positioned content height.")]
    public string? Height { get; set; }

    [Parameter, LatticeParameter("Sets the minimum positioned content width.")]
    public string? MinWidth { get; set; }

    [Parameter, LatticeParameter("Sets the maximum positioned content width.")]
    public string? MaxWidth { get; set; }

    [Parameter, LatticeParameter("Sets the minimum positioned content height.")]
    public string? MinHeight { get; set; }

    [Parameter, LatticeParameter("Sets the maximum positioned content height.")]
    public string? MaxHeight { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the positioned content.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the positioned content.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the position root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        $"lattice-position" +
        (string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}");

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            Add(styles, "--position-mode", GetMode(Mode));

            Add(styles, "--position-top", Top);
            Add(styles, "--position-right", Right);
            Add(styles, "--position-bottom", Bottom);
            Add(styles, "--position-left", Left);
            Add(styles, "--position-inset", Inset);

            Add(styles, "--position-z-index", ZIndex);

            Add(styles, "--position-width", Width);
            Add(styles, "--position-height", Height);

            Add(styles, "--position-min-width", MinWidth);
            Add(styles, "--position-max-width", MaxWidth);

            Add(styles, "--position-min-height", MinHeight);
            Add(styles, "--position-max-height", MaxHeight);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join(";", styles);
        }
    }

    private static string GetMode(PositionMode mode) =>
        mode switch
        {
            PositionMode.Static => "static",
            PositionMode.Absolute => "absolute",
            PositionMode.Fixed => "fixed",
            PositionMode.Sticky => "sticky",
            _ => "relative"
        };

    private static void Add(
        ICollection<string> styles,
        string property,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            styles.Add($"{property}:{value.Trim()}");
    }
}