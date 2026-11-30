namespace Lattice.DesignSystem.DesignSystem.Colors;

public sealed class ColorRegistry
{
    private readonly Dictionary<string, ColorThemeDefinition> _definitions =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, GeneratedColorTheme> _generated = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, ColorThemeDefinition> Definitions =>
        _definitions;

    public IReadOnlyDictionary<string, GeneratedColorTheme> Themes =>
        _generated;

    public void Register(
        ColorThemeCollection collection,
        ColorToneGenerator generator)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(generator);

        foreach (var (key, definition) in collection.Themes)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);

            if (_generated.ContainsKey(key))
            {
                Console.WriteLine($"Color theme '{key}' is already registered.");
            }

            var generated = generator.Generate(definition);

            _definitions.Add(key, definition);
            _generated.Add(key, generated);
        }
    }

    public GeneratedColorTheme GetTheme(string key)
    {
        if (!_generated.TryGetValue(key, out var theme))
        {
            throw new KeyNotFoundException(
                $"Color theme '{key}' was not found.");
        }

        return theme;
    }
}