using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Primitives.AspectRatioPrimitive.Models;

namespace Lattice.Shared.DesignSystem.Primitives.AspectRatioPrimitive;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "AspectRatio",
    Description = "Constrains content to a specified aspect ratio.",
    Category = "Primitives",
    Icon = "maximize")]
public partial class AspectRatio: LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders content constrained to the aspect ratio.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the width-to-height ratio.")]
    public string Ratio { get; set; } = "1 / 1";

    [Parameter, LatticeParameter("Sets the aspect ratio container width.")]
    public string Width { get; set; } = "100%";

    [Parameter, LatticeParameter("Sets the maximum aspect ratio container width.")]
    public string? MaxWidth { get; set; }

    [Parameter, LatticeParameter("Sets how content overflowing the aspect ratio is handled.")]
    public string Overflow { get; set; } = "hidden";

    [Parameter, LatticeParameter("Sets the aspect ratio container background.")]
    public string? Background { get; set; }

    [Parameter, LatticeParameter("Sets the aspect ratio container corner radius.")]
    public string? Radius { get; set; }

    [Parameter, LatticeParameter("Sets how child content fits within the aspect ratio.")]
    public string ObjectFit { get; set; } = "cover";

    [Parameter, LatticeParameter("Sets responsive aspect ratio options for small screens.")]
    public AspectRatioResponsiveOptions? Small { get; set; }

    [Parameter, LatticeParameter("Sets responsive aspect ratio options for medium screens.")]
    public AspectRatioResponsiveOptions? Medium { get; set; }

    [Parameter, LatticeParameter("Sets responsive aspect ratio options for large screens.")]
    public AspectRatioResponsiveOptions? Large { get; set; }

    [Parameter, LatticeParameter("Sets responsive aspect ratio options for extra-large screens.")]
    public AspectRatioResponsiveOptions? ExtraLarge { get; set; }

    [Parameter, LatticeParameter("Sets responsive aspect ratio options for extra-extra-large screens.")]
    public AspectRatioResponsiveOptions? ExtraExtraLarge { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the aspect ratio container.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the aspect ratio container.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the aspect ratio root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        "lattice-aspect-ratio" +
        (string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}");

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            Add(styles, "--aspect-ratio", Ratio);
            Add(styles, "--aspect-width", Width);
            Add(styles, "--aspect-max-width", MaxWidth);

            Add(styles, "--aspect-overflow", Overflow);
            Add(styles, "--aspect-background", Background);
            Add(styles, "--aspect-radius", Radius);
            Add(styles, "--aspect-object-fit", ObjectFit);

            AddResponsive(styles, "sm", Small);
            AddResponsive(styles, "md", Medium);
            AddResponsive(styles, "lg", Large);
            AddResponsive(styles, "xl", ExtraLarge);
            AddResponsive(styles, "xxl", ExtraExtraLarge);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join(";", styles);
        }
    }

    private static void AddResponsive(
        ICollection<string> styles,
        string breakpoint,
        AspectRatioResponsiveOptions? options)
    {
        if (options is null)
            return;

        var prefix = $"--aspect-{breakpoint}-";

        Add(styles, prefix + "ratio", options.Ratio);
        Add(styles, prefix + "width", options.Width);
        Add(styles, prefix + "max-width", options.MaxWidth);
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