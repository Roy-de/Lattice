using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.SplitLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.SplitLayout;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "SplitItem",
    Description = "Represents a pane within a split layout.",
    Category = "Layout",
    Icon = "square-split-horizontal")]
public partial class SplitItem : LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders the content within the split pane.")]
    public RenderFragment? ChildContent { get; set; }

    // Sizing
    [Parameter, LatticeParameter("Sets the preferred size of the split pane.")]
    public string? Size { get; set; }

    [Parameter, LatticeParameter("Sets the pane's flex-grow factor.")]
    public double? Grow { get; set; }

    [Parameter, LatticeParameter("Sets the pane's flex-shrink factor.")]
    public double? Shrink { get; set; }

    [Parameter, LatticeParameter("Sets the pane's flex-basis.")]
    public string? Basis { get; set; }

    // Dimensions
    [Parameter, LatticeParameter("Sets the split pane width.")]
    public string? Width { get; set; }

    [Parameter, LatticeParameter("Sets the split pane height.")]
    public string? Height { get; set; }

    [Parameter, LatticeParameter("Sets the minimum split pane width.")]
    public string? MinWidth { get; set; }

    [Parameter, LatticeParameter("Sets the maximum split pane width.")]
    public string? MaxWidth { get; set; }

    [Parameter, LatticeParameter("Sets the minimum split pane height.")]
    public string? MinHeight { get; set; }

    [Parameter, LatticeParameter("Sets the maximum split pane height.")]
    public string? MaxHeight { get; set; }

    // Responsive
    [Parameter, LatticeParameter("Sets responsive pane options for small screens.")] public SplitItemResponsiveOptions? Small { get; set; }
    [Parameter, LatticeParameter("Sets responsive pane options for medium screens.")] public SplitItemResponsiveOptions? Medium { get; set; }
    [Parameter, LatticeParameter("Sets responsive pane options for large screens.")] public SplitItemResponsiveOptions? Large { get; set; }
    [Parameter, LatticeParameter("Sets responsive pane options for extra-large screens.")] public SplitItemResponsiveOptions? ExtraLarge { get; set; }
    [Parameter, LatticeParameter("Sets responsive pane options for extra-extra-large screens.")] public SplitItemResponsiveOptions? ExtraExtraLarge { get; set; }

    // Presentation
    [Parameter, LatticeParameter("Adds CSS classes to the split pane.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the split pane.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the split pane root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        $"lattice-split-item{(string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}")}";

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>
            {
                "min-width: 0",
                "min-height: 0"
            };

            AddSize(styles, Size, Grow, Shrink, Basis);

            Add(styles, "--split-item-width", Width);
            Add(styles, "--split-item-height", Height);

            Add(styles, "--split-item-min-width", MinWidth);
            Add(styles, "--split-item-max-width", MaxWidth);

            Add(styles, "--split-item-min-height", MinHeight);
            Add(styles, "--split-item-max-height", MaxHeight);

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

    private static void AddSize(
        ICollection<string> styles,
        string? size,
        double? grow,
        double? shrink,
        string? basis)
    {
        if (!string.IsNullOrWhiteSpace(size))
        {
            if (size.Trim() == "*")
            {
                Add(styles, "--split-item-flex", "1 1 0%");
            }
            else
            {
                Add(styles, "--split-item-flex", $"0 0 {size.Trim()}");
            }

            return;
        }

        if (grow.HasValue || shrink.HasValue || !string.IsNullOrWhiteSpace(basis))
        {
            Add(styles, "--split-item-flex",
                $"{grow ?? 1} {shrink ?? 1} {basis ?? "0%"}");
        }
    }

    private static void AddResponsive(
        ICollection<string> styles,
        string breakpoint,
        SplitItemResponsiveOptions? options)
    {
        if (options is null)
            return;

        var prefix = $"--split-item-{breakpoint}-";

        AddSize(
            styles,
            options.Size,
            options.Grow,
            options.Shrink,
            options.Basis);

        // Responsive sizing overrides
        if (!string.IsNullOrWhiteSpace(options.Size))
        {
            var value = options.Size.Trim() == "*"
                ? "1 1 0%"
                : $"0 0 {options.Size.Trim()}";

            Add(styles, prefix + "flex", value);
        }
        else if (options.Grow.HasValue ||
                 options.Shrink.HasValue ||
                 !string.IsNullOrWhiteSpace(options.Basis))
        {
            Add(styles, prefix + "flex",
                $"{options.Grow ?? 1} {options.Shrink ?? 1} {options.Basis ?? "0%"}");
        }

        Add(styles, prefix + "min-width", options.MinWidth);
        Add(styles, prefix + "max-width", options.MaxWidth);

        Add(styles, prefix + "min-height", options.MinHeight);
        Add(styles, prefix + "max-height", options.MaxHeight);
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