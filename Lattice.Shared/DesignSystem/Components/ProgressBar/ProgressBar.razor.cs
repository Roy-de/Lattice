using System.Globalization;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.ProgressBar.Models;

namespace Lattice.Shared.DesignSystem.Components.ProgressBar;

public partial class ProgressBar : ComponentBase
{
    [Parameter] public double Value { get; set; }

    [Parameter] public string? Label { get; set; }

    [Parameter] public string? AriaLabel { get; set; }

    [Parameter] public string? ValueText { get; set; }

    [Parameter] public bool ShowValue { get; set; }

    [Parameter] public bool Indeterminate { get; set; }

    [Parameter] public bool Animated { get; set; } = true;

    [Parameter] public bool Striped { get; set; }

    [Parameter] public bool FullWidth { get; set; } = true;

    [Parameter] public ProgressBarSize Size { get; set; }
        = ProgressBarSize.Medium;

    [Parameter] public ProgressBarVariant Variant { get; set; }
        = ProgressBarVariant.Primary;

    [Parameter] public string? Class { get; set; }

    [Parameter] public string? Style { get; set; }

    private double NormalizedValue =>
        double.IsNaN(Value) || double.IsInfinity(Value)
            ? 0
            : Math.Clamp(Value, 0, 100);

    private string FillStyle =>
        Indeterminate
            ? string.Empty
            : $"width: {NormalizedValue.ToString(CultureInfo.InvariantCulture)}%;";

    private string RootClass
    {
        get
        {
            var classes = new List<string>
            {
                "progress-bar",
                $"progress-bar--{Size.ToString().ToLowerInvariant()}",
                $"progress-bar--{Variant.ToString().ToLowerInvariant()}"
            };

            if (FullWidth)
                classes.Add("progress-bar--full-width");

            if (Indeterminate)
                classes.Add("progress-bar--indeterminate");

            if (Animated)
                classes.Add("progress-bar--animated");

            if (Striped)
                classes.Add("progress-bar--striped");

            if (!string.IsNullOrWhiteSpace(Class))
                classes.Add(Class);

            return string.Join(" ", classes);
        }
    }
}