using System.Numerics;

namespace SampSharp.Entities.SAMP.UI;

// The complete state of a single text draw. Comparing two states tells what needs to be sent to the player.
internal readonly record struct UiPrimitive
{
    // Size of a letter relative to the height of the line.
    private const float LetterHeightFactor = 1 / 9f;
    private const float LetterAspect = 0.25f;

    private const string SolidSprite = "LD_SPAC:white";

    public bool Visible { get; init; }
    public Vector2 Position { get; init; }
    public Vector2 LetterSize { get; init; }
    public Vector2 TextSize { get; init; }
    public string Text { get; init; }
    public Color Color { get; init; }
    public TextDrawFont Font { get; init; }
    public TextDrawAlignment Alignment { get; init; }
    public bool Selectable { get; init; }
    public int Outline { get; init; }
    public int Shadow { get; init; }

    // A sprite has an exact size and click area, unlike the box of a text draw.
    public static UiPrimitive Rectangle(UiRect rect, Color color, bool visible, bool selectable = false)
    {
        return new UiPrimitive
        {
            Visible = visible && rect.Width > 0 && rect.Height > 0,
            Position = new Vector2(rect.X, rect.Y),
            LetterSize = Vector2.Zero,
            TextSize = new Vector2(rect.Width, rect.Height),
            Text = SolidSprite,
            Color = color,
            Font = TextDrawFont.DrawSprite,
            Alignment = TextDrawAlignment.Left,
            Selectable = selectable
        };
    }

    public static UiPrimitive Label(UiRect rect, string? text, UiTextStyle style, Color color, bool visible)
    {
        // The meaning of the position and the text size depends on the alignment.
        var (x, textSize) = style.Alignment switch
        {
            TextDrawAlignment.Center => (rect.X + rect.Width / 2, new Vector2(rect.Height, rect.Width)),
            TextDrawAlignment.Right => (rect.X + rect.Width, new Vector2(rect.X, rect.Height)),
            _ => (rect.X, new Vector2(rect.X + rect.Width, rect.Height))
        };

        var letterHeight = style.Height * LetterHeightFactor;

        return new UiPrimitive
        {
            Visible = visible && !string.IsNullOrEmpty(text),
            Position = new Vector2(x, rect.Y),
            LetterSize = new Vector2(letterHeight * LetterAspect, letterHeight),
            TextSize = textSize,
            Text = text ?? string.Empty,
            Color = color,
            Font = style.Font,
            Alignment = style.Alignment,
            Outline = style.Outline,
            Shadow = style.Shadow
        };
    }
}
