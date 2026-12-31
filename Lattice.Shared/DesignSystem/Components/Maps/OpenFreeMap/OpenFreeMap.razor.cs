using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Maps.OpenFreeMap.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components.Web;

namespace Lattice.Shared.DesignSystem.Components.Maps.OpenFreeMap;

[LatticeComponent(
    Name = "OpenFreeMap",
    Description = "Displays an interactive map using OpenFreeMap vector tiles with customizable pins, paths, and polygon overlays.",
    Category = "Maps",
    Icon = "map")]
public partial class OpenFreeMap : IAsyncDisposable
{
    [Inject] private IJSRuntime JS { get; set; } = default!;

    private ElementReference _mapElement;
    private IJSObjectReference? _module;
    private bool _isReady;
    private string? _error;
    private string _searchText = string.Empty;
    private string? _tripMessage;
    private bool _isLocating;
    private DotNetObjectReference<OpenFreeMap>? _dotNetReference;
    private IReadOnlyList<DestinationResult> _searchResults = [];
    private readonly string _searchId = $"lattice-map-search-{Guid.NewGuid():N}";

    [Parameter, LatticeParameter("Map center as longitude and latitude.")]
    public MapCoordinate Center { get; set; } = new(-0.1276, 51.5072);

    [Parameter, LatticeParameter("Initial map zoom level.")]
    public double Zoom { get; set; } = 11;

    [Parameter, LatticeParameter("Map tilt in degrees; use a higher value to reveal 3D building depth.")]
    public double Pitch { get; set; } = 52;

    [Parameter, LatticeParameter("Map bearing in degrees clockwise from north.")]
    public double Bearing { get; set; }

    [Parameter, LatticeParameter("OpenFreeMap style: liberty, bright, positron, or dark.")]
    public string Style { get; set; } = "liberty";

    [Parameter, LatticeParameter("Pins to display on the map.")]
    public IReadOnlyList<MapPin> Pins { get; set; } = [];

    [Parameter, LatticeParameter("Lines and routes to display on the map.")]
    public IReadOnlyList<MapPath> Paths { get; set; } = [];

    [Parameter, LatticeParameter("Polygon overlays to display on the map.")]
    public IReadOnlyList<MapOverlay> Overlays { get; set; } = [];

    [Parameter, LatticeParameter("Shows zoom and compass controls.")]
    public bool ShowNavigation { get; set; } = true;

    [Parameter, LatticeParameter("Adds a scale indicator.")]
    public bool ShowScale { get; set; } = true;

    [Parameter, LatticeParameter("Uses a subdued two-tone map palette with emphasized road classes.")]
    public bool TwoTone { get; set; } = true;

    [Parameter, LatticeParameter("Shows a button that requests the visitor's current location after they activate it.")]
    public bool EnableCurrentLocation { get; set; }

    [Parameter, LatticeParameter("Shows place search and allows selecting a destination.")]
    public bool EnableDestinationSearch { get; set; }

    [Parameter, LatticeParameter("Allows selecting a rendered 3D building as the destination.")]
    public bool EnableBuildingSelection { get; set; }

    [Parameter, LatticeParameter("Requests and draws a driving route between current location and selected destination.")]
    public bool RouteFromCurrentLocation { get; set; } = true;

    [Parameter, LatticeParameter("Accent color at the destination end of the route gradient.")]
    public string RouteAccentColor { get; set; } = "#FF5804";

    [Parameter, LatticeParameter("Base URL of a compatible OSRM route service.")]
    public string RoutingServiceUrl { get; set; } = "https://router.project-osrm.org";

    [Parameter, LatticeParameter("Base URL of a compatible Nominatim geocoding service.")]
    public string GeocodingServiceUrl { get; set; } = "https://nominatim.openstreetmap.org";

    [Parameter, LatticeParameter("Notifies when a destination is selected.")]
    public EventCallback<MapCoordinate> DestinationSelected { get; set; }

    [Parameter, LatticeParameter("Accessible description of the map.")]
    public string AccessibleLabel { get; set; } = "Interactive map";

    [Parameter, LatticeParameter("Map container height, such as 420px or 60vh.")]
    public string Height { get; set; } = "420px";

    [Parameter, LatticeParameter("Additional CSS class names.")]
    public string? Class { get; set; }

    private string MapStyle => $"height: {Height};";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        try
        {
            _module = await JS.InvokeAsync<IJSObjectReference>("import", "./_content/Lattice.Shared/DesignSystem/Components/Maps/OpenFreeMap/OpenFreeMap.razor.js");
            _dotNetReference = DotNetObjectReference.Create(this);
            _error = await _module.InvokeAsync<string?>("attach", _mapElement, BuildMapOptions(), _dotNetReference);
            _isReady = string.IsNullOrWhiteSpace(_error);
            StateHasChanged();
        }
        catch (JSException exception)
        {
            _error = $"Map initialization failed: {exception.Message}";
            _isReady = true;
            await InvokeAsync(StateHasChanged);
        }
        catch (InvalidOperationException)
        {
            // JS interop is not available during static prerendering.
        }
        catch (Exception)
        {
            _error = "The map could not be initialized.";
            _isReady = true;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        if (_module is null)
            return;

        try
        {
            await _module.InvokeVoidAsync("update", _mapElement, BuildMapOptions());
        }
        catch (JSException)
        {
            _error = "The map could not be updated.";
            _isReady = false;
        }
    }

    private object BuildMapOptions() => new
    {
        longitude = Center.Longitude,
        latitude = Center.Latitude,
        zoom = Math.Clamp(Zoom, 0, 22),
        pitch = Math.Clamp(Pitch, 0, 85),
        bearing = ((Bearing % 360) + 360) % 360,
        style = NormalizeStyle(Style),
        twoTone = TwoTone,
        routeAccentColor = RouteAccentColor,
        routingServiceUrl = RoutingServiceUrl,
        enableBuildingSelection = EnableBuildingSelection,
        showNavigation = ShowNavigation,
        showScale = ShowScale,
        pins = Pins,
        paths = Paths,
        overlays = Overlays
    };

    private async Task UpdateSearch(ChangeEventArgs args)
    {
        _searchText = args.Value?.ToString() ?? string.Empty;
        _searchResults = [];
        _tripMessage = null;
        if (_module is null || _searchText.Trim().Length < 3)
            return;

        try
        {
            await Task.Delay(250);
            _searchResults = await _module.InvokeAsync<DestinationResult[]>("search", _mapElement, _searchText.Trim(), GeocodingServiceUrl);
        }
        catch (JSException)
        {
            _tripMessage = "Place search is unavailable right now.";
        }
    }

    private async Task ChooseDestination(DestinationResult result)
    {
        var destination = new MapCoordinate(result.Longitude, result.Latitude);
        _searchText = result.Label;
        _searchResults = [];
        await DestinationSelected.InvokeAsync(destination);
        if (_module is not null)
        {
            try
            {
                await _module.InvokeVoidAsync("setDestination", _mapElement, destination, RoutingServiceUrl, RouteAccentColor, RouteFromCurrentLocation);
                _tripMessage = RouteFromCurrentLocation ? "Destination selected. Use your location to trace a route." : "Destination selected.";
            }
            catch (JSException) { _tripMessage = "The destination could not be added to the map."; }
        }
    }

    private async Task LocateMeAsync()
    {
        if (_module is null) return;
        _isLocating = true;
        _tripMessage = null;
        try
        {
            var position = await _module.InvokeAsync<MapCoordinate>("locate", _mapElement, RoutingServiceUrl, RouteAccentColor, RouteFromCurrentLocation);
            _tripMessage = "Current location found.";
        }
        catch (JSException exception)
        {
            _tripMessage = exception.Message.Contains("denied", StringComparison.OrdinalIgnoreCase)
                ? "Location access was denied. Allow it in your browser to use this feature."
                : "Could not get your current location.";
        }
        finally { _isLocating = false; }
    }

    private async Task HandleSearchKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter" && _searchResults.Count > 0)
            await ChooseDestination(_searchResults[0]);
    }

    [JSInvokable]
    public Task NotifyBuildingDestination(double longitude, double latitude, string? label)
    {
        _searchText = string.IsNullOrWhiteSpace(label) ? "Selected building" : label;
        _tripMessage = "Building selected as destination.";
        return DestinationSelected.InvokeAsync(new MapCoordinate(longitude, latitude));
    }

    private static string NormalizeStyle(string? style) =>
        style?.Trim().ToLowerInvariant() switch
        {
            "bright" => "bright",
            "positron" => "positron",
            "dark" => "dark",
            _ => "liberty"
        };

    private sealed class DestinationResult
    {
        public string Label { get; set; } = string.Empty;
        public double Longitude { get; set; }
        public double Latitude { get; set; }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
            return;

        try
        {
            await _module.InvokeVoidAsync("detach", _mapElement);
            await _module.DisposeAsync();
            _dotNetReference?.Dispose();
        }
        catch (JSDisconnectedException)
        {
            // Browser circuit is already gone.
        }
    }
}
