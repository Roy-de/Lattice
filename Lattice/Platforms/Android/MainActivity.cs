using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using AndroidX.Core.View;

namespace Lattice;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = 
        ConfigChanges.ScreenSize |
        ConfigChanges.Orientation |
        ConfigChanges.UiMode |
        ConfigChanges.ScreenLayout |
        ConfigChanges.SmallestScreenSize |
        ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        ConfigureEdgeToEdge();
    }
    
    private void ConfigureEdgeToEdge()
    {
        if (Window is null)
            return;

        // Allow the app to draw behind the system bars.
        WindowCompat.SetDecorFitsSystemWindows(Window, false);

        // Keep both system bars visible, but transparent.
        Window?.SetStatusBarColor(Android.Graphics.Color.Transparent);
        Window?.SetNavigationBarColor(Android.Graphics.Color.Transparent);

        // Prevent Android from adding its default navigation-bar scrim.
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
        {
            Window?.NavigationBarContrastEnforced = false;
        }

        // Choose icon colors according to the background.
        var controller = new WindowInsetsControllerCompat(Window, Window?.DecorView);

        controller.AppearanceLightStatusBars = true;
        controller.AppearanceLightNavigationBars = true;
    }
}