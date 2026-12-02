namespace Lattice;

public partial class BrowserActionsView : ContentView
{
    public event EventHandler<string>? ActionSelected;

    public BrowserActionsView()
    {
        InitializeComponent();
    }

    private void OnReloadTapped(object? sender, TappedEventArgs e) => Dismiss("Reload");
    private void OnExternalTapped(object? sender, TappedEventArgs e) => Dismiss("Open in external browser");
    private void OnCopyTapped(object? sender, TappedEventArgs e) => Dismiss("Copy link");
    private void OnShareTapped(object? sender, TappedEventArgs e) => Dismiss("Share link");
    private void OnCancelTapped(object? sender, TappedEventArgs e) => Dismiss("Cancel");

    private void Dismiss(string action) => ActionSelected?.Invoke(this, action);
}