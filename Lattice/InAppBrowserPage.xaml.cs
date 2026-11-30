
namespace Lattice;

[QueryProperty(nameof(Url), "url")]
public partial class InAppBrowserPage : ContentPage
{
    private string? _url;

    public string Url
    {
        get => _url ?? string.Empty;
        set
        {
            _url = Uri.UnescapeDataString(value);

            if (Uri.TryCreate(_url, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttps ||
                 uri.Scheme == Uri.UriSchemeHttp))
            {
                Browser.Source = uri;
            }
        }
    }

    public InAppBrowserPage()
    {
        InitializeComponent();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        // Navigate through browser history first.
        if (Browser.CanGoBack)
        {
            Browser.GoBack();
            return;
        }

        // Otherwise return to the previous Shell page.
        await Shell.Current.GoToAsync("..");
    }

    private async void OnMoreClicked(object sender, EventArgs e)
    {
        string? action = await DisplayActionSheetAsync(
            "Browser options",
            "Cancel",
            null,
            "Reload",
            "Open in external browser",
            "Copy link",
            "Share link");

        switch (action)
        {
            case "Reload":
                Browser.Reload();
                break;

            case "Open in external browser":
                if (!string.IsNullOrWhiteSpace(_url))
                    await Launcher.Default.OpenAsync(_url);
                break;

            case "Copy link":
                if (!string.IsNullOrWhiteSpace(_url))
                    await Clipboard.Default.SetTextAsync(_url);
                break;

            case "Share link":
                if (!string.IsNullOrWhiteSpace(_url))
                {
                    await Share.Default.RequestAsync(
                        new ShareTextRequest
                        {
                            Uri = _url,
                            Title = "Share link"
                        });
                }
                break;
        }
    }
    
    private async void OnFloatingButtonPressed(
        object sender,
        EventArgs e)
    {
        if (sender is VisualElement element)
            await element.ScaleToAsync(0.9, 80, Easing.CubicOut);
    }

    private async void OnFloatingButtonReleased(
        object sender,
        EventArgs e)
    {
        if (sender is VisualElement element)
            await element.ScaleToAsync(1, 120, Easing.CubicOut);
    }
}
