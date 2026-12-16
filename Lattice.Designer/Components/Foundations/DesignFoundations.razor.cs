using Lattice.DesignSystem.DesignSystem.Colors.Models;
using Lattice.DesignSystem.DesignSystem.Colors.Models.Services;
using Lattice.DesignSystem.DesignSystem.Semantics;
using Lattice.DesignSystem.DesignSystem.Typography;
using Lattice.DesignSystem.DesignSystem.Typography.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Designer.Components.Foundations;

public partial class DesignFoundations
{
    [Inject] public ColorExplorerProvider ColorExplorer { get; set; } = default!;
    [Inject] public FontInitializer FontInitializer { get; set; } = default!;
    [Inject] public TokenRegistry TokenRegistry { get; set; } = default!;
    [Inject] public TokenResolver TokenResolver { get; set; } = default!;

    private IReadOnlyList<ColorExplorerDocument> _documents = [];
    private ColorExplorerDocument? _selectedDocument;
    private IReadOnlyList<ColorExplorerToken> _colorTokens = [];
    private IReadOnlyList<ColorExplorerPrimitiveFamily> _primitiveFamilies = [];
    private IReadOnlyList<TypographyToken> _typographyTokens = [];
    private FontTheme? _fontTheme;
    private string _selectedDocumentId = string.Empty;
    private string _selectedTheme = string.Empty;
    private string _selectedFontThemeName = string.Empty;
    private string _search = string.Empty;

    private IReadOnlyList<ColorExplorerToken> FilteredColorTokens => _colorTokens
        .Where(token => string.IsNullOrWhiteSpace(_search) ||
                        token.Name.Contains(_search, StringComparison.OrdinalIgnoreCase) ||
                        token.Id.Contains(_search, StringComparison.OrdinalIgnoreCase) ||
                        token.Role.Contains(_search, StringComparison.OrdinalIgnoreCase) ||
                        token.Description.Contains(_search, StringComparison.OrdinalIgnoreCase))
        .ToArray();

    protected override void OnInitialized()
    {
        _documents = ColorExplorer.GetDocuments();
        _selectedFontThemeName = FontInitializer.Themes.Keys.OrderBy(name => name).FirstOrDefault() ?? string.Empty;
        SelectFontTheme(_selectedFontThemeName);

        if (_documents.Count > 0)
            LoadDocument(_documents[0].Id);
    }

    private void SelectDocument(ChangeEventArgs args) => LoadDocument(args.Value?.ToString() ?? string.Empty);

    private void LoadDocument(string documentId)
    {
        var document = _documents.FirstOrDefault(item =>
            string.Equals(item.Id, documentId, StringComparison.OrdinalIgnoreCase));
        if (document is null)
            return;

        _selectedDocumentId = document.Id;
        _selectedDocument = ColorExplorer.GetDocument(document.Id);
        _selectedTheme = _selectedDocument.DefaultTheme;
        LoadColorTheme();
        LoadTypographyTokens();
    }

    private void SelectColorTheme(ChangeEventArgs args)
    {
        var selected = args.Value?.ToString();
        if (_selectedDocument is null || selected is null ||
            !_selectedDocument.Themes.Any(theme => string.Equals(theme.Id, selected, StringComparison.OrdinalIgnoreCase)))
            return;

        _selectedTheme = selected;
        LoadColorTheme();
        LoadTypographyTokens();
    }

    private void LoadColorTheme()
    {
        if (_selectedDocument is null || string.IsNullOrWhiteSpace(_selectedTheme))
            return;

        _colorTokens = ColorExplorer.GetColorTokens(_selectedDocument.Id, _selectedTheme);
        _primitiveFamilies = ColorExplorer.GetPrimitiveFamilies(_selectedTheme);
    }

    private void SelectFontTheme(ChangeEventArgs args) => SelectFontTheme(args.Value?.ToString() ?? string.Empty);

    private void SelectFontTheme(string themeName)
    {
        if (!FontInitializer.Themes.TryGetValue(themeName, out var theme))
            return;

        _selectedFontThemeName = themeName;
        _fontTheme = theme;
    }

    private void LoadTypographyTokens()
    {
        if (_selectedDocument is null || !_selectedDocument.Themes.Any(theme =>
                string.Equals(theme.Id, _selectedTheme, StringComparison.OrdinalIgnoreCase)))
        {
            _typographyTokens = [];
            return;
        }

        if (TokenRegistry.GetDocument(_selectedDocument.Id) is not { } document)
        {
            _typographyTokens = [];
            return;
        }

        var categories = document.Categories.ToDictionary(category => category.Id, category => category.Name, StringComparer.OrdinalIgnoreCase);
        _typographyTokens = document.Tokens
            .Where(token => string.Equals(token.Type, "typography-style", StringComparison.OrdinalIgnoreCase))
            .Select(token => new TypographyToken(
                token,
                categories.GetValueOrDefault(token.Category, Humanize(token.Category)),
                TokenResolver.Resolve(_selectedDocument.Id, token.Id, _selectedTheme)))
            .OrderBy(item => item.Category, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Token.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string Humanize(string value) => string.Join(' ', value
        .Replace('.', ' ')
        .Replace('-', ' ')
        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));

    private void UpdateSearch(ChangeEventArgs args) => _search = args.Value?.ToString() ?? string.Empty;

    private sealed record TypographyToken(
        Lattice.DesignSystem.DesignSystem.Semantics.Token Token,
        string Category,
        string Reference);

    private sealed class SizeComparer : IComparer<string>
    {
        public static SizeComparer Instance { get; } = new();

        public int Compare(string? left, string? right)
        {
            static double Number(string? value)
            {
                if (string.IsNullOrWhiteSpace(value))
                    return 0;
                var number = new string(value.TakeWhile(character => char.IsDigit(character) || character == '.').ToArray());
                return double.TryParse(number, System.Globalization.CultureInfo.InvariantCulture, out var result) ? result : 0;
            }

            return Number(left).CompareTo(Number(right));
        }
    }
}
