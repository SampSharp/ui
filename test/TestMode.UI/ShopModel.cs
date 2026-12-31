using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.UI;

namespace TestMode.UI;

// The model of shop.ui.json, which shows a component for each item.
public sealed class ShopModel : UiViewModel
{
    public ShopModel()
    {
        Items = [new ShopItem(this, "Armour", 200), new ShopItem(this, "Health", 100), new ShopItem(this, "Jetpack", 900)];
    }

    public IReadOnlyList<ShopItem> Items { get; }

    public int Bought
    {
        get;
        set => SetProperty(ref field, value);
    }

    public void Close(UiInstance instance)
    {
        instance.Player.CancelSelectTextDraw();
        instance.Close();
    }
}

public sealed class ShopItem(ShopModel shop, string name, int price)
{
    public string Name => name;

    public int Price => price;

    public void Buy(Player player)
    {
        shop.Bought++;
        player.SendClientMessage(Color.White, $"You bought {name} for ${price}");
    }
}
