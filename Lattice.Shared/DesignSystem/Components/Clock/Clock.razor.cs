using System.Globalization;
using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.Clock.Model;

namespace Lattice.Shared.DesignSystem.Components.Clock;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Clock",
    Description = "Displays the current or a specified time.",
    Category = "Data Display",
    Icon = "clock-3")]
public partial class Clock : LatticeComponentBase, IAsyncDisposable
{
    private TimeOnly _currentTime;
    private CancellationTokenSource? _clockCancellation;
    private Task? _clockTask;

    // ---------------------------------------------------------
    // Parameters
    // ---------------------------------------------------------

    /// <summary>
    /// A supplied time. When null, the device's local time is used.
    /// </summary>
    [Parameter, LatticeParameter("Sets a time to display; when omitted, the current local time is shown.")]
    public TimeOnly? Time { get; set; }

    [Parameter, LatticeParameter("Sets whether time is displayed in twelve-hour or twenty-four-hour format.")]
    public TimeFormat Format { get; set; } = TimeFormat.TwelveHour;

    [Parameter, LatticeParameter("Determines whether seconds are displayed.")]
    public bool ShowSeconds { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the clock root element.")]
    public string Class { get; set; } = string.Empty;

    [Parameter, LatticeParameter("Sets inline CSS styles on the clock root element.")]
    public string? Style { get; set; }

    [Parameter, LatticeParameter("Sets the accessible label for the clock.")]
    public string? AccessibleLabel { get; set; }

    [Parameter]
    [LatticeParameter("Passes additional HTML attributes to the clock root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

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

        if (_clockTask is null)
        {
            _clockCancellation = new CancellationTokenSource();
            _clockTask = RunClockAsync(_clockCancellation.Token);
        }
    }

    private void UpdateTime()
    {
        _currentTime = Time ?? TimeOnly.FromDateTime(DateTime.Now);
    }

    // ---------------------------------------------------------
    // Live clock
    // ---------------------------------------------------------

    private async Task RunClockAsync(CancellationToken cancellationToken)
    {
        try
        {
            var interval = ShowSeconds
                ? TimeSpan.FromSeconds(1)
                : TimeSpan.FromMinutes(1);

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
            // Expected when the component stops its live clock.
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
    }

    // ---------------------------------------------------------
    // Display
    // ---------------------------------------------------------

    private string Hours => Format switch
    {
        TimeFormat.TwelveHour =>
            _currentTime.ToString("hh", CultureInfo.InvariantCulture),

        _ => _currentTime.ToString("HH", CultureInfo.InvariantCulture)
    };

    private string Minutes =>
        _currentTime.ToString("mm", CultureInfo.InvariantCulture);

    private string Seconds =>
        _currentTime.ToString("ss", CultureInfo.InvariantCulture);

    private string Period =>
        _currentTime.ToString("tt", CultureInfo.CurrentCulture)
            .ToUpperInvariant();

    private string AccessibleTime =>
        AccessibleLabel ??
        _currentTime.ToString(
            Format == TimeFormat.TwelveHour
                ? ShowSeconds ? "hh:mm:ss tt" : "hh:mm tt"
                : ShowSeconds ? "HH:mm:ss" : "HH:mm",
            CultureInfo.CurrentCulture);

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