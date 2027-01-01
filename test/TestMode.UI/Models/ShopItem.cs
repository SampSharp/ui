using SampSharp.Entities.SAMP;
using SampSharp.Entities.Extensions.UI;

namespace TestMode.UI;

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
