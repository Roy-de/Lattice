using Lattice.Shared.DesignSystem.Components.Text.Highlight.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Text.Highlight;

public partial class Highlight
{
    [Parameter]
    public HighlightVariant Variant { get; set; } = HighlightVariant.Error;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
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