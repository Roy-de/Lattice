
using System.Text.Json;
using Lattice.DesignSystem.Resource;
using Microsoft.Extensions.Logging;

namespace Lattice.DesignSystem.DesignSystem.Colors;

public sealed class ColorInitializer(
    IResourceLoader resources,
    ColorRegistry registry,
    ColorToneGenerator generator,
    ILogger<ColorInitializer>? logger = null)
{
    private readonly JsonSerializerOptions _options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        try
        {
            var files = await resources.ListAsync("Colors/", ct);

            var colorFiles = files
                .Where(f => f.EndsWith(
                    ".json",
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            logger?.LogInformation(
                "Found {Count} color token files",
                colorFiles.Count);

            foreach (var file in colorFiles)
            {
                ct.ThrowIfCancellationRequested();

                await using var stream =
                    await resources.OpenAsync(file, ct);

                var collection =
                    await JsonSerializer.DeserializeAsync<ColorThemeCollection>(
                        stream,
                        _options,
                        ct);

                if (collection is null)
                {
                    throw new InvalidOperationException(
                        $"Failed to deserialize color token file '{file}'.");
                }

                if (collection.Themes.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"Color token file '{file}' contains no themes.");
                }

                // Generate the tonal palettes and register them.
                registry.Register(collection, generator);

                logger?.LogInformation(
                    "Registered {Count} color themes from '{File}': {Themes}",
                    collection.Themes.Count,
                    file,
                    string.Join(", ", collection.Themes.Keys));
            }

            logger?.LogInformation(
                "Color initialization completed. Registered {Count} themes: {Themes}",
                registry.Themes.Count,
                string.Join(", ", registry.Themes.Keys));
        }
        catch (Exception ex)
        {
            logger?.LogError(
                ex,
                "Failed to initialize color palette system");

            throw;
        }
    }
}
