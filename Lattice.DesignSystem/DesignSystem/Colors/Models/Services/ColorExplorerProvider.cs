using System.Text.RegularExpressions;
using Lattice.DesignSystem.DesignSystem.Colors;
using Lattice.DesignSystem.DesignSystem.Semantics;

namespace Lattice.DesignSystem.DesignSystem.Colors.Models.Services;

public sealed class ColorExplorerProvider(
    ColorRegistry colorRegistry,
    TokenRegistry tokenRegistry,
    TokenResolver tokenResolver)
{
    private static readonly Regex PrimitiveReferenceRegex = new(
        @"^(?<family>[a-z0-9-]+)\.(?<tone>\d+)$",
        RegexOptions.Compiled |
        RegexOptions.IgnoreCase |
        RegexOptions.CultureInvariant);

    public IReadOnlyList<ColorExplorerDocument> GetDocuments()
    {
        return tokenRegistry.AllDocuments
            .Select(BuildDocument)
            .ToList();
    }

    public ColorExplorerDocument GetDocument(string documentId)
    {
        return BuildDocument(tokenRegistry.RequireDocument(documentId));
    }

    public IReadOnlyList<ColorExplorerToken> GetColorTokens(
        string documentId,
        string themeName)
    {
        var document = tokenRegistry.RequireDocument(documentId);

        return document.Tokens
            .Where(token => IsColorToken(token))
            .Select(token => BuildToken(document, token, themeName))
            .ToList();
    }

    public IReadOnlyList<ColorExplorerPrimitiveFamily> GetPrimitiveFamilies(
        string themeName)
    {
        if (!colorRegistry.Themes.TryGetValue(themeName, out var theme))
            return [];

        return theme.Primitives
            .OrderBy(family => family.Key)
            .Select(family => new ColorExplorerPrimitiveFamily
            {
                Name = family.Key,

                Tones = family.Value
                    .OrderBy(tone => tone.Key)
                    .Select(tone => new ColorExplorerPrimitiveTone
                    {
                        Level = tone.Key,
                        Hex = tone.Value
                    })
                    .ToList()
            })
            .ToList();
    }

    public bool HasPrimitiveTheme(string themeName)
    {
        return colorRegistry.Themes.ContainsKey(themeName);
    }

    private ColorExplorerDocument BuildDocument(
        SemanticTokenDocument document)
    {
        var themes = document.Themes
            .Select(theme => new ColorExplorerTheme
            {
                Id = theme.Key,
                Name = theme.Value.Name,
                Mode = theme.Value.Mode,
                Description = theme.Value.Description
            })
            .ToList();

        var tokens = document.Tokens
            .Where(IsColorToken)
            .Select(token => BuildToken(
                document,
                token,
                document.Metadata.DefaultTheme))
            .ToList();

        var categories = document.Categories
            .OrderBy(category => category.Order)
            .Select(category => new ColorExplorerCategory
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                Order = category.Order,

                Tokens = tokens
                    .Where(token => string.Equals(
                        token.Category,
                        category.Id,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList()
            })
            .Where(category => category.Tokens.Count > 0)
            .ToList();

        // Tokens without a declared category must not disappear.
        var uncategorized = tokens
            .Where(token => !document.Categories.Any(category =>
                string.Equals(
                    category.Id,
                    token.Category,
                    StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (uncategorized.Count > 0)
        {
            categories.Add(new ColorExplorerCategory
            {
                Id = "__uncategorized",
                Name = "Uncategorized",
                Description = "Tokens without a matching category.",
                Order = int.MaxValue,
                Tokens = uncategorized
            });
        }

        return new ColorExplorerDocument
        {
            Id = document.Metadata.Id,
            Name = document.Metadata.Name,
            DefaultTheme = document.Metadata.DefaultTheme,
            Themes = themes,
            Categories = categories,
            Tokens = tokens
        };
    }

    private ColorExplorerToken BuildToken(
        SemanticTokenDocument document,
        Token token,
        string themeName)
    {
        var value = tokenResolver.Resolve(
            document.Metadata.Id,
            token.Id,
            themeName);

        var primitive = ParsePrimitiveReference(value);

        return new ColorExplorerToken
        {
            Id = token.Id,
            Name = token.Name,
            Description = token.Description,
            Category = token.Category,
            Type = token.Type,
            Role = token.Role,

            ResolvedValue = value,
            CssValue = primitive is null
                ? value
                : $"var(--primitive-{primitive.Value.Family}-{primitive.Value.Tone})",

            PrimitiveFamily = primitive?.Family,
            PrimitiveTone = primitive?.Tone,

            UserOverridable = token.Customization.UserOverridable,
            Policy = token.Customization.Policy
        };
    }

    private static bool IsColorToken(Token token)
    {
        return string.Equals(
            token.Type,
            "color",
            StringComparison.OrdinalIgnoreCase);
    }

    private static (string Family, int Tone)? ParsePrimitiveReference(
        string value)
    {
        var match = PrimitiveReferenceRegex.Match(value.Trim());

        if (!match.Success)
            return null;

        return (
            match.Groups["family"].Value.ToLowerInvariant(),
            int.Parse(match.Groups["tone"].Value));
    }
}