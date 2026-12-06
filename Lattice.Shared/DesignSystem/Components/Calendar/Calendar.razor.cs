using System.Globalization;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.Calendar.Model;
using Lattice.Shared.DesignSystem.Components.Clock.Model;
using Lattice.Shared.DesignSystem.Components.TimePicker.Model;

namespace Lattice.Shared.DesignSystem.Components.Calendar;

public partial class Calendar
{
    private DateOnly _displayedMonth = GetCurrentMonth();

    private DateOnly? _selectedDate;
    private CalendarRange? _selectedRange;

    private DateOnly? _lastSelectedDate;
    private CalendarRange? _lastSelectedRange;
    private DateOnly? _lastVisibleMonth;

    private static DateOnly GetCurrentMonth()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return new DateOnly(today.Year, today.Month, 1);
    }

    // ---------------------------------------------------------
    // Parameters
    // ---------------------------------------------------------

    [Parameter]
    public CalendarMode Mode { get; set; } = CalendarMode.Range;

    [Parameter]
    public CalendarPresentation Presentation { get; set; }
        = CalendarPresentation.Both;

    [Parameter]
    public DayOfWeek FirstDayOfWeek { get; set; }
        = DayOfWeek.Sunday;

    [Parameter]
    public DateOnly? SelectedDate { get; set; }

    [Parameter]
    public EventCallback<DateOnly?> SelectedDateChanged { get; set; }

    [Parameter]
    public CalendarRange? SelectedRange { get; set; }

    [Parameter]
    public EventCallback<CalendarRange?> SelectedRangeChanged { get; set; }

    [Parameter]
    public DateOnly? VisibleMonth { get; set; }

    [Parameter]
    public EventCallback<DateOnly?> VisibleMonthChanged { get; set; }

    [Parameter]
    public DateOnly? MinDate { get; set; }

    [Parameter]
    public DateOnly? MaxDate { get; set; }

    [Parameter]
    public IReadOnlyCollection<DateOnly>? DisabledDates { get; set; }

    [Parameter]
    public bool ShowWeekdays { get; set; } = true;

    [Parameter]
    public string Class { get; set; } = string.Empty;

    [Parameter]
    public string? Style { get; set; }

    [Parameter]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }
    
    // =========================================================
// TIME CONFIGURATION
// =========================================================

    [Parameter]
    public bool ShowTime { get; set; }

    [Parameter]
    public TimeFormat TimeFormat { get; set; }
        = TimeFormat.TwelveHour;

    [Parameter]
    public int MinuteInterval { get; set; } = 5;


// =========================================================
// SINGLE TIME SELECTION
// =========================================================

    [Parameter]
    public TimeOnly? SelectedTime { get; set; }

    [Parameter]
    public EventCallback<TimeOnly?> SelectedTimeChanged { get; set; }


// =========================================================
// TIME RANGE SELECTION
// =========================================================

    [Parameter]
    public TimeRange? SelectedTimeRange { get; set; }

    [Parameter]
    public EventCallback<TimeRange?> SelectedTimeRangeChanged { get; set; }


// =========================================================
// SELECTION STATE
// =========================================================

    private bool HasDateSelection =>
        SelectedDate.HasValue;

    private bool HasCompleteDateRange =>
        SelectedRange?.Start.HasValue == true &&
        SelectedRange?.End.HasValue == true;


// =========================================================
// TIME CALLBACKS
// =========================================================

    private Task OnSelectedTimeChanged(TimeOnly? time)
    {
        return SelectedTimeChanged.InvokeAsync(time);
    }

    private Task OnSelectedTimeRangeChanged(TimeRange? range)
    {
        return SelectedTimeRangeChanged.InvokeAsync(range);
    }

    // ---------------------------------------------------------
    // Derived state
    // ---------------------------------------------------------

    private DateOnly DisplayedMonth => _displayedMonth;

    private string RootClass =>
        string.Join(" ",
            new[]
            {
                "calendar",
                $"calendar--{Presentation.ToString().ToLowerInvariant()}",
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string? RootStyle => Style;

    private IReadOnlyList<string> Weekdays
    {
        get
        {
            var sunday = new DateOnly(2024, 1, 7);
            var offset = ((int)FirstDayOfWeek - (int)DayOfWeek.Sunday + 7) % 7;

            return Enumerable.Range(0, 7)
                .Select(i =>
                    sunday.AddDays((i + offset) % 7)
                        .ToDateTime(TimeOnly.MinValue)
                        .ToString("ddd", CultureInfo.CurrentCulture))
                .ToList();
        }
    }

    private IReadOnlyList<CalendarDay> Days => BuildDays();

    // ---------------------------------------------------------
    // Parameter synchronization
    // ---------------------------------------------------------

    protected override void OnParametersSet()
    {
        if (SelectedDate != _lastSelectedDate)
        {
            _selectedDate = SelectedDate;
            _lastSelectedDate = SelectedDate;
        }

        if (SelectedRange != _lastSelectedRange)
        {
            _selectedRange = SelectedRange;
            _lastSelectedRange = SelectedRange;
        }

        if (VisibleMonth != _lastVisibleMonth)
        {
            if (VisibleMonth.HasValue)
            {
                _displayedMonth = FirstOfMonth(VisibleMonth.Value);
            }

            _lastVisibleMonth = VisibleMonth;
        }
    }

    // ---------------------------------------------------------
    // Calendar grid
    // ---------------------------------------------------------

    private IReadOnlyList<CalendarDay> BuildDays()
    {
        var firstOfMonth = FirstOfMonth(_displayedMonth);

        var offset = (
            7 + (int)firstOfMonth.DayOfWeek - (int)FirstDayOfWeek
        ) % 7;

        var firstVisibleDate = firstOfMonth.AddDays(-offset);

        return Enumerable.Range(0, 42)
            .Select(i =>
            {
                var date = firstVisibleDate.AddDays(i);

                return new CalendarDay(
                    Date: date,
                    IsCurrentMonth: date.Month == _displayedMonth.Month,
                    IsToday: date == DateOnly.FromDateTime(DateTime.Today));
            })
            .ToList();
    }

    private static DateOnly FirstOfMonth(DateOnly date)
        => new(date.Year, date.Month, 1);

    // ---------------------------------------------------------
    // Navigation
    // ---------------------------------------------------------

    private async Task PreviousMonth()
    {
        _displayedMonth = _displayedMonth.AddMonths(-1);

        await NotifyVisibleMonthChanged();
    }

    private async Task NextMonth()
    {
        _displayedMonth = _displayedMonth.AddMonths(1);

        await NotifyVisibleMonthChanged();
    }

    private async Task NotifyVisibleMonthChanged()
    {
        var month = _displayedMonth;

        _lastVisibleMonth = month;

        await VisibleMonthChanged.InvokeAsync(month);
    }

    // ---------------------------------------------------------
    // Selection
    // ---------------------------------------------------------

    private async Task SelectDate(DateOnly date)
    {
        if (IsDateDisabled(date))
            return;

        _displayedMonth = FirstOfMonth(date);

        if (Mode == CalendarMode.Single)
        {
            _selectedDate = date;
            _lastSelectedDate = date;

            await SelectedDateChanged.InvokeAsync(date);
            return;
        }

        await SelectRangeDate(date);
    }

    private async Task SelectRangeDate(DateOnly date)
    {
        var current = _selectedRange;

        // No range exists, or the previous range is complete:
        // start a new range.
        if (current?.Start is null || current.End is not null)
        {
            var newRange = new CalendarRange(date, null);

            _selectedRange = newRange;
            _lastSelectedRange = newRange;

            await SelectedRangeChanged.InvokeAsync(newRange);
            return;
        }

        // Complete the range.
        var start = current.Start.Value;
        var end = date;

        if (end < start)
            (start, end) = (end, start);

        var completedRange = new CalendarRange(start, end);

        _selectedRange = completedRange;
        _lastSelectedRange = completedRange;

        await SelectedRangeChanged.InvokeAsync(completedRange);
    }

    // ---------------------------------------------------------
    // Date state
    // ---------------------------------------------------------

    private bool IsDateDisabled(DateOnly date)
    {
        if (MinDate.HasValue && date < MinDate.Value)
            return true;

        if (MaxDate.HasValue && date > MaxDate.Value)
            return true;

        return DisabledDates?.Contains(date) == true;
    }

    private bool IsDateSelected(DateOnly date)
    {
        if (Mode == CalendarMode.Single)
            return _selectedDate == date;

        if (_selectedRange?.Start is not DateOnly start)
            return false;

        if (_selectedRange.End is not DateOnly end)
            return date == start;

        return date >= start && date <= end;
    }

    private CalendarDayState GetDayState(DateOnly date)
    {
        if (Mode == CalendarMode.Single)
        {
            return _selectedDate == date
                ? CalendarDayState.Selected
                : CalendarDayState.Unselected;
        }

        if (_selectedRange?.Start is null)
            return CalendarDayState.Unselected;

        var start = _selectedRange.Start.Value;
        var end = _selectedRange.End;

        if (end is null)
        {
            return date == start
                ? CalendarDayState.Selected
                : CalendarDayState.Unselected;
        }

        if (start == end.Value && date == start)
            return CalendarDayState.Selected;

        if (date == start)
            return CalendarDayState.RangeStart;

        if (date == end.Value)
            return CalendarDayState.RangeEnd;

        if (date > start && date < end.Value)
            return CalendarDayState.RangeMiddle;

        return CalendarDayState.Unselected;
    }

    private string GetDayClass(CalendarDay day)
    {
        var stateClass = GetDayState(day.Date) switch
        {
            CalendarDayState.Selected => "calendar__day--selected",
            CalendarDayState.RangeStart => "calendar__day--range-start",
            CalendarDayState.RangeMiddle => "calendar__day--range-middle",
            CalendarDayState.RangeEnd => "calendar__day--range-end",
            _ => "calendar__day--unselected"
        };

        var classes = new List<string>
        {
            "calendar__day",
            stateClass
        };

        if (!day.IsCurrentMonth)
            classes.Add("calendar__day--outside");

        if (day.IsToday)
            classes.Add("calendar__day--today");

        if (IsDateDisabled(day.Date))
            classes.Add("calendar__day--disabled");

        return string.Join(" ", classes);
    }

    // ---------------------------------------------------------
    // Internal model
    // ---------------------------------------------------------

    private sealed record CalendarDay(
        DateOnly Date,
        bool IsCurrentMonth,
        bool IsToday);

    private enum CalendarDayState
    {
        Unselected,
        Selected,
        RangeStart,
        RangeMiddle,
        RangeEnd
    }
}