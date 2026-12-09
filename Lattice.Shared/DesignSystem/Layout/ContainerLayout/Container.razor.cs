using Lattice.Shared.DesignSystem.Layout.ContainerLayout.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Layout.ContainerLayout;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Container",
    Description = "Constrains content to a centered responsive width.",
    Category = "Layout",
    Icon = "box")]
public partial class Container
{
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Renders the content inside the container.")]
    public RenderFragment? ChildContent { get; set; }

    // Width configuration
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the maximum-width preset for the container.")]
    public ContainerSize Size { get; set; } = ContainerSize.Large;

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Overrides the container's maximum width.")]
    public string? MaxWidth { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Allows the container to use the full available width.")]
    public bool Fluid { get; set; }

    // Spacing
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the horizontal inner padding.")]
    public string? PaddingX { get; set; } = "16px";

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the vertical inner padding.")]
    public string? PaddingY { get; set; }

    // Responsive configuration
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive container options for small screens.")]
    public ContainerResponsiveOptions? Small { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive container options for medium screens.")]
    public ContainerResponsiveOptions? Medium { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive container options for large screens.")]
    public ContainerResponsiveOptions? Large { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive container options for extra-large screens.")]
    public ContainerResponsiveOptions? ExtraLarge { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive container options for extra-extra-large screens.")]
    public ContainerResponsiveOptions? ExtraExtraLarge { get; set; }

    // Presentation
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Centers the container horizontally.")]
    public bool Centered { get; set; } = true;

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Adds CSS classes to the container.")]
    public string? Class { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets inline CSS styles on the container.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [Lattice.SDUI.Registry.LatticeParameter("Passes unmatched attributes to the container root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        $"lattice-container" +
        (Fluid ? " lattice-container--fluid" : "") +
        (Centered ? " lattice-container--centered" : "") +
        (string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}");

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            Add(styles, "--container-max-width",
                MaxWidth ?? GetMaxWidth(Size));

            Add(styles, "--container-padding-x", PaddingX);
            Add(styles, "--container-padding-y", PaddingY);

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

    private static string GetMaxWidth(ContainerSize size) => size switch
    {
        ContainerSize.Small => "640px",
        ContainerSize.Medium => "768px",
        ContainerSize.Large => "1024px",
        ContainerSize.ExtraLarge => "1200px",
        ContainerSize.Wide => "1400px",
        ContainerSize.Full => "100%",
        _ => "1024px"
    };

    private static void AddResponsive(
        ICollection<string> styles,
        string breakpoint,
        ContainerResponsiveOptions? options)
    {
        if (options is null)
            return;

        var prefix = $"--container-{breakpoint}-";

        Add(styles, prefix + "max-width", options.MaxWidth);
        Add(styles, prefix + "padding-x", options.PaddingX);
        Add(styles, prefix + "padding-y", options.PaddingY);
    }

    private static void Add(
        ICollection<string> styles,
        string name,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            styles.Add($"{name}:{value.Trim()}");
    }
}