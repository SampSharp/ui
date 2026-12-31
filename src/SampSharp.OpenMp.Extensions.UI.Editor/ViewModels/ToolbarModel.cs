using System.Numerics;

namespace SampSharp.Entities.SAMP.UI.Editor;

// The upper row of buttons works on the elements, the lower one on the file.
internal sealed record ToolbarModel(IReadOnlyList<ButtonModel> Elements, IReadOnlyList<ButtonModel> File, string Status, string Help);
