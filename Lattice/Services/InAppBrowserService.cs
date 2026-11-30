using System.Diagnostics;
using Lattice.Shared.Navigation;

namespace Lattice.Services;

public class InAppBrowserService : IInAppBrowserService
{
    public async Task OpenAsync(string url)
    {
        Debug.WriteLine("[Browser] OpenAsync called");
        Debug.WriteLine($"[Browser] URL: {url}");

        try
        {
            var shell = Shell.Current;

            Debug.WriteLine(
                $"[Browser] Shell.Current: {shell?.GetType().FullName ?? "NULL"}");

            if (shell is null)
                throw new InvalidOperationException("Shell.Current is null.");

            await shell.GoToAsync(
                $"inappbrowser?url={Uri.EscapeDataString(url)}");

            Debug.WriteLine("[Browser] Navigation completed");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Browser ERROR] {ex}");
            throw;
        }
    }
}