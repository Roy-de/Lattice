using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Paragraph;

public partial class Paragraph : ComponentBase
{
    [Parameter, EditorRequired]
    public RenderFragment ChildContent { get; set; } = default!;

    [Parameter]
    public ParagraphSize Size { get; set; } = ParagraphSize.Medium;

    [Parameter]
    public ParagraphWeight Weight { get; set; } = ParagraphWeight.Regular;

    [Parameter]
    public ParagraphSpacing Spacing { get; set; } = ParagraphSpacing.Normal;

    [Parameter]
    public TextAlign Align { get; set; } = TextAlign.Start;

    [Parameter]
    public string? Color { get; set; }

    [Parameter]
    public int? MaxLines { get; set; }

    [Parameter]
    public bool Truncate { get; set; }

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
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