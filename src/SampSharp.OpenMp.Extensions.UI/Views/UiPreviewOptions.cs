using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// How a model is shown in a preview.
/// </summary>
public sealed record UiPreviewOptions
{
    /// <summary>
    /// Gets the color behind the model. Transparent by default.
    /// </summary>
    public Color Background { get; init; } = new(0, 0, 0, 0);

    /// <summary>
    /// Gets the rotation of the model in degrees.
    /// </summary>
    public Vector3 Rotation { get; init; }

    /// <summary>
    /// Gets the zoom; lower values show the model larger.
    /// </summary>
    public float Zoom { get; init; } = 1;

    /// <summary>
    /// Gets the colors of a vehicle model, or <see langword="null" /> to leave them to the client.
    /// </summary>
    public (int First, int Second)? VehicleColors { get; init; }
}
