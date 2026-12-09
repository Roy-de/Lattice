using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Layout.ScrollAreaLayout.Models;

namespace Lattice.Shared.DesignSystem.Layout.ScrollAreaLayout;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "ScrollArea",
    Description = "Provides a scrollable container for overflowing content.",
    Category = "Layout",
    Icon = "scroll")]
public partial class ScrollArea
{
    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Renders the scrollable content.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the axis along which content can scroll.")]
    public ScrollAreaAxis Axis { get; set; } = ScrollAreaAxis.Vertical;

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets when the scrollbar is displayed.")]
    public ScrollbarVisibility Scrollbar { get; set; } = ScrollbarVisibility.Auto;

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Enables smooth scrolling behavior.")]
    public bool SmoothScroll { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets how scroll chaining is handled at the container boundary.")]
    public string OverscrollBehavior { get; set; } = "contain";

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the scroll area width.")]
    public string Width { get; set; } = "100%";

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the scroll area height.")]
    public string? Height { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the minimum scroll area width.")]
    public string? MinWidth { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the maximum scroll area width.")]
    public string? MaxWidth { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the minimum scroll area height.")]
    public string? MinHeight { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the maximum scroll area height.")]
    public string? MaxHeight { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the scrollbar thickness.")]
    public string ScrollbarSize { get; set; } = "8px";

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the scrollbar thumb color.")]
    public string? ScrollbarThumb { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the scrollbar thumb color while hovered.")]
    public string? ScrollbarThumbHover { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the scrollbar track color.")]
    public string? ScrollbarTrack { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the scrollbar corner radius.")]
    public string ScrollbarRadius { get; set; } = "999px";

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the scroll area's keyboard tab order position.")]
    public int TabIndex { get; set; } = 0;

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets the accessible label for the scroll area.")]
    public string? AriaLabel { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive scroll area options for small screens.")]
    public ScrollAreaResponsiveOptions? Small { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive scroll area options for medium screens.")]
    public ScrollAreaResponsiveOptions? Medium { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive scroll area options for large screens.")]
    public ScrollAreaResponsiveOptions? Large { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive scroll area options for extra-large screens.")]
    public ScrollAreaResponsiveOptions? ExtraLarge { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets responsive scroll area options for extra-extra-large screens.")]
    public ScrollAreaResponsiveOptions? ExtraExtraLarge { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Adds CSS classes to the scroll area.")]
    public string? Class { get; set; }

    [Parameter, Lattice.SDUI.Registry.LatticeParameter("Sets inline CSS styles on the scroll area.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [Lattice.SDUI.Registry.LatticeParameter("Passes unmatched attributes to the scroll area root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        $"lattice-scroll-area" +
        (Scrollbar == ScrollbarVisibility.Hidden
            ? " lattice-scroll-area-hide-scrollbar"
            : "") +
        (string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}");

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            AddAxis(styles, "", Axis);

            Add(styles, "--scroll-area-width", Width);
            Add(styles, "--scroll-area-height", Height);

            Add(styles, "--scroll-area-min-width", MinWidth);
            Add(styles, "--scroll-area-max-width", MaxWidth);

            Add(styles, "--scroll-area-min-height", MinHeight);
            Add(styles, "--scroll-area-max-height", MaxHeight);

            Add(styles, "--scroll-area-scrollbar-size", ScrollbarSize);
            Add(styles, "--scroll-area-scrollbar-thumb", ScrollbarThumb);
            Add(styles, "--scroll-area-scrollbar-thumb-hover", ScrollbarThumbHover);
            Add(styles, "--scroll-area-scrollbar-track", ScrollbarTrack);
            Add(styles, "--scroll-area-scrollbar-radius", ScrollbarRadius);

            Add(
                styles,
                "--scroll-area-scroll-behavior",
                SmoothScroll ? "smooth" : "auto");

            Add(
                styles,
                "--scroll-area-overscroll",
                OverscrollBehavior);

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
        ScrollAreaResponsiveOptions? options)
    {
        if (options is null)
            return;

        var prefix = $"--scroll-area-{breakpoint}-";

        if (options.Axis.HasValue)
            AddAxis(styles, $"{breakpoint}-", options.Axis.Value);

        Add(styles, prefix + "width", options.Width);
        Add(styles, prefix + "height", options.Height);

        Add(styles, prefix + "min-width", options.MinWidth);
        Add(styles, prefix + "max-width", options.MaxWidth);

        Add(styles, prefix + "min-height", options.MinHeight);
        Add(styles, prefix + "max-height", options.MaxHeight);
    }

    private void AddAxis(
        ICollection<string> styles,
        string prefix,
        ScrollAreaAxis axis)
    {
        var overflow = Scrollbar switch
        {
            ScrollbarVisibility.Always => "scroll",
            ScrollbarVisibility.Hidden => "auto",
            _ => "auto"
        };

        var hidden = "hidden";

        switch (axis)
        {
            case ScrollAreaAxis.Horizontal:
                Add(styles, $"--scroll-area-{prefix}overflow-x", overflow);
                Add(styles, $"--scroll-area-{prefix}overflow-y", hidden);
                break;

            case ScrollAreaAxis.Both:
                Add(styles, $"--scroll-area-{prefix}overflow-x", overflow);
                Add(styles, $"--scroll-area-{prefix}overflow-y", overflow);
                break;

            default:
                Add(styles, $"--scroll-area-{prefix}overflow-x", hidden);
                Add(styles, $"--scroll-area-{prefix}overflow-y", overflow);
                break;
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