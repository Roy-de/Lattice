using Lattice.Shared.DesignSystem.Components.Text.Highlight.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Text.Highlight;

public partial class Highlight
{
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the highlight's visual variant.")]
    public HighlightVariant Variant { get; set; } = HighlightVariant.Error;

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Renders the highlighted content.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Adds CSS classes to the highlight.")]
    public string? Class { get; set; }

    protected string RootClass =>
        string.Join(" ",
            new[]
            {
                "text-highlight",
                $"text-highlight--{Variant.ToString().ToLowerInvariant()}",
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x)));
}