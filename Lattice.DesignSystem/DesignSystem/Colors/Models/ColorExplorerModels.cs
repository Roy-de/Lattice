namespace Lattice.DesignSystem.DesignSystem.Colors.Models;

public sealed class ColorExplorerDocument
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string DefaultTheme { get; init; } = string.Empty;

    public IReadOnlyList<ColorExplorerTheme> Themes { get; init; } = [];
    public IReadOnlyList<ColorExplorerCategory> Categories { get; init; } = [];
    public IReadOnlyList<ColorExplorerToken> Tokens { get; init; } = [];
}

public sealed class ColorExplorerTheme
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Mode { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}

public sealed class ColorExplorerCategory
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int Order { get; init; }

    public IReadOnlyList<ColorExplorerToken> Tokens { get; init; } = [];
}

public sealed class ColorExplorerToken
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;

    // Original value returned by TokenResolver.
    public string ResolvedValue { get; init; } = string.Empty;

    // CSS-compatible value for rendering.
    public string CssValue { get; init; } = string.Empty;

    public string? PrimitiveFamily { get; init; }
    public int? PrimitiveTone { get; init; }

    public bool UserOverridable { get; init; }
    public string Policy { get; init; } = string.Empty;
}

public sealed class ColorExplorerPrimitiveFamily
{
    public string Name { get; init; } = string.Empty;

    public IReadOnlyList<ColorExplorerPrimitiveTone> Tones { get; init; } = [];
}

public sealed class ColorExplorerPrimitiveTone
{
    public int Level { get; init; }
    public string Hex { get; init; } = string.Empty;
}