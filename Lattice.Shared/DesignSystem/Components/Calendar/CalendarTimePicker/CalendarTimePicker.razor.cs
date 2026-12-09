
using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Lattice.Shared.DesignSystem.Components.Clock.Model;
using Lattice.Shared.DesignSystem.Components.TimePicker.Model;

namespace Lattice.Shared.DesignSystem.Components.Calendar.CalendarTimePicker;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "CalendarTimePicker",
    Description = "Combines calendar date selection with time selection.",
    Category = "Forms",
    Icon = "calendar-clock")]
public partial class CalendarTimePicker : LatticeComponentBase, IAsyncDisposable
{
    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private ElementReference _rootElement;
    private ElementReference _popoverElement;

    private IJSObjectReference? _module;
    private DotNetObjectReference<CalendarTimePicker>? _dotNetReference;

    private ElementReference _singleTrigger;
    private ElementReference _startTrigger;
    private ElementReference _endTrigger;

    private int? _pickerAttachmentId;
    private string? _attachedTriggerKey;

    private string ActiveTriggerKey =>
        Mode == TimePickerMode.Single
            ? "single"
            : _activeEndpoint == TimeRangeEndpoint.Start
                ? "start"
                : "end";

    private ElementReference ActiveTrigger =>
        Mode == TimePickerMode.Single
            ? _singleTrigger
            : _activeEndpoint == TimeRangeEndpoint.Start
                ? _startTrigger
                : _endTrigger;

    private bool _isOpen;
    private TimeRangeEndpoint _activeEndpoint;

    private int _draftHour;
    private int _draftMinute;
    private string _draftPeriod = "AM";

    private int EffectiveMinuteInterval =>
        Math.Clamp(MinuteInterval, 1, 60);

    private IEnumerable<int> Hours =>
        Format == TimeFormat.TwelveHour
            ? Enumerable.Range(1, 12)
            : Enumerable.Range(0, 24);

    private IEnumerable<int> Minutes =>
        Enumerable.Range(
                0,
                (60 + EffectiveMinuteInterval - 1) / EffectiveMinuteInterval)
            .Select(i => i * EffectiveMinuteInterval)
            .Where(x => x < 60);

    private string PopoverLabel =>
        Mode == TimePickerMode.Single
            ? "Select time"
            : $"Select {_activeEndpoint.ToString().ToLowerInvariant()} time";

    private string RootClass =>
        string.Join(" ",
            new[]
            {
                "calendar-time-picker",
                $"calendar-time-picker--{Mode.ToString().ToLowerInvariant()}",
                Format == TimeFormat.TwelveHour
                    ? "calendar-time-picker--12-hour"
                    : "calendar-time-picker--24-hour",
                _isOpen ? "calendar-time-picker--open" : null,
                IsDisabled ? "calendar-time-picker--disabled" : null
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

    [Parameter, LatticeParameter("Selects single-time or time-range mode.")]
    public TimePickerMode Mode { get; set; } = TimePickerMode.Single;

    [Parameter, LatticeParameter("Sets the time display format.")]
    public TimeFormat Format { get; set; } = TimeFormat.TwelveHour;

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

    [Parameter, LatticeParameter("Prevents time selection and interaction.")]
    public bool IsDisabled { get; set; }

    private bool IsEndpointOpen(TimeRangeEndpoint endpoint) =>
        _isOpen && _activeEndpoint == endpoint;

    private TimeOnly? GetEndpointTime(TimeRangeEndpoint endpoint) =>
        endpoint == TimeRangeEndpoint.Start
            ? SelectedRange?.Start
            : SelectedRange?.End;

    private string GetEndpointClass(TimeRangeEndpoint endpoint)
    {
        var classes = new List<string>
        {
            "calendar-time-picker__endpoint"
        };

        if (_activeEndpoint == endpoint && _isOpen)
            classes.Add("calendar-time-picker__endpoint--active");

        return string.Join(" ", classes);
    }

    private static string GetOptionClass(bool selected) =>
        selected
            ? "calendar-time-picker__option calendar-time-picker__option--selected"
            : "calendar-time-picker__option";

    private string FormatHour(int hour) =>
        hour.ToString("D2");

    private bool IsHourSelected(int hour) =>
        _draftHour == hour;

    private void OpenPicker(TimeRangeEndpoint endpoint)
    {
        if (IsDisabled)
            return;

        _activeEndpoint = endpoint;

        var selected = Mode == TimePickerMode.Single
            ? SelectedTime
            : GetEndpointTime(endpoint);

        var initial = selected ?? TimeOnly.FromDateTime(DateTime.Now);

        _draftHour = Format == TimeFormat.TwelveHour
            ? ((initial.Hour + 11) % 12) + 1
            : initial.Hour;

        _draftMinute =
            (initial.Minute / EffectiveMinuteInterval) *
            EffectiveMinuteInterval;

        _draftPeriod = initial.Hour >= 12 ? "PM" : "AM";

        _isOpen = true;
    }

    private void SetHour(int hour)
    {
        _draftHour = hour;
    }

    private void SetMinute(int minute)
    {
        _draftMinute = minute;
    }

    private void SetPeriod(string period)
    {
        _draftPeriod = period;
    }

    private TimeOnly BuildSelectedTime()
    {
        var hour = _draftHour;

        if (Format == TimeFormat.TwelveHour)
        {
            hour %= 12;

            if (_draftPeriod == "PM")
                hour += 12;
        }

        return new TimeOnly(hour, _draftMinute);
    }

    private async Task ConfirmSelection()
    {
        if (IsDisabled)
            return;

        var selected = BuildSelectedTime();

        if (Mode == TimePickerMode.Single)
        {
            await SelectedTimeChanged.InvokeAsync(selected);
        }
        else
        {
            var range = _activeEndpoint == TimeRangeEndpoint.Start
                ? new TimeRange(selected, SelectedRange?.End)
                : new TimeRange(SelectedRange?.Start, selected);

            await SelectedRangeChanged.InvokeAsync(range);
        }

        _isOpen = false;
    }

    private void ClosePicker()
    {
        _isOpen = false;
    }
    
    [JSInvokable]
    public Task HandleOutsideClick()
    {
        return CloseFromJs();
    }

    [JSInvokable]
    public Task HandleEscape()
    {
        return CloseFromJs();
    }

    private Task CloseFromJs()
    {
        return InvokeAsync(() =>
        {
            if (!_isOpen)
                return;

            _isOpen = false;
            StateHasChanged();
        });
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _module = await JS.InvokeAsync<IJSObjectReference>(
                "import",
                "./_content/Lattice.Shared/DesignSystem/Components/Calendar/CalendarTimePicker/CalendarTimePicker.razor.js");

            _dotNetReference = DotNetObjectReference.Create(this);
        }

        if (_module is null || _dotNetReference is null)
            return;

        // The picker was closed. Remove its JavaScript listeners.
        if (!_isOpen)
        {
            await DetachPickerAsync();
            return;
        }

        // If the user switches from Start to End while open,
        // reattach the listeners to the newly active trigger.
        if (_pickerAttachmentId.HasValue &&
            _attachedTriggerKey != ActiveTriggerKey)
        {
            await DetachPickerAsync();
        }

        // Avoid registering duplicate listeners.
        if (_pickerAttachmentId.HasValue)
            return;

        _pickerAttachmentId = await _module.InvokeAsync<int>(
            "attach",
            ActiveTrigger,
            _popoverElement,
            _dotNetReference);

        _attachedTriggerKey = ActiveTriggerKey;
    }
    
    private async Task DetachPickerAsync()
    {
        if (_module is null || !_pickerAttachmentId.HasValue)
            return;

        await _module.InvokeVoidAsync(
            "detach",
            _pickerAttachmentId.Value);

        _pickerAttachmentId = null;
        _attachedTriggerKey = null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await DetachPickerAsync();
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The Blazor circuit or WebView may already be disconnected.
            }
        }

        _dotNetReference?.Dispose();
    }

    private enum TimeRangeEndpoint
    {
        Start,
        End
    }
}
