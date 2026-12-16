
using System.Globalization;
using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.Clock.Model;

namespace Lattice.Shared.DesignSystem.Components.Clock;

[LatticeComponent(
    Name = "Clock",
    Description = "Displays the current or a specified time.",
    Category = "Data Display",
    Icon = "clock-3")]
public partial class Clock : LatticeComponentBase, IAsyncDisposable
{
    private TimeOnly _currentTime;

    private CancellationTokenSource? _clockCancellation;
    private Task? _clockTask;
    private TimeSpan? _activeInterval;

    // ---------------------------------------------------------
    // Parameters
    // ---------------------------------------------------------

    /// <summary>
    /// A supplied time. When null, the device's local time is used.
    /// </summary>
    [Parameter]
    [LatticeParameter("Sets a time to display; when omitted, the current local time is shown.")]
    public TimeOnly? Time { get; set; }

    [Parameter]
    [LatticeParameter("Sets whether time is displayed in twelve-hour or twenty-four-hour format.")]
    public TimeFormat Format { get; set; } = TimeFormat.TwelveHour;

    [Parameter]
    [LatticeParameter("Determines whether seconds are displayed.")]
    public bool ShowSeconds { get; set; }

    [Parameter]
    [LatticeParameter("Adds CSS classes to the clock root element.")]
    public string Class { get; set; } = string.Empty;

    [Parameter]
    [LatticeParameter("Sets inline CSS styles on the clock root element.")]
    public string? Style { get; set; }

    [Parameter]
    [LatticeParameter("Sets the accessible label for the clock.")]
    public string? AccessibleLabel { get; set; }

    [Parameter]
    [LatticeParameter("Passes additional HTML attributes to the clock root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }
    
    private TimeOnly? _previousTime;
    private bool _hasCurrentTime;
    private CancellationTokenSource? _transitionCancellation;

    // ---------------------------------------------------------
    // Lifecycle
    // ---------------------------------------------------------

    protected override void OnInitialized()
    {
        UpdateTime();
        ManageClock();
    }

    protected override void OnParametersSet()
    {
        UpdateTime();
        ManageClock();
    }

    private void ManageClock()
    {
        if (Time.HasValue)
        {
            StopClock();
            return;
        }

        var interval = ShowSeconds
            ? TimeSpan.FromSeconds(1)
            : TimeSpan.FromMinutes(1);

        if (_clockTask is not null && _activeInterval == interval)
            return;

        StopClock();

        _clockCancellation = new CancellationTokenSource();
        _activeInterval = interval;

        _clockTask = RunClockAsync(
            _clockCancellation.Token,
            interval);
    }

    private void UpdateTime()
    {
        var nextTime = Time ?? TimeOnly.FromDateTime(DateTime.Now);

        // Initial render should not animate from 00:00.
        if (!_hasCurrentTime)
        {
            _currentTime = nextTime;
            _hasCurrentTime = true;
            return;
        }

        if (_currentTime == nextTime)
            return;

        // Preserve the outgoing value.
        _previousTime = _currentTime;

        // Apply the incoming value.
        _currentTime = nextTime;

        // Keep the previous value until the animation finishes.
        var cancellation = new CancellationTokenSource();

        var previousCancellation = _transitionCancellation;
        _transitionCancellation = cancellation;

        previousCancellation?.Cancel();

        _ = ClearPreviousTimeAsync(cancellation);
    }

    private async Task ClearPreviousTimeAsync(
        CancellationTokenSource cancellation)
    {
        try
        {
            await Task.Delay(420, cancellation.Token);

            await InvokeAsync(() =>
            {
                if (ReferenceEquals(_transitionCancellation, cancellation))
                {
                    _previousTime = null;
                    _transitionCancellation = null;

                    StateHasChanged();
                }
            });
        }
        catch (OperationCanceledException)
        {
            // A newer time transition has started.
        }
        finally
        {
            cancellation.Dispose();
        }
    }

    // ---------------------------------------------------------
    // Live clock
    // ---------------------------------------------------------

    private async Task RunClockAsync(
        CancellationToken cancellationToken,
        TimeSpan interval)
    {
        try
        {
            using var timer = new PeriodicTimer(interval);

            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                if (Time.HasValue)
                    continue;

                await InvokeAsync(() =>
                {
                    UpdateTime();
                    StateHasChanged();
                });
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when the live clock stops.
        }
    }

    private void StopClock()
    {
        if (_clockCancellation is null)
            return;

        _clockCancellation.Cancel();
        _clockCancellation.Dispose();

        _clockCancellation = null;
        _clockTask = null;
        _activeInterval = null;
    }

    // ---------------------------------------------------------
    // Display values
    // ---------------------------------------------------------

    private string Hours => Format switch
    {
        TimeFormat.TwelveHour =>
            _currentTime.ToString("hh", CultureInfo.InvariantCulture),

        _ =>
            _currentTime.ToString("HH", CultureInfo.InvariantCulture)
    };

    private string Minutes =>
        _currentTime.ToString("mm", CultureInfo.InvariantCulture);

    private string Seconds =>
        _currentTime.ToString("ss", CultureInfo.InvariantCulture);

    private string Period =>
        _currentTime.ToString("tt", CultureInfo.CurrentCulture)
            .ToUpperInvariant();
    
    private string? PreviousHours => _previousTime?.ToString(
        Format == TimeFormat.TwelveHour ? "hh" : "HH",
        CultureInfo.InvariantCulture);

    private string? PreviousMinutes => _previousTime?.ToString(
        "mm",
        CultureInfo.InvariantCulture);

    private string? PreviousSeconds => _previousTime?.ToString(
        "ss",
        CultureInfo.InvariantCulture);

    // ---------------------------------------------------------
    // Individual digits
    // ---------------------------------------------------------

    private readonly record struct ClockDigit(
        int Position,
        char Value,
        char? PreviousValue);

    private static IReadOnlyList<ClockDigit> CreateDigits(
        string current,
        string? previous)
    {
        return current.Select((character, index) =>
        {
            char? previousCharacter = null;

            if (previous is not null &&
                index < previous.Length &&
                previous[index] != character)
            {
                previousCharacter = previous[index];
            }

            return new ClockDigit(index, character, previousCharacter);
        }).ToArray();
    }

    private IReadOnlyList<ClockDigit> HourDigits =>
        CreateDigits(Hours, PreviousHours);

    private IReadOnlyList<ClockDigit> MinuteDigits =>
        CreateDigits(Minutes, PreviousMinutes);

    private IReadOnlyList<ClockDigit> SecondDigits =>
        CreateDigits(Seconds, PreviousSeconds);

    // ---------------------------------------------------------
    // Accessibility
    // ---------------------------------------------------------

    private string AccessibleTime =>
        AccessibleLabel ??
        _currentTime.ToString(
            Format == TimeFormat.TwelveHour
                ? ShowSeconds ? "hh:mm:ss tt" : "hh:mm tt"
                : ShowSeconds ? "HH:mm:ss" : "HH:mm",
            CultureInfo.CurrentCulture);

    // ---------------------------------------------------------
    // Root styling
    // ---------------------------------------------------------

    private string RootClass =>
        string.Join(" ",
            new[]
            {
                "clock",
                ShowSeconds ? "clock--seconds" : null,
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

    // ---------------------------------------------------------
    // Disposal
    // ---------------------------------------------------------

    public async ValueTask DisposeAsync()
    {
        var task = _clockTask;

        StopClock();
        
        _transitionCancellation?.Cancel();
        _transitionCancellation = null;

        if (task is not null)
        {
            try
            {
                await task;
            }
            catch (OperationCanceledException)
            {
                // Expected during disposal.
            }
        }
    }
}
