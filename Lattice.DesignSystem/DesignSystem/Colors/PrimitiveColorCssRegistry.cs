namespace Lattice.DesignSystem.DesignSystem.Colors;

using Microsoft.JSInterop;

public sealed class PrimitiveColorCssRegistry(IJSRuntime js)
{
    private const string StyleId = "lattice-primitive-colors";

    public ValueTask ApplyAsync(string css)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(css);

        return js.InvokeVoidAsync(
            "lattice.styles.set",
            StyleId,
            css);
    }
}