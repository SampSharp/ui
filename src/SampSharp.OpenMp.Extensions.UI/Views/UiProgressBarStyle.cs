using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// How a progress bar looks. The defaults are those of the bars in the statistics of the game.
/// </summary>
public sealed record UiProgressBarStyle
{
    /// <summary>
    /// Gets the side towards which the bar fills.
    /// </summary>
    public UiProgressDirection Direction { get; init; } = UiProgressDirection.Right;

    /// <summary>
    /// Gets the width of the border at the sides and its height at the top and bottom, which are taken from the rectangle of
    /// the bar. Zero removes the border.
    /// </summary>
    public Vector2 Border { get; init; } = new(2, 2);

    /// <summary>
    /// Gets the color of the border, or <see langword="null" /> for black with the opacity of the bar.
    /// </summary>
    public Color? BorderColor { get; init; }
}
