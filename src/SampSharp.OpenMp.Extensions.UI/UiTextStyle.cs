namespace SampSharp.Entities.SAMP.UI;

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
}
