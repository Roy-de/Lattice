using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.ClusterLayout.Models;
using Lattice.Shared.DesignSystem.Layout.StackLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.ClusterLayout;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Cluster",
    Description = "Arranges related items in a wrapping horizontal group.",
    Category = "Layout",
    Icon = "network")]
public partial class Cluster: LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders the items arranged in the cluster.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets how cluster items wrap when space is limited.")]
    public LayoutWrap Wrap { get; set; } = LayoutWrap.Wrap;

    [Parameter, LatticeParameter("Reverses the order of items in the cluster.")]
    public bool Reverse { get; set; }

    [Parameter, LatticeParameter("Sets how items are aligned along the cross axis.")]
    public LayoutAlignment AlignItems { get; set; } = LayoutAlignment.Center;

    [Parameter, LatticeParameter("Sets how items are distributed along the main axis.")]
    public LayoutJustification Justification { get; set; } = LayoutJustification.Start;

    [Parameter, LatticeParameter("Sets how wrapped rows are aligned within the cluster.")]
    public LayoutContentAlignment AlignContent { get; set; } = LayoutContentAlignment.Start;

    [Parameter, LatticeParameter("Sets the gap between cluster items.")]
    public string? Gap { get; set; }

    [Parameter, LatticeParameter("Sets the gap between cluster rows.")]
    public string? RowGap { get; set; }

    [Parameter, LatticeParameter("Sets the gap between cluster columns.")]
    public string? ColumnGap { get; set; }

    [Parameter, LatticeParameter("Sets the cluster width.")]
    public string Width { get; set; } = "100%";

    [Parameter, LatticeParameter("Sets the cluster height.")]
    public string? Height { get; set; }

    [Parameter, LatticeParameter("Sets the minimum cluster width.")]
    public string? MinWidth { get; set; }

    [Parameter, LatticeParameter("Sets the maximum cluster width.")]
    public string? MaxWidth { get; set; }

    [Parameter, LatticeParameter("Sets the minimum cluster height.")]
    public string? MinHeight { get; set; }

    [Parameter, LatticeParameter("Sets the maximum cluster height.")]
    public string? MaxHeight { get; set; }

    [Parameter, LatticeParameter("Displays the cluster as an inline layout.")]
    public bool Inline { get; set; }

    [Parameter, LatticeParameter("Sets responsive cluster options for small screens.")]
    public ClusterResponsiveOptions? Small { get; set; }

    [Parameter, LatticeParameter("Sets responsive cluster options for medium screens.")]
    public ClusterResponsiveOptions? Medium { get; set; }

    [Parameter, LatticeParameter("Sets responsive cluster options for large screens.")]
    public ClusterResponsiveOptions? Large { get; set; }

    [Parameter, LatticeParameter("Sets responsive cluster options for extra-large screens.")]
    public ClusterResponsiveOptions? ExtraLarge { get; set; }

    [Parameter, LatticeParameter("Sets responsive cluster options for extra-extra-large screens.")]
    public ClusterResponsiveOptions? ExtraExtraLarge { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the cluster.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the cluster.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the cluster root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        $"lattice-cluster{(Inline ? " lattice-cluster-inline" : "")}" +
        (string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}");

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            Add(styles, "--cluster-wrap", GetWrap(Wrap));
            Add(styles, "--cluster-flex-direction", Reverse ? "row-reverse" : "row");

            Add(styles, "--cluster-align-items", GetAlignment(AlignItems));
            Add(styles, "--cluster-justify-content", GetJustification(Justification));
            Add(styles, "--cluster-align-content", GetContentAlignment(AlignContent));

            Add(styles, "--cluster-gap", Gap);
            Add(styles, "--cluster-row-gap", RowGap);
            Add(styles, "--cluster-column-gap", ColumnGap);

            Add(styles, "--cluster-width", Width);
            Add(styles, "--cluster-height", Height);

            Add(styles, "--cluster-min-width", MinWidth);
            Add(styles, "--cluster-max-width", MaxWidth);

            Add(styles, "--cluster-min-height", MinHeight);
            Add(styles, "--cluster-max-height", MaxHeight);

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

    private void AddResponsive(
        ICollection<string> styles,
        string breakpoint,
        ClusterResponsiveOptions? options)
    {
        if (options is null)
            return;

        var prefix = $"--cluster-{breakpoint}-";

        if (options.Wrap.HasValue)
            Add(styles, prefix + "wrap", GetWrap(options.Wrap.Value));

        Add(
            styles,
            prefix + "flex-direction",
            options.Reverse.HasValue
                ? options.Reverse.Value ? "row-reverse" : "row"
                : null);

        if (options.AlignItems.HasValue)
            Add(styles, prefix + "align-items",
                GetAlignment(options.AlignItems.Value));

        if (options.Justification.HasValue)
            Add(styles, prefix + "justify-content",
                GetJustification(options.Justification.Value));

        if (options.AlignContent.HasValue)
            Add(styles, prefix + "align-content",
                GetContentAlignment(options.AlignContent.Value));

        Add(styles, prefix + "gap", options.Gap);
        Add(styles, prefix + "row-gap", options.RowGap);
        Add(styles, prefix + "column-gap", options.ColumnGap);

        Add(styles, prefix + "width", options.Width);
        Add(styles, prefix + "height", options.Height);

        Add(styles, prefix + "min-width", options.MinWidth);
        Add(styles, prefix + "max-width", options.MaxWidth);

        Add(styles, prefix + "min-height", options.MinHeight);
        Add(styles, prefix + "max-height", options.MaxHeight);
    }

    private static string GetWrap(LayoutWrap wrap) =>
        wrap switch
        {
            LayoutWrap.NoWrap => "nowrap",
            LayoutWrap.WrapReverse => "wrap-reverse",
            _ => "wrap"
        };

    private static string GetAlignment(LayoutAlignment alignment) =>
        alignment switch
        {
            LayoutAlignment.Start => "flex-start",
            LayoutAlignment.End => "flex-end",
            LayoutAlignment.Center => "center",
            LayoutAlignment.Stretch => "stretch",
            LayoutAlignment.Baseline => "baseline",
            _ => "center"
        };

    private static string GetJustification(LayoutJustification justification) =>
        justification switch
        {
            LayoutJustification.Start => "flex-start",
            LayoutJustification.End => "flex-end",
            LayoutJustification.Center => "center",
            LayoutJustification.SpaceBetween => "space-between",
            LayoutJustification.SpaceAround => "space-around",
            LayoutJustification.SpaceEvenly => "space-evenly",
            _ => "flex-start"
        };

    private static string GetContentAlignment(LayoutContentAlignment alignment) =>
        alignment switch
        {
            LayoutContentAlignment.Start => "flex-start",
            LayoutContentAlignment.End => "flex-end",
            LayoutContentAlignment.Center => "center",
            LayoutContentAlignment.Stretch => "stretch",
            LayoutContentAlignment.SpaceBetween => "space-between",
            LayoutContentAlignment.SpaceAround => "space-around",
            LayoutContentAlignment.SpaceEvenly => "space-evenly",
            _ => "flex-start"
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