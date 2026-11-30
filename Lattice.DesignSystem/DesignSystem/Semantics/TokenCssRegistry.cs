namespace Lattice.DesignSystem.DesignSystem.Semantics;

using Microsoft.JSInterop;

public sealed class TokenCssRegistry(IJSRuntime js)
{
    private const string StyleId = "lattice-semantic-tokens";

    public ValueTask ApplyAsync(string css)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(css);

        return js.InvokeVoidAsync(
            "lattice.styles.set",
            StyleId,
            css);
    }
}