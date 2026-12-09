using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Avatar.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Avatar;

[LatticeComponent(
    Name = "Avatar",
    Description = "Displays a user's image or initials.",
    Category = "Data Display",
    Icon = "user-round")]
public partial class Avatar : LatticeComponentBase
{
    [Parameter, LatticeParameter("Sets the URL of the avatar image.")] public string? Src { get; set; }

    [Parameter, LatticeParameter("Provides the user's name for initials and accessible text.")] public string? Name { get; set; }

    [Parameter, LatticeParameter("Overrides the initials displayed when no image is available.")] public string? Initials { get; set; }

    [Parameter, LatticeParameter("Sets alternative text for the avatar image.")] public string? Alt { get; set; }

    [Parameter, LatticeParameter("Sets the icon shown when neither an image nor initials are available.")] public string? FallbackIcon { get; set; } = "user-round";

    [Parameter, LatticeParameter("Sets the avatar's size.")] public AvatarSize Size { get; set; } = AvatarSize.Medium;

    [Parameter, LatticeParameter("Sets the avatar's shape.")] public AvatarShape Shape { get; set; } = AvatarShape.Circle;

    [Parameter, LatticeParameter("Sets the presence status shown on the avatar.")] public AvatarStatus Status { get; set; } = AvatarStatus.None;

    [Parameter, LatticeParameter("Overrides the accessible label for the presence status.")] public string? StatusLabel { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the avatar root element.")] public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the avatar root element.")] public string? Style { get; set; }

    [Parameter, LatticeParameter("Sets the avatar's background color.")] public string? BackgroundColor { get; set; }

    [Parameter, LatticeParameter("Sets the color of avatar initials or fallback icon.")] public string? TextColor { get; set; }

    [Parameter, LatticeParameter("Renders custom content inside the avatar.")] public RenderFragment? ChildContent { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the avatar root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private bool _imageFailed;
    private string? _previousSrc;

    protected override void OnParametersSet()
    {
        if (!string.Equals(_previousSrc, Src, StringComparison.Ordinal))
        {
            _imageFailed = false;
            _previousSrc = Src;
        }
    }

    private bool HasImage =>
        !string.IsNullOrWhiteSpace(Src) && !_imageFailed;

    private bool HasInitials =>
        !string.IsNullOrWhiteSpace(ResolvedInitials);

    private string ResolvedInitials =>
        !string.IsNullOrWhiteSpace(Initials)
            ? Initials.Trim().ToUpperInvariant()
            : GetInitials(Name);

    private static string GetInitials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        var parts = name.Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return string.Concat(parts
            .Take(2)
            .Select(x => char.ToUpperInvariant(x[0])));
    }

    private string ResolvedAlt =>
        Alt ?? Name ?? string.Empty;

    private string ResolvedStatusLabel =>
        StatusLabel ?? Status switch
        {
            AvatarStatus.Online => "Online",
            AvatarStatus.Away => "Away",
            AvatarStatus.Busy => "Busy",
            AvatarStatus.Offline => "Offline",
            _ => string.Empty
        };

    private string CssClass =>
        string.Join(" ", new[]
        {
            "avatar",
            $"avatar--{Size.ToString().ToLowerInvariant()}",
            $"avatar--{Shape.ToString().ToLowerInvariant()}",
            $"avatar--{Status.ToString().ToLowerInvariant()}",
            HasImage ? "avatar--image" : null,
            HasInitials ? "avatar--initials" : null,
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string? ResolvedStyle
    {
        get
        {
            var styles = new List<string>();

            if (!string.IsNullOrWhiteSpace(BackgroundColor))
                styles.Add($"--avatar-background: {BackgroundColor}");

            if (!string.IsNullOrWhiteSpace(TextColor))
                styles.Add($"--avatar-text: {TextColor}");

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style);

            return styles.Count > 0
                ? string.Join("; ", styles)
                : null;
        }
    }
    private string ResolvedIconSize =>
        Size switch
        {
            AvatarSize.ExtraSmall => "12",
            AvatarSize.Small => "14",
            AvatarSize.Medium => "18",
            AvatarSize.Large => "22",
            AvatarSize.ExtraLarge => "28",
            _ => "18"
        };

    private void HandleImageError()
    {
        _imageFailed = true;
    }
}