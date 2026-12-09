namespace Lattice.SDUI.Validation;

public sealed class ScreenValidationResult
{
    private readonly List<ScreenValidationIssue> _issues = [];

    public IReadOnlyList<ScreenValidationIssue> Issues => _issues;

    public bool IsValid => _issues.Count == 0;

    internal void Add(
        string code,
        string path,
        string message)
    {
        _issues.Add(new ScreenValidationIssue(
            code,
            path,
            message));
    }
}

public sealed record ScreenValidationIssue(
    string Code,
    string Path,
    string Message);