using System.Numerics;

namespace SampSharp.Entities.Extensions.UI.Editor;

internal sealed record MoverPanelModel(
    string Values,
    string Title,
    ButtonModel Up,
    ButtonModel Down,
    ButtonModel Left,
    ButtonModel Right,
    ButtonModel Mode,
    ButtonModel Keys,
    ButtonModel Step,
    ButtonModel Done);
