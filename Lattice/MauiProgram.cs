using System.Diagnostics;
using Lattice.Services;
using Lattice.Shared.Navigation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Lattice;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder.UseMauiApp<App>();
        builder.Services.AddLatticeResources();

        builder.Services.AddMauiBlazorWebView();

        // Browser registrations
        builder.Services.AddSingleton<AppShell>();

        builder.Services.AddSingleton<
            IInAppBrowserService,
            InAppBrowserService>();

        builder.Services.AddTransient<InAppBrowserPage>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        // Check service descriptors before building.
        var descriptor = builder.Services.FirstOrDefault(
            x => x.ServiceType == typeof(IInAppBrowserService));

        Debug.WriteLine(
            $"[DI] IInAppBrowserService registered: {descriptor is not null}");

        var app = builder.Build();

        // Verify actual resolution.
        try
        {
            var browserService =
                app.Services.GetRequiredService<IInAppBrowserService>();

            Debug.WriteLine(
                $"[DI] Browser service resolved: {browserService.GetType().FullName}");

            var browserPage =
                app.Services.GetRequiredService<InAppBrowserPage>();

            Debug.WriteLine(
                $"[DI] Browser page resolved: {browserPage.GetType().FullName}");

            var shell =
                app.Services.GetRequiredService<AppShell>();

            Debug.WriteLine(
                $"[DI] AppShell resolved: {shell.GetType().FullName}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[DI ERROR] {ex}");
        }

        return app;
    }
}