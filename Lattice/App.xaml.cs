using System.Diagnostics;

namespace Lattice;

public partial class App : Application
{
    private readonly AppShell _appShell;
    public App(AppShell appShell)
    {
        InitializeComponent();
        _appShell = appShell;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        Debug.WriteLine($"[App] Root page: {_appShell.GetType().FullName}");

        return new Window(_appShell) { Title = "Lattice" };
    }
}