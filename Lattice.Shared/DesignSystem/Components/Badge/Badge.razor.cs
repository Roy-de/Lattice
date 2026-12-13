using System.Text.RegularExpressions;
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Badge.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Badge;

[LatticeComponent(
    Name = "Badge",
    Description = "Displays a compact status, label, or count.",
    Category = "Data Display",
    Icon = "badge")]
public partial class Badge : LatticeComponentBase
{
    private const int DismissAnimationDuration = 300;

    private static readonly Regex HexColorPattern = new(
        @"^#(?:[0-9a-fA-F]{3,4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$",
        RegexOptions.Compiled);

    private static readonly Regex OklchColorPattern = new(
        @"^oklch\(\s*(?:none|[-+]?(?:\d+(?:\.\d*)?|\.\d+)%?)\s+(?:none|[-+]?(?:\d+(?:\.\d*)?|\.\d+)%?)\s+(?:none|[-+]?(?:\d+(?:\.\d*)?|\.\d+)(?:deg|rad|turn)?)\s*(?:/\s*(?:none|[-+]?(?:\d+(?:\.\d*)?|\.\d+)%?))?\s*\)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private bool _isDismissing;
    private bool _isDismissed;

    // Content

    [Parameter, LatticeParameter("Sets the text displayed inside the badge.")]
    public string? Label { get; set; }

    [Parameter, LatticeParameter("Sets an optional numeric count displayed in the badge.")]
    public int? Count { get; set; }

    [Parameter, LatticeParameter("Sets the maximum count displayed before overflow notation is used.")]
    public int CountMax { get; set; } = 99;

    [Parameter, LatticeParameter("Sets the icon displayed before the badge label.")]
    public string? LeadingIcon { get; set; }

    [Parameter, LatticeParameter("Sets the icon displayed after the badge label.")]
    public string? TrailingIcon { get; set; }

    [Parameter, LatticeParameter("Determines whether a status dot is displayed.")]
    public bool ShowDot { get; set; }

    // Element attributes

    [Parameter, LatticeParameter("Sets the badge root element's id.")]
    public string? Id { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the badge root element.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the badge root element.")]
    public string? Style { get; set; }

    [Parameter, LatticeParameter("Sets the badge's title attribute.")]
    public string? Title { get; set; }

    [Parameter, LatticeParameter("Sets an accessible label for the badge.")]
    public string? AccessibleLabel { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the badge root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    // Appearance

    [Parameter, LatticeParameter("Sets the badge's semantic color appearance.")]
    public BadgeAppearance Appearance { get; set; } = BadgeAppearance.Default;

    [Parameter, LatticeParameter("Sets the badge's visual type.")]
    public BadgeType Type { get; set; } = BadgeType.Ghost;

    [Parameter, LatticeParameter("Sets the badge's size.")]
    public BadgeSize Size { get; set; } = BadgeSize.Medium;

    [Parameter, LatticeParameter("Sets the badge's shape.")]
    public BadgeShape Shape { get; set; } = BadgeShape.Rounded;

    // Custom colors

    [Parameter, LatticeParameter("Sets a custom badge background color.")]
    public string? BackgroundColor { get; set; }

    [Parameter, LatticeParameter("Sets a custom badge text color.")]
    public string? TextColor { get; set; }

    [Parameter, LatticeParameter("Sets a custom color for the status dot.")]
    public string? DotColor { get; set; }

    // Dismissal

    [Parameter, LatticeParameter("Determines whether the badge displays a dismiss button.")]
    public bool Dismissible { get; set; }

    [Parameter, LatticeParameter("Sets the accessible label for the dismiss button.")]
    public string DismissLabel { get; set; } = "Dismiss badge";

    [Parameter, LatticeParameter("Invoked after the badge has completed its dismissal animation.")]
    public EventCallback OnDismiss { get; set; }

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
            Dismissible ? "badge--dismissible" : null,
            _isDismissing ? "badge--dismissing" : null,
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string ResolvedAccessibleLabel =>
        !string.IsNullOrWhiteSpace(AccessibleLabel)
            ? AccessibleLabel
            : Label ?? "Badge";

    private string ResolvedIconSize =>
        Size switch
        {
            BadgeSize.Small => "12",
            BadgeSize.Medium => "14",
            BadgeSize.Large => "16",
            _ => "14"
        };

    private bool HasCustomColors =>
        IsValidColor(BackgroundColor) ||
        IsValidColor(TextColor);

    private string? ResolvedStyle
    {
        get
        {
            var styles = new List<string>();

            if (IsValidColor(BackgroundColor))
                styles.Add($"--badge-background: {BackgroundColor!.Trim()}");

            if (IsValidColor(TextColor))
                styles.Add($"--badge-text: {TextColor!.Trim()}");

            if (IsValidColor(DotColor))
                styles.Add($"--badge-dot: {DotColor!.Trim()}");

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style);

            return styles.Count > 0
                ? string.Join("; ", styles)
                : null;
        }
    }

    private async Task DismissAsync()
    {
        if (_isDismissing || _isDismissed)
            return;

        _isDismissing = true;

        // Render the dismissal class so CSS can play the exit animation.
        await InvokeAsync(StateHasChanged);

        // This delay only coordinates DOM removal with the CSS animation.
        await Task.Delay(DismissAnimationDuration);

        _isDismissed = true;

        await InvokeAsync(StateHasChanged);

        await OnDismiss.InvokeAsync();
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