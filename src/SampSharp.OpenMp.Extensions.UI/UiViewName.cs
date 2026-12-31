using System.Text.RegularExpressions;

namespace SampSharp.Entities.SAMP.UI;

internal static partial class UiViewName
{
    // Letters, digits, spaces, "_" and "-", so that a name cannot leave the place where views are kept.
    public static bool IsValid(string name)
    {
        return Pattern().IsMatch(name);
    }

    [GeneratedRegex(@"^[\w\- ]+(/[\w\- ]+)*\z")]
    private static partial Regex Pattern();
}
