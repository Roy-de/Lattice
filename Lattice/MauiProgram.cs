using System.Diagnostics;
using System.Text.Json.Nodes;
using Lattice.Designer.Services;
using Lattice.SDUI.Definitions;
using Lattice.SDUI.Definitions.Actions;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Service;
using Lattice.SDUI.Validation;
using Lattice.Services;
using Lattice.Shared.Navigation;
using Lattice.Shared.Services;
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
        
        builder.Services.AddLatticeSDUI();
        builder.Services.AddLatticeSduiBlazor();
        builder.Services.AddLatticeDesigner();
        builder.Services.AddSingleton<ISduiActionHandler, ShowMessageActionHandler>();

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
            
            var registry = app.Services.GetRequiredService<ComponentRegistry>();
            var validator = app.Services.GetRequiredService<ScreenDefinitionValidator>();
            
            var stack = registry.Get("Stack");

            foreach (var parameter in stack.Parameters)
            {
                Debug.WriteLine(
                    $"[SDUI SLOT] Stack.{parameter.Name}: " +
                    $"{parameter.ParameterType.Name} ({parameter.Kind})");
            }

            Debug.WriteLine($"[SDUI] Registered components: {registry.GetAll().Count()}");
            Debug.WriteLine($"[SDUI] Validator resolved: {validator.GetType().FullName}");
            
            var button = registry.GetAll()
                .FirstOrDefault(x => x.Name.Equals(
                    "Button",
                    StringComparison.OrdinalIgnoreCase));

            if (button is null)
            {
                Debug.WriteLine("[SDUI TEST] Button was not registered.");
                return app;
            }

            var validScreen = new ScreenDefinition
            {
                Id = "test-screen",
                Name = "Validator Test",
                Root = new ComponentNode
                {
                    Id = "root",
                    Component = button.Name
                }
            };

            var validResult = validator.Validate(validScreen);

            Debug.WriteLine($"[SDUI TEST] Valid screen: {validResult.IsValid}");

            foreach (var issue in validResult.Issues)
            {
                Debug.WriteLine($"[{issue.Code}] {issue.Path}: {issue.Message}");
            }
            
            var unknownComponentScreen = new ScreenDefinition
            {
                Id = "invalid-component-screen",
                Name = "Invalid Component Test",
                Root = new ComponentNode
                {
                    Id = "root",
                    Component = "NonExistentComponent"
                }
            };

            var unknownComponentResult = validator.Validate(unknownComponentScreen);

            Debug.WriteLine(
                $"[SDUI TEST] Unknown component rejected: {!unknownComponentResult.IsValid}");

            foreach (var issue in unknownComponentResult.Issues)
            {
                Debug.WriteLine($"[{issue.Code}] {issue.Path}: {issue.Message}");
            }
            
            var invalidPropertyScreen = new ScreenDefinition
            {
                Id = "invalid-property-screen",
                Name = "Invalid Property Test",
                Root = new ComponentNode
                {
                    Id = "root",
                    Component = button.Name,
                    Properties = new Dictionary<string, JsonNode?>
                    {
                        ["DefinitelyNotAParameter"] = JsonValue.Create("invalid")
                    }
                }
            };

            var invalidPropertyResult = validator.Validate(invalidPropertyScreen);

            Debug.WriteLine(
                $"[SDUI TEST] Unknown property rejected: {!invalidPropertyResult.IsValid}");

            foreach (var issue in invalidPropertyResult.Issues)
            {
                Debug.WriteLine($"[{issue.Code}] {issue.Path}: {issue.Message}");
            }
            
            var invalidValueScreen = new ScreenDefinition
            {
                Id = "invalid-value-screen",
                Name = "Invalid Value Test",
                Root = new ComponentNode
                {
                    Id = "root",
                    Component = button.Name,
                    Properties = new Dictionary<string, JsonNode?>
                    {
                        ["Size"] = JsonValue.Create("NotARealSize")
                    }
                }
            };

            var invalidValueResult = validator.Validate(invalidValueScreen);

            Debug.WriteLine(
                $"[SDUI TEST] Invalid value rejected: {!invalidValueResult.IsValid}");

            foreach (var issue in invalidValueResult.Issues)
            {
                Debug.WriteLine($"[{issue.Code}] {issue.Path}: {issue.Message}");
            }
            
            var enumParameter = button.Parameters.FirstOrDefault(p =>
                p.ParameterType.IsEnum);

            if (enumParameter is not null)
            {
                var invalidEnumScreen = new ScreenDefinition
                {
                    Id = "invalid-enum-screen",
                    Name = "Invalid Enum Test",
                    Root = new ComponentNode
                    {
                        Id = "root",
                        Component = button.Name,
                        Properties = new Dictionary<string, JsonNode?>
                        {
                            [enumParameter.Name] = JsonValue.Create("__INVALID_ENUM_VALUE__")
                        }
                    }
                };

                var result = validator.Validate(invalidEnumScreen);

                Debug.WriteLine(
                    $"[SDUI TEST] Invalid enum rejected: {!result.IsValid}");

                foreach (var issue in result.Issues)
                    Debug.WriteLine($"[{issue.Code}] {issue.Path}: {issue.Message}");
            }
            
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[DI ERROR] {ex}");
        }

        return app;
    }
}