using Microsoft.Maui.Layouts;

namespace Lattice;

[QueryProperty(nameof(Url), "url")]
public partial class InAppBrowserPage : ContentPage
{
    private string? _url;
    private bool _connectivitySubscribed;
    private bool _sheetOpen;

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
        Browser.Navigating += OnBrowserNavigating;
        Browser.Navigated += OnBrowserNavigated;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_connectivitySubscribed)
        {
            Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
            _connectivitySubscribed = true;
        }

        UpdateConnectivityStatus();
    }

    private readonly Dictionary<string, string> _titleCache = new();

    private async Task<string> GetPageTitleAsync(string url)
    {
        var host = GetHostName(url);

        if (_titleCache.TryGetValue(host, out var cached))
            return cached;

        try
        {
            // Read og:site_name first, fall back to document.title.
            var result = await Browser.EvaluateJavaScriptAsync(
                "(() => {" +
                "  const og = document.querySelector('meta[property=\"og:site_name\"]');" +
                "  if (og && og.content) return og.content.trim();" +
                "  return (document.title || '').trim();" +
                "})()");

            // MAUI returns JSON-encoded strings ("foo" including quotes).
            var title = result?.Trim('"');

            if (!string.IsNullOrWhiteSpace(title))
            {
                if (title.Length > 100) title = title[..100] + "…";
                _titleCache[host] = title;
                return title;
            }
        }
        catch
        {
            // JS eval can fail during rapid navigation; fall through.
        }

        return host;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_connectivitySubscribed)
        {
            Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
            _connectivitySubscribed = false;
        }
    }

    private void OnBrowserNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            SetStatus("No internet connection", isLoading: false, color: Colors.OrangeRed);
            return;
        }

        // Title isn't parsed yet — show the host while loading.
        SetStatus(GetHostName(e.Url), isLoading: true);
    }

    private async void OnBrowserNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            SetStatus("No internet connection", isLoading: false, color: Colors.OrangeRed);
            return;
        }

        if (e.Result != WebNavigationResult.Success)
        {
            SetStatus("Page unavailable", isLoading: false, color: Colors.OrangeRed);
            return;
        }

        var title = await GetPageTitleAsync(e.Url);
        SetStatus(title, isLoading: false);
    }

    private void OnConnectivityChanged(
        object? sender,
        ConnectivityChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(UpdateConnectivityStatus);
    }

    private void UpdateConnectivityStatus()
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            SetStatus(
                "No internet connection",
                isLoading: false,
                color: Colors.OrangeRed);
        }
    }

    private void SetStatus(
        string text,
        bool isLoading,
        Color? color = null)
    {
        StatusLabel.Text = text;

        StatusActivity.IsVisible = isLoading;
        StatusActivity.IsRunning = isLoading;
    }

    private static string GetHostName(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return "Browser";

        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
                ? uri.Host[4..]
                : uri.Host;
        }

        return "Browser";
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
        if (sender is not View anchor) return;

        var action = await ShowActionSheetAsync(anchor);
        if (action is null) return;

        var currentUrl = Browser.Source?.ToString() ?? _url;
        if (string.IsNullOrWhiteSpace(currentUrl)) return;

        switch (action)
        {
            case "Reload":
                Browser.Reload();
                break;

            case "Open in external browser":
                await Launcher.Default.OpenAsync(currentUrl);
                break;

            case "Copy link":
                await Clipboard.Default.SetTextAsync(currentUrl);
                break;

            case "Share link":
                await Share.Default.RequestAsync(new ShareTextRequest
                {
                    Uri = currentUrl,
                    Title = "Share link"
                });
                break;
        }
    }

    private async Task<string?> ShowActionSheetAsync(View anchor)
    {
        if (_sheetOpen)
            return null;

        _sheetOpen = true;

        try
        {
            if (Content is not Grid layout)
                return null;

            // Full-page overlay.
            var overlay = new Grid
            {
                BackgroundColor = Colors.Transparent,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                ZIndex = 100
            };

            // Transparent area that catches taps outside the dropdown.
            var outsideTap = new BoxView
            {
                Color = Colors.Transparent,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                ZIndex = 0
            };

            // The dropdown.
            var sheet = new BrowserActionsView
            {
                WidthRequest = 240,
                Opacity = 0,
                Scale = 0.90,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start,

                // 16 right margin + 40 button width + 8 gap.
                Margin = new Thickness(0, 16, 16, 0),

                ZIndex = 1
            };

            overlay.Add(outsideTap);
            overlay.Add(sheet);

            // Make the overlay cover every cell in the root Grid.
            Grid.SetRow(overlay, 0);
            Grid.SetColumn(overlay, 0);
            Grid.SetRowSpan(overlay, Math.Max(1, layout.RowDefinitions.Count));
            Grid.SetColumnSpan(overlay, Math.Max(1, layout.ColumnDefinitions.Count));

            layout.Add(overlay);

            var tcs = new TaskCompletionSource<string?>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            bool dismissing = false;

            async Task DismissAsync(string? action)
            {
                if (dismissing)
                    return;

                dismissing = true;

                sheet.ActionSelected -= OnSelected;

                await Task.WhenAll(
                    sheet.FadeToAsync(0, 100, Easing.CubicIn),
                    sheet.ScaleToAsync(0.8, 130, Easing.CubicIn));

                layout.Remove(overlay);

                tcs.TrySetResult(
                    action == "Cancel" ? null : action);
            }

            async void OnSelected(object? sender, string action)
            {
                await DismissAsync(action);
            }

            outsideTap.GestureRecognizers.Add(
                new TapGestureRecognizer
                {
                    Command = new Command(async () =>
                        await DismissAsync(null))
                });

            sheet.ActionSelected += OnSelected;

            // Animate the dropdown into view.
            await Task.WhenAll(
                sheet.FadeToAsync(1, 170, Easing.CubicOut),
                sheet.ScaleToAsync(1, 170, Easing.CubicOut));

            return await tcs.Task;
        }
        finally
        {
            _sheetOpen = false;
        }
    }

    private async void OnFloatingButtonPressed(object sender, EventArgs e)
    {
        if (sender is VisualElement element)
            await element.ScaleToAsync(0.9, 80, Easing.CubicOut);
    }

    private async void OnFloatingButtonReleased(object sender, EventArgs e)
    {
        if (sender is VisualElement element)
            await element.ScaleToAsync(1, 120, Easing.CubicOut);
    }
}