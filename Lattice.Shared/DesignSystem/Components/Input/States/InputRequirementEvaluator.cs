using System.Text.RegularExpressions;
using Lattice.Shared.DesignSystem.Components.Input.Model;

namespace Lattice.Shared.DesignSystem.Components.Input.States;

public static class InputRequirementEvaluator
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);

    public static bool IsSatisfied(string? value, InputRequirement requirement)
    {
        if (string.IsNullOrEmpty(value))
            return false;
        try
        {
            var options = RegexOptions.CultureInvariant;

            if (requirement.IgnoreCase) options |= RegexOptions.IgnoreCase;

            return Regex.IsMatch( value, requirement.Pattern, options, RegexTimeout);
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }
}