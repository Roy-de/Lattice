using System.Globalization;
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Avatar.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Avatar;

[LatticeComponent(
    Name = "Avatar",
    Description = "Displays a user's image, initials or fallback icon with optional presence and profile completion indicators.",
    Category = "Data Display",
    Icon = "user-round")]
public partial class Avatar : LatticeComponentBase
{
    [Parameter, LatticeParameter("Sets the URL of the avatar image.")]
    public string? Src { get; set; }

    [Parameter, LatticeParameter("Provides the user's name for initials and accessible text.")]
    public string? Name { get; set; }

    [Parameter, LatticeParameter("Overrides the initials displayed when no image is available.")]
    public string? Initials { get; set; }

    [Parameter, LatticeParameter("Sets alternative text for the avatar image.")]
    public string? Alt { get; set; }

    [Parameter, LatticeParameter("Sets the icon shown when neither an image nor initials are available.")]
    public string? FallbackIcon { get; set; } = "user-round";

    [Parameter, LatticeParameter("Sets the avatar size.")]
    public AvatarSize Size { get; set; } = AvatarSize.Medium;

    [Parameter, LatticeParameter("Sets the avatar shape.")]
    public AvatarShape Shape { get; set; } = AvatarShape.Circle;

    [Parameter, LatticeParameter("Sets the fallback background and foreground color variant.")]
    public AvatarVariant Variant { get; set; } = AvatarVariant.Neutral;

    [Parameter, LatticeParameter("Sets the presence status.")]
    public AvatarStatus Status { get; set; } = AvatarStatus.None;

    [Parameter, LatticeParameter("Overrides the accessible presence status label.")]
    public string? StatusLabel { get; set; }

    [Parameter, LatticeParameter("Enables or disables the profile completion ring.")]
    public bool ShowCompletion { get; set; }

    [Parameter, LatticeParameter("Sets profile completion from 0 to 100.")]
    public double Completion { get; set; }

    [Parameter, LatticeParameter("Sets the completion ring color.")]
    public AvatarCompletionTone CompletionTone { get; set; } =
        AvatarCompletionTone.Success;

    [Parameter, LatticeParameter("Enables CSS animation when completion changes.")]
    public bool AnimateCompletion { get; set; } = true;

    [Parameter, LatticeParameter("Sets the completion ring animation duration in milliseconds.")]
    public int CompletionAnimationDuration { get; set; } = 1600;

    [Parameter, LatticeParameter("Sets the completion ring thickness.")]
    public double CompletionThickness { get; set; } = 3;

    [Parameter, LatticeParameter("Sets the spacing between the avatar and completion ring.")]
    public double CompletionGap { get; set; } = 5;

    [Parameter, LatticeParameter("Adds a border around the avatar.")]
    public bool Bordered { get; set; }

    [Parameter, LatticeParameter("Sets the avatar background color.")]
    public string? BackgroundColor { get; set; }

    [Parameter, LatticeParameter("Sets the initials or fallback icon color.")]
    public string? TextColor { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the avatar root.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the avatar root.")]
    public string? Style { get; set; }

    [Parameter, LatticeParameter("Renders custom content inside the avatar.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched HTML attributes to the avatar root.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private bool _imageFailed;
    private string? _previousSrc;
    
    [Parameter]
    [LatticeParameter("Enables image preview on click")]
    public bool EnableImagePreview { get; set; } = true;

    private bool _isPreviewOpen;
    private bool _isPreviewClosing;

    private async Task OpenPreview()
    {
        _isPreviewClosing = false;
        _isPreviewOpen = true;
    }

    private async Task ClosePreview()
    {
        if (!_isPreviewOpen || _isPreviewClosing)
            return;

        _isPreviewClosing = true;

        await Task.Delay(220);

        _isPreviewOpen = false;
        _isPreviewClosing = false;
    }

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

        return string.Concat(
            parts.Take(2).Select(part =>
                char.ToUpperInvariant(part[0])));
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

    private string AccessibleLabel
    {
        get
        {
            var name = !string.IsNullOrWhiteSpace(Name)
                ? Name
                : "User avatar";

            return Status == AvatarStatus.None
                ? name
                : $"{name}, {ResolvedStatusLabel}";
        }
    }

    private double ResolvedCompletion =>
        Math.Clamp(Completion, 0, 100);

    private string CompletionStyle =>
        $"--avatar-completion-value: {ResolvedCompletion.ToString(CultureInfo.InvariantCulture)};";

    private string CssClass =>
        string.Join(" ", new[]
        {
            "avatar",
            $"avatar--{Size.ToString().ToLowerInvariant()}",
            $"avatar--{Shape.ToString().ToLowerInvariant()}",
            $"avatar--{Variant.ToString().ToLowerInvariant()}",
            $"avatar--{Status.ToString().ToLowerInvariant()}",

            ShowCompletion ? "avatar--completion" : null,
            ShowCompletion && AnimateCompletion ? "avatar--completion-animated" : null,

            Bordered ? "avatar--bordered" : null,
            HasImage ? "avatar--image" : null,
            HasInitials ? "avatar--initials" : null,

            ShowCompletion
                ? $"avatar--completion-{CompletionTone.ToString().ToLowerInvariant()}"
                : null,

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

            if (ShowCompletion)
            {
                styles.Add(
                    $"--avatar-ring-width: {CompletionThickness.ToString(CultureInfo.InvariantCulture)}px");

                styles.Add(
                    $"--avatar-ring-gap: {CompletionGap.ToString(CultureInfo.InvariantCulture)}px");

                styles.Add(
                    $"--avatar-ring-duration: {Math.Max(0, CompletionAnimationDuration)}ms");
            }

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
            AvatarSize.ExtraExtraLarge => "34",
            _ => "18"
        };

    private void HandleImageError()
    {
        _imageFailed = true;
    }
}