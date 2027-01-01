namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// A rectangle on the virtual 640x448 screen on which text draws are positioned.
/// </summary>
/// <param name="X">The distance from the left edge of the screen.</param>
/// <param name="Y">The distance from the top edge of the screen.</param>
/// <param name="Width">The width of the rectangle.</param>
/// <param name="Height">The height of the rectangle.</param>
public readonly record struct UiRect(float X, float Y, float Width, float Height);
