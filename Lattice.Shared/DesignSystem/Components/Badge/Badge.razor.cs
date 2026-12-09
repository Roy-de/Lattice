using System.Text.RegularExpressions;
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Badge.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Badge;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Badge",
    Description = "Displays a compact status, label, or count.",
    Category = "Data Display",
    Icon = "badge")]
public partial class Badge : LatticeComponentBase
{
    [Parameter, LatticeParameter("Renders the badge's content.")] public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the badge root element's id.")] public string? Id { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the badge root element.")] public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the badge root element.")] public string? Style { get; set; }

    [Parameter, LatticeParameter("Sets the badge's title attribute.")] public string? Title { get; set; }

    [Parameter, LatticeParameter("Sets an accessible label for the badge.")] public string? AccessibleLabel { get; set; }

    [Parameter, LatticeParameter("Sets the badge's visual appearance.")] public BadgeAppearance Appearance { get; set; } = BadgeAppearance.Default;
    
    [Parameter, LatticeParameter("Sets whether the badge uses a solid or ghost style.")] public BadgeType Type { get; set; } = BadgeType.Ghost;

    [Parameter, LatticeParameter("Sets the badge's size.")] public BadgeSize Size { get; set; } = BadgeSize.Medium;

    [Parameter, LatticeParameter("Sets the badge's shape.")] public BadgeShape Shape { get; set; } = BadgeShape.Rounded;

    [Parameter, LatticeParameter("Sets a custom badge background color.")] public string? BackgroundColor { get; set; }

    [Parameter, LatticeParameter("Sets a custom badge text color.")] public string? TextColor { get; set; }

    [Parameter, LatticeParameter("Determines whether a status dot is displayed.")] public bool ShowDot { get; set; }
    
    [Parameter, LatticeParameter("Sets the icon displayed before the badge content.")] public string? LeadingIcon { get; set; }

    [Parameter, LatticeParameter("Sets the icon displayed after the badge content.")] public string? TrailingIcon { get; set; }

    [Parameter, LatticeParameter("Sets a custom color for the status dot.")] public string? DotColor { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the badge root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private static readonly Regex HexColorPattern = new(
        @"^#(?:[0-9a-fA-F]{3,4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$",
        RegexOptions.Compiled);

    private static readonly Regex OklchColorPattern = new(
        @"^oklch\(\s*(?:none|[-+]?(?:\d+(?:\.\d*)?|\.\d+)%?)\s+(?:none|[-+]?(?:\d+(?:\.\d*)?|\.\d+)%?)\s+(?:none|[-+]?(?:\d+(?:\.\d*)?|\.\d+)(?:deg|rad|turn)?)\s*(?:/\s*(?:none|[-+]?(?:\d+(?:\.\d*)?|\.\d+)%?))?\s*\)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private string CssClass =>
        string.Join(" ", new[]
        {
            "badge",
            $"badge--{Type.ToString().ToLowerInvariant()}",
            $"badge--{Appearance.ToString().ToLowerInvariant()}",
            $"badge--{Size.ToString().ToLowerInvariant()}",
            $"badge--{Shape.ToString().ToLowerInvariant()}",
            HasCustomColors ? "badge--custom" : null,
            ShowDot ? "badge--with-dot" : null,
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));
    private bool HasCustomColors =>
        IsValidColor(BackgroundColor) || IsValidColor(TextColor);
    
    private string ResolvedIconSize =>
        Size switch
        {
            BadgeSize.Small => "12",
            BadgeSize.Medium => "14",
            BadgeSize.Large => "16",
            _ => "14"
        };

    private string? ResolvedStyle
    {
        get
        {
            var styles = new List<string>();

            if (IsValidColor(BackgroundColor))
            {
                styles.Add(Type == BadgeType.Solid
                    ? $"--badge-solid-background: {BackgroundColor}"
                    : $"--badge-ghost-background: {BackgroundColor}");
            }

            if (IsValidColor(TextColor))
            {
                styles.Add(Type == BadgeType.Solid
                    ? $"--badge-solid-text: {TextColor}"
                    : $"--badge-ghost-text: {TextColor}");
            }

            if (IsValidColor(DotColor))
                styles.Add($"--badge-dot: {DotColor}");

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style);

            return styles.Count > 0
                ? string.Join("; ", styles)
                : null;
        }
    }

    private static bool IsValidColor(string? color)
    {
        if (string.IsNullOrWhiteSpace(color))
            return false;

        color = color.Trim();

        return HexColorPattern.IsMatch(color)
            || OklchColorPattern.IsMatch(color);
    }
}