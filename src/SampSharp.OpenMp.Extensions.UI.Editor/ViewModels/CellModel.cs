using System.Numerics;

namespace SampSharp.Entities.Extensions.UI.Editor;

// A sprite or model which can be picked; an empty cell without a value.
internal sealed record CellModel(string? Value, bool IsSprite, bool Marked, Action? Click)
{
    public bool HasValue => Value != null;

    public bool ShowSprite => HasValue && IsSprite;

    public bool ShowModel => HasValue && !IsSprite;

    public string Sprite => ShowSprite ? Value! : string.Empty;

    public int Model => ShowModel ? int.Parse(Value!, System.Globalization.CultureInfo.InvariantCulture) : 0;
}
