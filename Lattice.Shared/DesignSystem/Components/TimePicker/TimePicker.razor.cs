using System.Globalization;
using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.Clock.Model;
using Lattice.Shared.DesignSystem.Components.TimePicker.Model;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.TimePicker;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "TimePicker",
    Description = "Allows users to select a time.",
    Category = "Forms",
    Icon = "clock")]
public partial class TimePicker: LatticeComponentBase, IAsyncDisposable
{
    private TimeOnly? _selectedTime;
    private TimeRange? _selectedRange;

    private TimeOnly? _lastSelectedTime;
    private TimeRange? _lastSelectedRange;
    private bool _shouldAttachPositioner;
    private DotNetObjectReference<TimePicker>? _dotNetReference;
    
    private TimeRangeEndpoint _activeEndpoint = TimeRangeEndpoint.Start;

    // ---------------------------------------------------------
    // Parameters
    // ---------------------------------------------------------

    [Parameter, LatticeParameter("Selects single-time or time-range mode.")]
    public TimePickerMode Mode { get; set; } = TimePickerMode.Single;

    [Parameter, LatticeParameter("Sets whether time is displayed in twelve-hour or twenty-four-hour format.")]
    public TimeFormat Format { get; set; } = TimeFormat.TwentyFourHour;

    [Parameter, LatticeParameter("Sets the selected time in single-time mode.")]
    public TimeOnly? SelectedTime { get; set; }

    [Parameter, LatticeParameter("Notifies when the selected time changes.")]
    public EventCallback<TimeOnly?> SelectedTimeChanged { get; set; }

    [Parameter, LatticeParameter("Sets the selected time range.")]
    public TimeRange? SelectedRange { get; set; }

    [Parameter, LatticeParameter("Notifies when the selected time range changes.")]
    public EventCallback<TimeRange?> SelectedRangeChanged { get; set; }

    [Parameter, LatticeParameter("Sets the minute increments available for selection.")]
    public int MinuteInterval { get; set; } = 5;

    [Parameter, LatticeParameter("Sets the earliest selectable time.")]
    public TimeOnly? MinTime { get; set; }

    [Parameter, LatticeParameter("Sets the latest selectable time.")]
    public TimeOnly? MaxTime { get; set; }

    [Parameter, LatticeParameter("Prevents time selection and interaction.")]
    public bool IsDisabled { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the time picker.")]
    public string Class { get; set; } = string.Empty;

    [Parameter, LatticeParameter("Sets inline CSS styles on the time picker.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the time picker root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }
    
    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private IJSObjectReference? _jsModule;
    private int? _positionerId;

    private bool _isOpen;
    
    private ElementReference _singleTriggerElement;
    private ElementReference _startTriggerElement;
    private ElementReference _endTriggerElement;
    private ElementReference _popoverElement;

    private ElementReference ActiveTriggerElement =>
        Mode == TimePickerMode.Range
            ? _activeEndpoint == TimeRangeEndpoint.Start
                ? _startTriggerElement
                : _endTriggerElement
            : _singleTriggerElement;
    
    [JSInvokable]
    public Task HandleOutsideClick()
    {
        return InvokeAsync(ClosePicker);
    }

    [JSInvokable]
    public Task HandleEscape()
    {
        return InvokeAsync(async () =>
        {
            await ClosePicker();

            // Return focus to the trigger.
            await ActiveTriggerElement.FocusAsync();
        });
    }

    private async Task OpenPicker(TimeRangeEndpoint endpoint)
    {
        if (IsDisabled)
            return;

        if (_isOpen && _activeEndpoint == endpoint)
        {
            await ClosePicker();
            return;
        }

        _activeEndpoint = endpoint;
        _isOpen = true;
        _shouldAttachPositioner = true;

        await InvokeAsync(StateHasChanged);
    }
    
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_isOpen || !_shouldAttachPositioner)
            return;

        _shouldAttachPositioner = false;

        _jsModule ??= await JS.InvokeAsync<IJSObjectReference>(
            "import",
            "./_content/Lattice.Shared/DesignSystem/Components/TimePicker/TimePicker.razor.js");

        if (_positionerId.HasValue)
        {
            await _jsModule.InvokeVoidAsync(
                "detach",
                _positionerId.Value);

            _positionerId = null;
        }

        _dotNetReference ??= DotNetObjectReference.Create(this);

        _positionerId = await _jsModule.InvokeAsync<int>(
            "attach",
            ActiveTriggerElement,
            _popoverElement,
            _dotNetReference);
    }

    private async Task ClosePicker()
    {
        if (!_isOpen)
            return;

        _isOpen = false;

        if (_jsModule is not null && _positionerId.HasValue)
        {
            await _jsModule.InvokeVoidAsync(
                "detach",
                _positionerId.Value);

            _positionerId = null;
        }

        await InvokeAsync(StateHasChanged);
    }
    
    public async ValueTask DisposeAsync()
    {
        if (_jsModule is not null)
        {
            if (_positionerId.HasValue)
            {
                await _jsModule.InvokeVoidAsync(
                    "detach",
                    _positionerId.Value);
            }

            await _jsModule.DisposeAsync();
        }

        _dotNetReference?.Dispose();
    }

    // ---------------------------------------------------------
    // Lifecycle
    // ---------------------------------------------------------

    protected override void OnParametersSet()
    {
        if (MinuteInterval is < 1 or > 60)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MinuteInterval),
                "MinuteInterval must be between 1 and 60.");
        }

        if (MinTime.HasValue &&
            MaxTime.HasValue &&
            MinTime.Value > MaxTime.Value)
        {
            throw new ArgumentException(
                "MinTime cannot be later than MaxTime.");
        }

        if (SelectedTime != _lastSelectedTime)
        {
            _selectedTime = SelectedTime;
            _lastSelectedTime = SelectedTime;
        }

        if (SelectedRange != _lastSelectedRange)
        {
            _selectedRange = SelectedRange;
            _lastSelectedRange = SelectedRange;
        }
    }

    // ---------------------------------------------------------
    // Root
    // ---------------------------------------------------------

    private string RootClass =>
        string.Join(" ",
            new[]
            {
                "time-picker",
                $"time-picker--{Mode.ToString().ToLowerInvariant()}",
                Format == TimeFormat.TwelveHour
                    ? "time-picker--12-hour"
                    : "time-picker--24-hour",
                IsDisabled ? "time-picker--disabled" : null,
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

    // ---------------------------------------------------------
    // Options
    // ---------------------------------------------------------

    private IEnumerable<int> Hours =>
        Format == TimeFormat.TwelveHour
            ? Enumerable.Range(1, 12)
            : Enumerable.Range(0, 24);

    private IEnumerable<int> Minutes =>
        Enumerable.Range(0, 60)
            .Where(x => x % MinuteInterval == 0);

    // ---------------------------------------------------------
    // Active time
    // ---------------------------------------------------------

    private TimeOnly? ActiveTime =>
        Mode == TimePickerMode.Single
            ? _selectedTime
            : _activeEndpoint == TimeRangeEndpoint.Start
                ? _selectedRange?.Start
                : _selectedRange?.End;

    private TimeOnly GetWorkingTime() =>
        ActiveTime ?? new TimeOnly(0, 0);

    private TimeOnly? GetEndpointTime(TimeRangeEndpoint endpoint) =>
        endpoint == TimeRangeEndpoint.Start
            ? _selectedRange?.Start
            : _selectedRange?.End;

    // ---------------------------------------------------------
    // Selection state
    // ---------------------------------------------------------

    private bool IsHourSelected(int hour)
    {
        if (ActiveTime is not TimeOnly time)
            return false;

        var displayHour = Format == TimeFormat.TwelveHour
            ? (time.Hour % 12 == 0 ? 12 : time.Hour % 12)
            : time.Hour;

        return displayHour == hour;
    }

    private bool IsMinuteSelected(int minute) =>
        ActiveTime?.Minute == minute;

    private bool IsPeriodSelected(string period)
    {
        if (ActiveTime is not TimeOnly time)
            return false;

        return period == (time.Hour < 12 ? "AM" : "PM");
    }

    // ---------------------------------------------------------
    // Candidate time
    // ---------------------------------------------------------

    private TimeOnly BuildCandidate(
        int? hour = null,
        int? minute = null,
        string? period = null)
    {
        var current = GetWorkingTime();

        var selectedHour = hour ?? GetDisplayHour(current);
        var selectedMinute = minute ?? current.Minute;

        if (Format == TimeFormat.TwelveHour)
        {
            var selectedPeriod = period ??
                (current.Hour < 12 ? "AM" : "PM");

            selectedHour %= 12;

            if (selectedPeriod == "PM")
                selectedHour += 12;
        }

        return new TimeOnly(selectedHour, selectedMinute);
    }

    private int GetDisplayHour(TimeOnly time) =>
        Format == TimeFormat.TwelveHour
            ? (time.Hour % 12 == 0 ? 12 : time.Hour % 12)
            : time.Hour;

    // ---------------------------------------------------------
    // Constraints
    // ---------------------------------------------------------

    private bool IsWithinConstraints(TimeOnly candidate)
    {
        if (MinTime.HasValue && candidate < MinTime.Value)
            return false;

        if (MaxTime.HasValue && candidate > MaxTime.Value)
            return false;

        if (Mode == TimePickerMode.Range)
        {
            var otherEndpoint = _activeEndpoint == TimeRangeEndpoint.Start
                ? _selectedRange?.End
                : _selectedRange?.Start;

            if (otherEndpoint.HasValue)
            {
                if (_activeEndpoint == TimeRangeEndpoint.Start &&
                    candidate > otherEndpoint.Value)
                    return false;

                if (_activeEndpoint == TimeRangeEndpoint.End &&
                    candidate < otherEndpoint.Value)
                    return false;
            }
        }

        return true;
    }

    private bool IsHourDisabled(int hour) =>
        IsDisabled ||
        !IsWithinConstraints(BuildCandidate(hour: hour));

    private bool IsMinuteDisabled(int minute) =>
        IsDisabled ||
        !IsWithinConstraints(BuildCandidate(minute: minute));

    private bool IsPeriodDisabled(string period) =>
        IsDisabled ||
        !IsWithinConstraints(BuildCandidate(period: period));

    // ---------------------------------------------------------
    // Selection actions
    // ---------------------------------------------------------

    private async Task SelectHour(int hour)
    {
        var candidate = BuildCandidate(hour: hour);

        await CommitTime(candidate);
    }

    private async Task SelectMinute(int minute)
    {
        var candidate = BuildCandidate(minute: minute);

        await CommitTime(candidate);
    }

    private async Task SelectPeriod(string period)
    {
        var candidate = BuildCandidate(period: period);

        await CommitTime(candidate);
    }

    private async Task CommitTime(TimeOnly candidate)
    {
        if (IsDisabled || !IsWithinConstraints(candidate))
            return;

        if (Mode == TimePickerMode.Single)
        {
            _selectedTime = candidate;
            _lastSelectedTime = candidate;

            await SelectedTimeChanged.InvokeAsync(candidate);
            return;
        }

        _selectedRange = _activeEndpoint == TimeRangeEndpoint.Start
            ? new TimeRange(candidate, _selectedRange?.End)
            : new TimeRange(_selectedRange?.Start, candidate);

        _lastSelectedRange = _selectedRange;

        await SelectedRangeChanged.InvokeAsync(_selectedRange);
    }

    private void SetActiveEndpoint(TimeRangeEndpoint endpoint)
    {
        if (IsDisabled)
            return;

        _activeEndpoint = endpoint;
    }

    // ---------------------------------------------------------
    // CSS helpers
    // ---------------------------------------------------------

    private string GetEndpointClass(TimeRangeEndpoint endpoint)
    {
        var active = endpoint == _activeEndpoint;

        return active
            ? "time-picker__endpoint time-picker__endpoint--active"
            : "time-picker__endpoint";
    }

    private static string GetOptionClass(bool selected, bool disabled)
    {
        var classes = new List<string>
        {
            "time-picker__option"
        };

        if (selected)
            classes.Add("time-picker__option--selected");

        if (disabled)
            classes.Add("time-picker__option--disabled");

        return string.Join(" ", classes);
    }
}