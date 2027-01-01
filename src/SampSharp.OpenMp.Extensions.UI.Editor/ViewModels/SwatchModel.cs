using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

// A color which can be picked, marked if it is the picked one.
internal sealed record SwatchModel(Color Color, bool Marked, Action? Click);
