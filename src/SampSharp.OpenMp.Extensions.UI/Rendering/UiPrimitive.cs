using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// The complete state of a single text draw. Comparing two states tells what needs to be sent to the player.
internal readonly record struct UiPrimitive
{
    // Size of a letter relative to the height of the line.
    private const float LetterHeightFactor = 1 / 9f;
    private const float LetterAspect = 0.25f;

    private const string SolidSprite = "LD_SPAC:white";

    public bool Visible { get; init; }
    // In a shared view, whether each player has their own.
    public bool Personal { get; init; }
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
    public Color? BoxColor { get; init; }
    public Color? OutlineColor { get; init; }
    public bool? Proportional { get; init; }

    // Only used by model previews.
    public int Model { get; init; }
    public Color BackColor { get; init; }
    public Vector3 Rotation { get; init; }
    public float Zoom { get; init; }
    public (int First, int Second)? VehicleColors { get; init; }

    // About the part of the screen which the text draw covers.
    public (Vector2 Min, Vector2 Max) Area
    {
        get
        {
            if (Font is TextDrawFont.DrawSprite or TextDrawFont.PreviewModel)
            {
                return (Position, Position + TextSize);
            }

            var (left, right) = Alignment switch
            {
                TextDrawAlignment.Center => (Position.X - (TextSize.Y / 2), Position.X + (TextSize.Y / 2)),
                TextDrawAlignment.Right => (TextSize.X, Position.X),
                _ => (Position.X, TextSize.X)
            };

            return (new Vector2(left, Position.Y), new Vector2(right, Position.Y + (LetterSize.Y / LetterHeightFactor)));
        }
    }

    public bool Overlaps(in UiPrimitive other)
    {
        var (min, max) = Area;
        var (otherMin, otherMax) = other.Area;

        return min.X < otherMax.X && otherMin.X < max.X && min.Y < otherMax.Y && otherMin.Y < max.Y;
    }

    // A sprite of a texture dictionary, such as "LD_BEAT:chit".
    public static UiPrimitive Sprite(UiRect rect, string? sprite, Color color, bool visible)
    {
        return Rectangle(rect, color, visible && !string.IsNullOrEmpty(sprite)) with { Text = sprite ?? string.Empty };
    }

    public static UiPrimitive Preview(UiRect rect, int model, UiPreviewOptions options, Color color, bool visible)
    {
        return Rectangle(rect, color, visible) with
        {
            Text = "_",
            Font = TextDrawFont.PreviewModel,
            Model = model,
            BackColor = options.Background,
            Rotation = options.Rotation,
            Zoom = options.Zoom,
            VehicleColors = options.VehicleColors
        };
    }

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

    // A caption with its background in one text draw: the box of the text. The height of the box follows from the height of
    // the letters, so these are chosen to fill the rectangle.
    public static UiPrimitive BoxLabel(UiRect rect, string? text, UiTextStyle style, Color color, Color background, bool visible)
    {
        // The game draws the box 4 screen pixels larger on each side than asked, which is about this much.
        const float overhang = 1.5f;

        var label = Label(rect, text, style with { Height = rect.Height - (overhang * 2) }, color, visible);

        return label with
        {
            Position = label.Position with { Y = rect.Y + overhang },
            // The width of the box of centered text.
            TextSize = style.Alignment == TextDrawAlignment.Center ? label.TextSize with { Y = rect.Width - (overhang * 2) } : label.TextSize,
            BoxColor = background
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
        var letterWidth = (style.LetterWidth ?? style.Height) * LetterHeightFactor * LetterAspect;

        return new UiPrimitive
        {
            Visible = visible && !string.IsNullOrEmpty(text),
            Position = new Vector2(x, rect.Y),
            LetterSize = new Vector2(letterWidth, letterHeight),
            TextSize = textSize,
            Text = text ?? string.Empty,
            Color = color,
            Font = style.Font,
            Alignment = style.Alignment,
            Outline = style.Outline,
            Shadow = style.Shadow,
            BoxColor = style.BoxColor,
            OutlineColor = style.OutlineColor,
            Proportional = style.Proportional
        };
    }
}
