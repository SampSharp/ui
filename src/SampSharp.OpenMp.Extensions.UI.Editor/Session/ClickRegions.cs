namespace SampSharp.Entities.Extensions.UI.Editor;

// A client does not reliably pick the topmost of overlapping clickable text draws, so the click areas must not overlap.
internal static class ClickRegions
{
    // Every point belongs to the smallest element which covers it; of equal ones, to the one which is drawn last.
    public static IEnumerable<(UiRect Rect, int Index)> Create(IReadOnlyList<UiRect> elements)
    {
        var claimed = new List<UiRect>();

        foreach (var index in Enumerable.Range(0, elements.Count).OrderBy(i => elements[i].Width * elements[i].Height).ThenByDescending(i => i))
        {
            IEnumerable<UiRect> pieces = [elements[index]];

            foreach (var other in claimed)
            {
                pieces = pieces.SelectMany(x => Subtract(x, other)).ToArray();
            }

            foreach (var piece in pieces)
            {
                yield return (piece, index);
            }

            claimed.Add(elements[index]);
        }
    }

    // The parts of a rectangle which are not covered by the other.
    private static IEnumerable<UiRect> Subtract(UiRect rect, UiRect other)
    {
        var left = Math.Max(rect.X, other.X);
        var top = Math.Max(rect.Y, other.Y);
        var right = Math.Min(rect.X + rect.Width, other.X + other.Width);
        var bottom = Math.Min(rect.Y + rect.Height, other.Y + other.Height);

        if (left >= right || top >= bottom)
        {
            yield return rect;
            yield break;
        }

        if (top > rect.Y)
        {
            yield return rect with { Height = top - rect.Y };
        }

        if (bottom < rect.Y + rect.Height)
        {
            yield return rect with { Y = bottom, Height = rect.Y + rect.Height - bottom };
        }

        if (left > rect.X)
        {
            yield return new UiRect(rect.X, top, left - rect.X, bottom - top);
        }

        if (right < rect.X + rect.Width)
        {
            yield return new UiRect(right, top, rect.X + rect.Width - right, bottom - top);
        }
    }
}
