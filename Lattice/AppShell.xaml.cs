namespace Lattice;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(
            "inappbrowser",
            typeof(InAppBrowserPage));
    }
}