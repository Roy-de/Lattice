using Lattice.Shared.DesignSystem.Components.Avatar.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Avatar;

public partial class Avatar : ComponentBase
{
    [Parameter] public string? Src { get; set; }

    [Parameter] public string? Name { get; set; }

    [Parameter] public string? Initials { get; set; }

    [Parameter] public string? Alt { get; set; }

    [Parameter] public string? FallbackIcon { get; set; } = "user-round";

    [Parameter] public AvatarSize Size { get; set; } = AvatarSize.Medium;

    [Parameter] public AvatarShape Shape { get; set; } = AvatarShape.Circle;

    [Parameter] public AvatarStatus Status { get; set; } = AvatarStatus.None;

    [Parameter] public string? StatusLabel { get; set; }

    [Parameter] public string? Class { get; set; }

    [Parameter] public string? Style { get; set; }

    [Parameter] public string? BackgroundColor { get; set; }

    [Parameter] public string? TextColor { get; set; }

    [Parameter] public RenderFragment? ChildContent { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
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