using System.Text.RegularExpressions;

namespace SampSharp.Entities.Extensions.UI;

internal static partial class UiViewName
{
    // Letters, digits, spaces, "_" and "-", so that a name cannot leave the place where views are kept.
    public static bool IsValid(string name)
    {
        return Pattern().IsMatch(name);
    }

    // The name of a path as typed in a folder: "/" starts at the root and ".." goes up a folder. Null if it is not the
    // path of a view.
    public static string? Resolve(string folder, string path)
    {
        var fromRoot = path.StartsWith('/');
        List<string> parts = fromRoot || folder.Length == 0 ? [] : [.. folder.Split('/')];
        var segments = (fromRoot ? path[1..] : path).Split('/');

        // The last part is the view itself.
        if (segments[^1] is "." or ".." or "")
        {
            return null;
        }

        foreach (var segment in segments)
        {
            if (segment == "..")
            {
                if (parts.Count == 0)
                {
                    return null;
                }

                parts.RemoveAt(parts.Count - 1);
            }
            else if (segment != ".")
            {
                parts.Add(segment);
            }
        }

        var name = string.Join('/', parts);
        return IsValid(name) ? name : null;
    }

    [GeneratedRegex(@"^[\w\- ]+(/[\w\- ]+)*\z")]
    private static partial Regex Pattern();
}
