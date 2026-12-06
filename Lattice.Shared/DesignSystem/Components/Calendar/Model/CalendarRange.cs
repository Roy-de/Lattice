namespace Lattice.Shared.DesignSystem.Components.Calendar.Model;

public sealed record CalendarRange(
    DateOnly? Start,
    DateOnly? End);