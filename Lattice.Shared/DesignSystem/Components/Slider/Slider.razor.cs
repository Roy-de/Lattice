using System.Globalization;
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Slider.Model;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.Slider;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Slider",
    Description = "Selects a numeric value within a defined range.",
    Category = "Forms",
    Icon = "sliders-horizontal")]
public partial class Slider : LatticeComponentBase, IAsyncDisposable
{
    private ElementReference _trackElement;
    private ElementReference _fillElement;
    private ElementReference _thumbElement;

    private IJSObjectReference? _jsModule;
    private DotNetObjectReference<Slider>? _dotNetReference;

    private int _sliderId;
    private double _currentValue;
    private double _lastParameterValue;
    private bool _hasInitialized;
    private bool _isAttached;
    private bool _disposed;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    // Value

    [Parameter, LatticeParameter("Sets the slider's current numeric value.")]
    public double Value { get; set; }

    [Parameter, LatticeParameter("Notifies when the slider value changes.")]
    public EventCallback<double> ValueChanged { get; set; }

    [Parameter, LatticeParameter("Sets the minimum selectable value.")]
    public double Min { get; set; } = 0;

    [Parameter, LatticeParameter("Sets the maximum selectable value.")]
    public double Max { get; set; } = 100;

    [Parameter, LatticeParameter("Sets the increment between selectable values.")]
    public double Step { get; set; } = 1;

    // Appearance

    [Parameter, LatticeParameter("Sets the slider label.")]
    public string? Label { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the slider.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the slider.")]
    public string? Style { get; set; }

    [Parameter, LatticeParameter("Determines whether the current value is displayed.")]
    public bool ShowValue { get; set; } = true;

    [Parameter, LatticeParameter("Determines whether the slider thumb grip is displayed.")]
    public bool ShowGrip { get; set; } = true;

    [Parameter, LatticeParameter("Sets the numeric format used to display the value.")]
    public string ValueFormat { get; set; } = "0";

    // Behavior

    [Parameter, LatticeParameter("Prevents the slider value from being changed.")]
    public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Allows the slider value to be viewed but not changed.")]
    public bool ReadOnly { get; set; }

    [Parameter, LatticeParameter("Makes the slider fill its available width.")]
    public bool FullWidth { get; set; }

    [Parameter, LatticeParameter("Sets whether the slider is horizontal or vertical.")]
    public SliderOrientation Orientation { get; set; }
        = SliderOrientation.Horizontal;
    
    [Parameter, LatticeParameter("Determines whether markers are shown at step values.")]
    public bool ShowStepMarkers { get; set; } = true;

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the slider root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    // Computed state

    private double Percentage
    {
        get
        {
            if (Max <= Min)
                return 0;

            return Math.Clamp(
                ((_currentValue - Min) / (Max - Min)) * 100,
                0,
                100);
        }
    }
    
    private IReadOnlyList<double> StepMarkerValues
    {
        get
        {
            if (Max <= Min || Step <= 0)
                return Array.Empty<double>();

            var stepCount = (int)Math.Floor((Max - Min) / Step);

            var markers = Enumerable
                .Range(0, stepCount + 1)
                .Select(index => Min + index * Step)
                .ToList();

            // Include Max even when the range is not evenly divisible by Step.
            if (markers.Count == 0 || markers[^1] < Max)
                markers.Add(Max);

            return markers;
        }
    }

    private string GetMarkerStyle(double value)
    {
        var percentage = Max <= Min
            ? 0
            : Math.Clamp((value - Min) / (Max - Min) * 100, 0, 100);

        var position = percentage.ToString(
            "0.###",
            CultureInfo.InvariantCulture);

        return Orientation == SliderOrientation.Horizontal
            ? $"left: {position}%;"
            : $"bottom: {position}%;";
    }

    private string FormattedValue =>
        _currentValue.ToString(ValueFormat, CultureInfo.InvariantCulture);

    private string FillStyle =>
        Orientation == SliderOrientation.Horizontal
            ? $"width: calc((100% - 32px) * {Percentage.ToString("0.###", CultureInfo.InvariantCulture)} / 100);"
            : $"height: calc((100% - 32px) * {Percentage.ToString("0.###", CultureInfo.InvariantCulture)} / 100);";

    private string ThumbStyle =>
        Orientation == SliderOrientation.Horizontal
            ? $"left: {Percentage.ToString("0.###", CultureInfo.InvariantCulture)}%;"
            : $"bottom: {Percentage.ToString("0.###", CultureInfo.InvariantCulture)}%;";

    private string RootClass =>
        string.Join(" ", new[]
        {
            "slider",
            $"slider--{Orientation.ToString().ToLowerInvariant()}",
            FullWidth ? "slider--full-width" : null,
            Disabled ? "slider--disabled" : null,
            ReadOnly ? "slider--readonly" : null,
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string RootStyle => Style ?? string.Empty;

    private string AriaValueText => FormattedValue;

    protected override void OnParametersSet()
    {
        if (Max < Min)
            throw new InvalidOperationException(
                "Slider Max must be greater than or equal to Min.");

        if (Step <= 0)
            throw new InvalidOperationException(
                "Slider Step must be greater than zero.");

        if (!_hasInitialized || !Value.Equals(_lastParameterValue))
        {
            _currentValue = NormalizeValue(Value);
            _lastParameterValue = Value;
            _hasInitialized = true;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
            return;

        if (_jsModule is null)
        {
            _jsModule = await JS.InvokeAsync<IJSObjectReference>(
                "import",
                "./_content/Lattice.Shared/DesignSystem/Components/Slider/Slider.razor.js");

            _dotNetReference = DotNetObjectReference.Create(this);
        }

        if (!_isAttached)
        {
            _sliderId = await _jsModule.InvokeAsync<int>(
                "attach",
                _trackElement,
                _fillElement,
                _thumbElement,
                _dotNetReference,
                Min,
                Max,
                Step,
                Orientation.ToString().ToLowerInvariant(),
                _currentValue,
                Disabled,
                ReadOnly);

            _isAttached = true;
        }
        else
        {
            await _jsModule.InvokeVoidAsync(
                "update",
                _sliderId,
                Min,
                Max,
                Step,
                Orientation.ToString().ToLowerInvariant(),
                _currentValue,
                Disabled,
                ReadOnly);
        }
    }

    private double NormalizeValue(double value)
    {
        if (Max <= Min)
            return Min;

        value = Math.Clamp(value, Min, Max);

        var steps = Math.Round(
            (value - Min) / Step,
            MidpointRounding.AwayFromZero);

        var normalized = Min + (steps * Step);

        return Math.Clamp(normalized, Min, Max);
    }

    private async Task SetValueAsync(double value)
    {
        var normalized = NormalizeValue(value);

        if (_currentValue.Equals(normalized))
            return;

        _currentValue = normalized;

        await ValueChanged.InvokeAsync(_currentValue);
    }

    [JSInvokable]
    public Task HandlePointerValue(double value)
    {
        if (Disabled || ReadOnly || _disposed)
            return Task.CompletedTask;

        return InvokeAsync(() => SetValueAsync(value));
    }

    private async Task HandleKeyDown(KeyboardEventArgs args)
    {
        if (Disabled || ReadOnly)
            return;

        var increment = Step;

        var nextValue = args.Key switch
        {
            "ArrowRight" or "ArrowUp" => _currentValue + increment,
            "ArrowLeft" or "ArrowDown" => _currentValue - increment,
            "PageUp" => _currentValue + (increment * 10),
            "PageDown" => _currentValue - (increment * 10),
            "Home" => Min,
            "End" => Max,
            _ => _currentValue
        };

        await SetValueAsync(nextValue);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        try
        {
            if (_jsModule is not null)
            {
                if (_isAttached)
                {
                    await _jsModule.InvokeVoidAsync("detach", _sliderId);
                }

                await _jsModule.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
            // The Blazor circuit or WebView has already disconnected.
        }
        finally
        {
            _dotNetReference?.Dispose();
        }
    }
}
