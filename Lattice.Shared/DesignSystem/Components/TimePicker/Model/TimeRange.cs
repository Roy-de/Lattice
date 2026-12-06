namespace Lattice.Shared.DesignSystem.Components.TimePicker.Model;

public sealed record TimeRange(
    TimeOnly? Start,
    TimeOnly? End);