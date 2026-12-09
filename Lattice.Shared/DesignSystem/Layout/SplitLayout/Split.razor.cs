using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;
using Lattice.Shared.DesignSystem.Layout.SplitLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.SplitLayout;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Split",
    Description = "Arranges content into separate panes.",
    Category = "Layout",
    Icon = "columns-2")]
public partial class Split : LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders the panes arranged in the split layout.")]
    public RenderFragment? ChildContent { get; set; }

    // Direction
    [Parameter, LatticeParameter("Sets the direction in which panes are arranged.")]
    public LayoutDirection Direction { get; set; }
        = LayoutDirection.Horizontal;

    [Parameter, LatticeParameter("Reverses the order of the split panes.")]
    public bool Reverse { get; set; }

    // Distribution
    [Parameter, LatticeParameter("Sets the relative sizes of the two split panes.")]
    public string? Ratio { get; set; }

    // Spacing
    [Parameter, LatticeParameter("Sets the gap between split panes.")]
    public string? Gap { get; set; }

    // Dimensions
    [Parameter, LatticeParameter("Sets the split layout width.")]
    public string? Width { get; set; } = "100%";

    [Parameter, LatticeParameter("Sets the split layout height.")]
    public string? Height { get; set; }

    [Parameter, LatticeParameter("Sets the minimum split layout width.")]
    public string? MinWidth { get; set; }

    [Parameter, LatticeParameter("Sets the maximum split layout width.")]
    public string? MaxWidth { get; set; }

    [Parameter, LatticeParameter("Sets the minimum split layout height.")]
    public string? MinHeight { get; set; }

    [Parameter, LatticeParameter("Sets the maximum split layout height.")]
    public string? MaxHeight { get; set; }

    // Responsive
    [Parameter, LatticeParameter("Sets responsive split options for small screens.")] public SplitResponsiveOptions? Small { get; set; }
    [Parameter, LatticeParameter("Sets responsive split options for medium screens.")] public SplitResponsiveOptions? Medium { get; set; }
    [Parameter, LatticeParameter("Sets responsive split options for large screens.")] public SplitResponsiveOptions? Large { get; set; }
    [Parameter, LatticeParameter("Sets responsive split options for extra-large screens.")] public SplitResponsiveOptions? ExtraLarge { get; set; }
    [Parameter, LatticeParameter("Sets responsive split options for extra-extra-large screens.")] public SplitResponsiveOptions? ExtraExtraLarge { get; set; }

    // Presentation
    [Parameter, LatticeParameter("Adds CSS classes to the split layout.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the split layout.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the split layout root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        $"lattice-split{(string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}")}";

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            Add(styles, "--split-direction", GetDirection(Direction));
            Add(styles, "--split-reverse", Reverse ? "row-reverse" : "row");

            Add(styles, "--split-gap", Gap);

            Add(styles, "--split-width", Width);
            Add(styles, "--split-height", Height);

            Add(styles, "--split-min-width", MinWidth);
            Add(styles, "--split-max-width", MaxWidth);

            Add(styles, "--split-min-height", MinHeight);
            Add(styles, "--split-max-height", MaxHeight);

            AddRatio(styles, Ratio, "");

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

    private static string GetDirection(LayoutDirection direction) =>
        direction == LayoutDirection.Vertical ? "column" : "row";

    private static void AddResponsive(
        ICollection<string> styles,
        string breakpoint,
        SplitResponsiveOptions? options)
    {
        if (options is null)
            return;

        var prefix = $"--split-{breakpoint}-";

        if (options.Direction.HasValue)
            Add(styles, prefix + "direction", GetDirection(options.Direction.Value));

        if (options.Reverse.HasValue)
        {
            var direction = options.Direction ?? LayoutDirection.Horizontal;

            var reverse = options.Reverse.Value;

            var value = direction == LayoutDirection.Vertical
                ? reverse ? "column-reverse" : "column"
                : reverse ? "row-reverse" : "row";

            Add(styles, prefix + "flex-direction", value);
        }

        Add(styles, prefix + "gap", options.Gap);

        AddRatio(styles, options.Ratio, breakpoint);

        Add(styles, prefix + "width", options.Width);
        Add(styles, prefix + "height", options.Height);

        Add(styles, prefix + "min-width", options.MinWidth);
        Add(styles, prefix + "max-width", options.MaxWidth);

        Add(styles, prefix + "min-height", options.MinHeight);
        Add(styles, prefix + "max-height", options.MaxHeight);
    }

    private static void AddRatio(
        ICollection<string> styles,
        string? ratio,
        string breakpoint)
    {
        if (string.IsNullOrWhiteSpace(ratio))
            return;

        var parts = ratio.Split('/');

        if (parts.Length != 2 ||
            !double.TryParse(
                parts[0].Trim(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out var first) ||
            !double.TryParse(
                parts[1].Trim(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out var second) ||
            first <= 0 || second <= 0)
        {
            return;
        }

        var total = first + second;

        Add(styles, $"--split-{breakpoint}-first",
            $"{first / total * 100:0.####}%");

        Add(styles, $"--split-{breakpoint}-second",
            $"{second / total * 100:0.####}%");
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