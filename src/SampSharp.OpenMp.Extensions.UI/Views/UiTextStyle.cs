using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// The appearance of text in a view.
/// </summary>
public sealed record UiTextStyle
{
    /// <summary>
    /// Gets the height of a line of text on the virtual 640x448 screen.
    /// </summary>
    public float Height { get; init; } = 10;

    /// <summary>
    /// Gets the width of the letters, on the same scale as <see cref="Height" />, or <see langword="null" /> for a width
    /// which follows the height.
    /// </summary>
    public float? LetterWidth { get; init; }

    /// <summary>
    /// Gets the color of the outline and the shadow, or <see langword="null" /> for black.
    /// </summary>
    public Color? OutlineColor { get; init; }

    /// <summary>
    /// Gets a value indicating whether the letters are spaced proportionally, or <see langword="null" /> for the default of
    /// a text draw.
    /// </summary>
    public bool? Proportional { get; init; }

    /// <summary>
    /// Gets the font. Only the four text fonts are supported.
    /// </summary>
    public TextDrawFont Font { get; init; } = TextDrawFont.Normal;

    /// <summary>
    /// Gets the alignment within the rectangle of the text.
    /// </summary>
    public TextDrawAlignment Alignment { get; init; } = TextDrawAlignment.Left;

    /// <summary>
    /// Gets the size of the outline.
    /// </summary>
    public int Outline { get; init; } = 1;

    /// <summary>
    /// Gets the size of the shadow.
    /// </summary>
    public int Shadow { get; init; }

    /// <summary>
    /// Gets the color of the box behind the text, or <see langword="null" /> for no box. The box is as high as the lines of
    /// the text, which follows <see cref="Height" /> rather than the height of the rectangle.
    /// </summary>
    public Color? BoxColor { get; init; }
}
