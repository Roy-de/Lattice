using System.Text.Json.Nodes;
using Lattice.SDUI.Definitions.Components;
using Lattice.Shared.DesignSystem.Components.Accordion.Models;
using Lattice.Shared.DesignSystem.Components.Buttons;
using Lattice.Shared.DesignSystem.Components.Paragraph;

namespace Lattice.Designer.Components.Explorer;

/// <summary>Temporary playground configuration, independent from screen documents.</summary>
public sealed class ComponentExplorerState
{
    public string? SelectedComponentName { get; set; }
    public Dictionary<string, JsonNode?> ParameterValues { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string?> ContentValues { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<ComponentNode>> SampleChildren { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> SampleComponentChoices { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, HashSet<string>> EditedSampleChildProperties { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> NestedSampleComponentChoices { get; } = new(StringComparer.OrdinalIgnoreCase);
    public string? SelectedSampleChildId { get; set; }
    public HashSet<string> EditedParameters { get; } = new(StringComparer.OrdinalIgnoreCase);
    public string PreviewBackground { get; set; } = "default";
    public string PreviewSize { get; set; } = "desktop";
    public string Alignment { get; set; } = "center";
    public int ZoomPercent { get; set; } = 100;
    public bool IsFullScreen { get; set; }
    public List<AccordionPreviewItem> AccordionItems { get; } = CreateDefaultAccordionItems();
    public AccordionSelectionMode AccordionSelectionMode { get; set; } = AccordionSelectionMode.Single;
    public bool AccordionAllowCollapse { get; set; } = true;
    public bool AccordionDisabled { get; set; }
    public int AccordionAnimationDuration { get; set; } = 200;

    public void ResetAccordionPreview()
    {
        AccordionItems.Clear();
        AccordionItems.AddRange(CreateDefaultAccordionItems());
        AccordionSelectionMode = AccordionSelectionMode.Single;
        AccordionAllowCollapse = true;
        AccordionDisabled = false;
        AccordionAnimationDuration = 200;
    }

    private static List<AccordionPreviewItem> CreateDefaultAccordionItems() =>
    [
        new AccordionPreviewItem
        {
            Id = "personal",
            Title = "Personal information",
            Description = "Your name, email and contact details",
            Paragraphs =
            [
                new AccordionPreviewParagraph { Text = "This section contains sample profile details and contact information for the selected account.", Size = ParagraphSize.Large },
                new AccordionPreviewParagraph { Text = "Profile details can include a name, email address, and other contact information." },
                new AccordionPreviewParagraph { Text = "Use the actions below to edit the profile or view the full details." }
            ],
            LeadingIcon = "user",
            DefaultExpanded = true,
            Actions =
            [
                new AccordionPreviewAction { Label = "Edit profile", Appearance = ButtonAppearance.Solid },
                new AccordionPreviewAction { Label = "View details", Appearance = ButtonAppearance.Outline }
            ]
        },
        new AccordionPreviewItem
        {
            Id = "security",
            Title = "Security",
            Description = "Password and authentication",
            Paragraphs =
            [
                new AccordionPreviewParagraph { Text = "Manage your password, authentication methods, and account security preferences." }
            ],
            Actions =
            [
                new AccordionPreviewAction { Label = "Change password", Appearance = ButtonAppearance.Solid },
                new AccordionPreviewAction { Label = "Security log", Appearance = ButtonAppearance.Ghost }
            ]
        },
        new AccordionPreviewItem
        {
            Id = "notifications",
            Title = "Notifications",
            Description = "Manage your notification preferences",
            Paragraphs =
            [
                new AccordionPreviewParagraph { Text = "Choose how you receive account updates, payment notifications, and important announcements." }
            ],
            Actions =
            [
                new AccordionPreviewAction { Label = "Configure", Appearance = ButtonAppearance.Solid },
                new AccordionPreviewAction { Label = "Notification history", Appearance = ButtonAppearance.Outline }
            ]
        }
    ];
}

public sealed class AccordionPreviewItem
{
    public required string Id { get; init; }
    public string Title { get; set; } = "New section";
    public string? Description { get; set; }
    public List<AccordionPreviewParagraph> Paragraphs { get; set; } = [];
    public string? LeadingIcon { get; set; }
    public bool Disabled { get; set; }
    public bool DefaultExpanded { get; set; }
    public string ChildComponentChoice { get; set; } = string.Empty;
    public List<ComponentNode> ChildComponents { get; } = [];
    public List<AccordionPreviewAction> Actions { get; set; } = [];
}

public sealed class AccordionPreviewParagraph
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Text { get; set; } = "Add paragraph content";
    public ParagraphSize Size { get; set; } = ParagraphSize.Medium;
}

public sealed class AccordionPreviewAction
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Label { get; set; } = "New action";
    public ButtonAppearance Appearance { get; set; } = ButtonAppearance.Solid;
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
}
