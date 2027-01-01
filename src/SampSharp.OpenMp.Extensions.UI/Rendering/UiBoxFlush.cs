using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// The game turns transparency off after it draws the box of a text draw, so that sprites which follow become opaque. It is
// turned on again when the game writes the text which is waiting, which a change of font file forces. So an empty text in a
// font of the other file follows each run of text draws with a box.
internal static class UiBoxFlush
{
    // The indices of the primitives which need a flush after them.
    public static IEnumerable<int> After(UiPrimitive[] primitives)
    {
        var box = -1;

        for (var i = 0; i < primitives.Length; i++)
        {
            if (!primitives[i].Visible)
            {
                continue;
            }

            if (primitives[i].BoxColor != null)
            {
                box = i;
            }
            else if (box >= 0)
            {
                yield return box;
                box = -1;
            }
        }

        // Other views may be drawn after this one.
        if (box >= 0)
        {
            yield return box;
        }
    }

    public static UiPrimitive For(UiPrimitive box)
    {
        // Normal and Pricedown are in one font file, Diploma and Slim in the other.
        var font = box.Font is TextDrawFont.Normal or TextDrawFont.Pricedown ? TextDrawFont.Slim : TextDrawFont.Normal;

        return UiPrimitive.Label(new UiRect(box.Position.X, box.Position.Y, 1, 1), "_",
            new UiTextStyle { Font = font, Outline = 0 }, Color.White, true);
    }
}
