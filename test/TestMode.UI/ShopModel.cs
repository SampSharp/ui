using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.UI;

namespace TestMode.UI;

// The model of shop.ui.json, which shows a component for each item.
[UiModel]
public sealed partial class ShopModel
{
    [UiSample]
    public static ShopModel Sample()
    {
        return new ShopModel { Bought = 2 };
    }

    public ShopModel()
    {
        Items = [new ShopItem(this, "Armour", 200), new ShopItem(this, "Health", 100), new ShopItem(this, "Jetpack", 900)];
    }

    public IReadOnlyList<ShopItem> Items { get; }

    public partial int Bought { get; set; }

    public Action<UiInstance> Close { get; } = instance =>
    {
        instance.Player.CancelSelectTextDraw();
        instance.Close();
    };
}

public sealed class ShopItem(ShopModel shop, string name, int price)
{
    public string Name => name;

    public int Price => price;

    public Action<Player> Buy => player =>
    {
        shop.Bought++;
        player.SendClientMessage(Color.White, $"You bought {name} for ${price}");
    };
}
