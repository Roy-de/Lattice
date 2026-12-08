using Lattice.Shared.DesignSystem.Layout.CenterLayout.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Layout.CenterLayout;

public partial class Center
{
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // Alignment
    [Parameter]
    public CenterHorizontalAlignment HorizontalAlignment { get; set; }
        = CenterHorizontalAlignment.Center;

    [Parameter]
    public CenterVerticalAlignment VerticalAlignment { get; set; }
        = CenterVerticalAlignment.Center;

    // Dimensions
    [Parameter] public string? Width { get; set; } = "100%";
    [Parameter] public string? Height { get; set; }
    [Parameter] public string? MinWidth { get; set; }
    [Parameter] public string? MaxWidth { get; set; }
    [Parameter] public string? MinHeight { get; set; }
    [Parameter] public string? MaxHeight { get; set; }

    // Responsive behavior
    [Parameter] public CenterResponsiveOptions? Small { get; set; }
    [Parameter] public CenterResponsiveOptions? Medium { get; set; }
    [Parameter] public CenterResponsiveOptions? Large { get; set; }
    [Parameter] public CenterResponsiveOptions? ExtraLarge { get; set; }
    [Parameter] public CenterResponsiveOptions? ExtraExtraLarge { get; set; }

    // Presentation
    [Parameter] public string? Class { get; set; }
    [Parameter] public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass =>
        "lattice-center" +
        (string.IsNullOrWhiteSpace(Class) ? "" : $" {Class}");

    private string ComputedStyle
    {
        get
        {
            var styles = new List<string>();

            Add(styles, "--center-horizontal", ToJustifyContent(HorizontalAlignment));
            Add(styles, "--center-vertical", ToAlignItems(VerticalAlignment));

            Add(styles, "--center-width", Width);
            Add(styles, "--center-height", Height);
            Add(styles, "--center-min-width", MinWidth);
            Add(styles, "--center-max-width", MaxWidth);
            Add(styles, "--center-min-height", MinHeight);
            Add(styles, "--center-max-height", MaxHeight);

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

    private static string ToJustifyContent(CenterHorizontalAlignment alignment)
        => alignment switch
        {
            CenterHorizontalAlignment.Start => "flex-start",
            CenterHorizontalAlignment.Center => "center",
            CenterHorizontalAlignment.End => "flex-end",
            CenterHorizontalAlignment.Stretch => "stretch",
            _ => "center"
        };

    private static string ToAlignItems(CenterVerticalAlignment alignment)
        => alignment switch
        {
            CenterVerticalAlignment.Start => "flex-start",
            CenterVerticalAlignment.Center => "center",
            CenterVerticalAlignment.End => "flex-end",
            CenterVerticalAlignment.Stretch => "stretch",
            _ => "center"
        };

    private static void AddResponsive(
        ICollection<string> styles,
        string breakpoint,
        CenterResponsiveOptions? options)
    {
        if (options is null)
            return;

        var prefix = $"--center-{breakpoint}-";

        if (options.HorizontalAlignment.HasValue)
            Add(styles, prefix + "horizontal",
                ToJustifyContent(options.HorizontalAlignment.Value));

        if (options.VerticalAlignment.HasValue)
            Add(styles, prefix + "vertical",
                ToAlignItems(options.VerticalAlignment.Value));

        Add(styles, prefix + "width", options.Width);
        Add(styles, prefix + "height", options.Height);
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