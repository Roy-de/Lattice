using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Paragraph;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Paragraph",
    Description = "Renders paragraph text using design-system typography.",
    Category = "Typography",
    Icon = "pilcrow")]
public partial class Paragraph : LatticeComponentBase
{
    [Parameter, LatticeParameter("Sets the paragraph text content.")]
    public string? Value { get; set; }

    [Parameter, LatticeParameter("Renders custom Blazor content inside the paragraph.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the paragraph's text size.")]
    public ParagraphSize Size { get; set; } = ParagraphSize.Medium;

    [Parameter, LatticeParameter("Sets the paragraph's font weight.")]
    public ParagraphWeight Weight { get; set; } = ParagraphWeight.Regular;

    [Parameter, LatticeParameter("Sets the vertical spacing around the paragraph.")]
    public ParagraphSpacing Spacing { get; set; } = ParagraphSpacing.Normal;

    [Parameter, LatticeParameter("Sets the paragraph text alignment.")]
    public TextAlign Align { get; set; } = TextAlign.Start;

    [Parameter, LatticeParameter("Sets the paragraph text color.")]
    public string? Color { get; set; }

    [Parameter, LatticeParameter("Limits the paragraph to the specified number of lines.")]
    public int? MaxLines { get; set; }

    [Parameter, LatticeParameter("Truncates paragraph content when it overflows its container.")]
    public bool Truncate { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the paragraph.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the paragraph.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the paragraph root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootClass
    {
        get
        {
            var classes = new List<string>
            {
                "paragraph",
                $"paragraph--{Size.ToString().ToLowerInvariant()}",
                $"paragraph--{Weight.ToString().ToLowerInvariant()}",
                $"paragraph--spacing-{Spacing.ToString().ToLowerInvariant()}",
                $"paragraph--align-{Align.ToString().ToLowerInvariant()}"
            };

            if (Truncate || MaxLines.HasValue)
                classes.Add("paragraph--clamped");

            if (!string.IsNullOrWhiteSpace(Class))
                classes.Add(Class);

            return string.Join(" ", classes);
        }
    }
    
    private string RootStyle =>
        $"{Style};" +
        (MaxLines.HasValue
            ? $"--paragraph-max-lines: {MaxLines.Value};"
            : "");
}