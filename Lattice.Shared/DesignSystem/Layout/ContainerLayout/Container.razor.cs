using Lattice.Shared.DesignSystem.Layout.ContainerLayout.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Layout.ContainerLayout;

public partial class Container
{
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // Width configuration
    [Parameter]
    public ContainerSize Size { get; set; } = ContainerSize.Large;

    [Parameter]
    public string? MaxWidth { get; set; }

    [Parameter]
    public bool Fluid { get; set; }

    // Spacing
    [Parameter]
    public string? PaddingX { get; set; } = "16px";

    [Parameter]
    public string? PaddingY { get; set; }

    // Responsive configuration
    [Parameter]
    public ContainerResponsiveOptions? Small { get; set; }

    [Parameter]
    public ContainerResponsiveOptions? Medium { get; set; }

    [Parameter]
    public ContainerResponsiveOptions? Large { get; set; }

    [Parameter]
    public ContainerResponsiveOptions? ExtraLarge { get; set; }

    [Parameter]
    public ContainerResponsiveOptions? ExtraExtraLarge { get; set; }

    // Presentation
    [Parameter]
    public bool Centered { get; set; } = true;

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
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