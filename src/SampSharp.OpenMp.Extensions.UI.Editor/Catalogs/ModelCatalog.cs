using System.Globalization;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

// The models with a known name. Any other model, such as an object, can be typed.
internal static class ModelCatalog
{
    private const int LastSkin = 311;

    // This skin crashes the client.
    private const int InvalidSkin = 74;

    private static readonly (int Model, string Name)[] _weapons =
    [
        (331, "Brass knuckles"), (333, "Golf club"), (334, "Nightstick"), (335, "Knife"), (336, "Baseball bat"), (337, "Shovel"),
        (338, "Pool cue"), (339, "Katana"), (341, "Chainsaw"), (325, "Flowers"), (326, "Cane"), (342, "Grenade"), (343, "Tear gas"),
        (344, "Molotov"), (346, "Colt 45"), (347, "Silenced pistol"), (348, "Desert Eagle"), (349, "Shotgun"), (350, "Sawn-off"),
        (351, "Combat shotgun"), (352, "Uzi"), (353, "MP5"), (355, "AK-47"), (356, "M4"), (372, "Tec-9"), (357, "Rifle"),
        (358, "Sniper rifle"), (359, "Rocket launcher"), (360, "Heat seeker"), (361, "Flamethrower"), (362, "Minigun"), (363, "Satchel"),
        (364, "Detonator"), (365, "Spray can"), (366, "Fire extinguisher"), (367, "Camera"), (368, "Night vision goggles"),
        (369, "Infrared goggles"), (371, "Parachute")
    ];

    public static IReadOnlyList<(string Value, string Name)> All { get; } =
    [
        .. Enum.GetValues<VehicleModelType>().Where(x => (int)x >= 400).Select(x => Entry((int)x, $"vehicle {x}")),
        .. _weapons.Select(x => Entry(x.Model, $"weapon {x.Name}")),
        .. Enumerable.Range(0, LastSkin + 1).Where(x => x != InvalidSkin).Select(x => Entry(x, "skin"))
    ];

    private static (string Value, string Name) Entry(int model, string name)
    {
        var value = model.ToString(CultureInfo.InvariantCulture);
        return (value, $"{value} {name}");
    }
}
