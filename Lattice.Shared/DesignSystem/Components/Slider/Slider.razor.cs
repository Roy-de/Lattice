
using System.Globalization;
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Slider.Model;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.Slider;

[LatticeComponent(
    Name = "Slider",
    Description = "Selects and precisely adjusts a numeric value within a defined range.",
    Category = "Forms",
    Icon = "sliders-horizontal")]
public partial class Slider : LatticeComponentBase, IAsyncDisposable
{
    private ElementReference _trackElement;
    private ElementReference _editorElement;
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

    // =========================================================
    // VALUE
    // =========================================================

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

    // =========================================================
    // APPEARANCE
    // =========================================================

    [Parameter, LatticeParameter("Sets the shape of the slider track.")]
    public SliderShape Shape { get; set; } = SliderShape.Pill;

    [Parameter, LatticeParameter("Sets the slider label displayed inside the track.")]
    public string? Label { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the slider.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the slider.")]
    public string? Style { get; set; }

    [Parameter, LatticeParameter("Determines whether the current value is displayed.")]
    public bool ShowValue { get; set; } = true;

    [Parameter, LatticeParameter("Sets the numeric format used to display the value.")]
    public string ValueFormat { get; set; } = "0";

    // =========================================================
    // BEHAVIOR
    // =========================================================

    [Parameter, LatticeParameter("Prevents the slider value from being changed.")]
    public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Allows the slider value to be viewed but not changed.")]
    public bool ReadOnly { get; set; }

    [Parameter, LatticeParameter("Makes the slider fill its available width.")]
    public bool FullWidth { get; set; }

    [Parameter, LatticeParameter("Sets whether the slider is horizontal or vertical.")]
    public SliderOrientation Orientation { get; set; }
        = SliderOrientation.Horizontal;

    // =========================================================
    // ADDITIONAL ATTRIBUTES
    // =========================================================

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the slider root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    // =========================================================
    // COMPUTED STATE
    // =========================================================

    private string FormattedValue =>
        _currentValue.ToString(
            ValueFormat,
            CultureInfo.InvariantCulture);

    private string AriaValueText => FormattedValue;

    private string RootClass =>
        string.Join(" ", new[]
        {
            "slider",
            $"slider--{Orientation.ToString().ToLowerInvariant()}",
            $"slider--{Shape.ToString().ToLowerInvariant()}",
            FullWidth ? "slider--full-width" : null,
            Disabled ? "slider--disabled" : null,
            ReadOnly ? "slider--readonly" : null,
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string RootStyle => Style ?? string.Empty;

    // =========================================================
    // PARAMETER LIFECYCLE
    // =========================================================

    protected override void OnParametersSet()
    {
        if (!double.IsFinite(Min) || !double.IsFinite(Max))
        {
            throw new InvalidOperationException(
                "Slider Min and Max must be finite numbers.");
        }

        if (Max < Min)
        {
            throw new InvalidOperationException(
                "Slider Max must be greater than or equal to Min.");
        }

        if (!double.IsFinite(Step) || Step <= 0)
        {
            throw new InvalidOperationException(
                "Slider Step must be a finite number greater than zero.");
        }

        if (!double.IsFinite(Value))
        {
            throw new InvalidOperationException(
                "Slider Value must be a finite number.");
        }

        if (!_hasInitialized || !Value.Equals(_lastParameterValue))
        {
            _currentValue = NormalizeValue(Value);

            _lastParameterValue = Value;
            _hasInitialized = true;
        }
    }

    // =========================================================
    // JAVASCRIPT INITIALIZATION
    // =========================================================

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
                _dotNetReference,
                Min,
                Max,
                Step,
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
                _currentValue,
                Disabled,
                ReadOnly);
        }
    }

    // =========================================================
    // VALUE NORMALIZATION
    // =========================================================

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

    // =========================================================
    // VALUE UPDATES
    // =========================================================

    private async Task SetValueAsync(double value)
    {
        var normalized = NormalizeValue(value);

        if (_currentValue.Equals(normalized))
            return;

        _currentValue = normalized;

        await ValueChanged.InvokeAsync(_currentValue);
    }

    [JSInvokable]
    public Task HandleValueChanged(double value)
    {
        if (Disabled || ReadOnly || _disposed)
            return Task.CompletedTask;

        if (!double.IsFinite(value))
            return Task.CompletedTask;

        return InvokeAsync(() => SetValueAsync(value));
    }

    // =========================================================
    // DISPOSAL
    // =========================================================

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
                    await _jsModule.InvokeVoidAsync(
                        "detach",
                        _sliderId);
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
