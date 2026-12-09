using System.Globalization;
using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.ProgressBar.Models;

namespace Lattice.Shared.DesignSystem.Components.ProgressBar;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "ProgressBar",
    Description = "Communicates the progress of a task or process.",
    Category = "Feedback",
    Icon = "chart-no-axes-column-increasing")]
public partial class ProgressBar : LatticeComponentBase
{
    [Parameter, LatticeParameter("Sets the progress value as a percentage.")] public double Value { get; set; }

    [Parameter, LatticeParameter("Sets the visible progress label.")] public string? Label { get; set; }

    [Parameter, LatticeParameter("Sets the accessible label for the progress bar.")] public string? AriaLabel { get; set; }

    [Parameter, LatticeParameter("Provides a human-readable description of the current progress value.")] public string? ValueText { get; set; }

    [Parameter, LatticeParameter("Determines whether the numeric progress value is displayed.")] public bool ShowValue { get; set; }

    [Parameter, LatticeParameter("Displays progress without a defined completion value.")] public bool Indeterminate { get; set; }

    [Parameter, LatticeParameter("Animates progress changes and the progress indicator.")] public bool Animated { get; set; } = true;

    [Parameter, LatticeParameter("Displays a striped progress indicator.")] public bool Striped { get; set; }

    [Parameter, LatticeParameter("Makes the progress bar fill its available width.")] public bool FullWidth { get; set; } = true;

    [Parameter, LatticeParameter("Sets the progress bar's size.")] public ProgressBarSize Size { get; set; }
        = ProgressBarSize.Medium;

    [Parameter, LatticeParameter("Sets the progress bar's visual variant.")] public ProgressBarVariant Variant { get; set; }
        = ProgressBarVariant.Primary;

    [Parameter, LatticeParameter("Adds CSS classes to the progress bar.")] public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the progress bar.")] public string? Style { get; set; }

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