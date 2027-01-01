using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.Extensions.UI;

namespace TestMode.UI;

// Scenarios for https://github.com/SampSharp/ui/issues/1: how global and player text draws overlap, and what happens when a
// player has no text draws left.
public class TextDrawPoolTestSystem(IWorldService world, IEntityManager entities) : ISystem
{
    private const string White = "LD_SPAC:white";

    private static readonly UiView<BoardModel> _board = UiView.Parse<BoardModel>("""
        {
          "elements": [
            { "type": "panel", "rect": [30, 150, 120, 110], "color": "#000000A0" },
            { "type": "text", "rect": [35, 154, 110, 10], "text": "Shared board" },
            { "type": "text", "rect": [35, 170, 110, 10], "text": "Count: {Count}" },
            { "type": "button", "rect": [35, 188, 50, 18], "caption": "Add", "click": "Add", "background": "#006E00" },
            { "type": "text", "rect": [35, 210, 110, 10], "text": "You: {ClickScore.Clicks}" },
            { "type": "text", "rect": [35, 226, 110, 10], "text": "A global box", "box": "#00000080" },
            { "type": "panel", "rect": [35, 244, 110, 12], "color": "#FF000060" }
          ]
        }
        """);

    private UiSharedInstance<BoardModel>? _shared;

    private readonly Dictionary<Player, List<EntityId>> _created = [];

    // In each pair the red square is global and the blue one belongs to the player. They differ in which is made first and
    // which is shown first.
    [PlayerCommand("uilayers")]
    public void Layers(Player player)
    {
        Clear(player);

        Pair(player, 0, "1", playerMadeFirst: true, playerShownFirst: true);
        Pair(player, 1, "2", playerMadeFirst: false, playerShownFirst: false);
        Pair(player, 2, "3", playerMadeFirst: true, playerShownFirst: false);
        Pair(player, 3, "4", playerMadeFirst: false, playerShownFirst: true);

        OwnPair(player);

        player.SendClientMessage(Color.Yellow, "In each of 1 to 4: is red (global) or blue (player) on top?");
        player.SendClientMessage(Color.Yellow, "In 5: is green or white on top? White was made last, green was shown last. /uiclear removes them.");
    }

    [PlayerCommand("uiclear")]
    public void ClearCommand(Player player)
    {
        Clear(player);
    }

    // How many player text draws there are, to see that hidden elements take none (/uiwarning toggles one in the HUD).
    [PlayerCommand("uicount")]
    public void Count(Player player)
    {
        player.SendClientMessage(Color.Yellow, $"Text draws in use: {entities.GetComponents<PlayerTextDraw>().Length} of players, {entities.GetComponents<TextDraw>().Length} global");
    }

    // One board for all players: the count is the same for everyone who sees it.
    [PlayerCommand("uiboard")]
    public void Board(Player player, IUiService uiService)
    {
        _shared ??= uiService.CreateShared(_board, new BoardModel());

        if (_shared.Players.Contains(player))
        {
            _shared.Remove(player);
            player.CancelSelectTextDraw();
            return;
        }

        if (player.GetComponent<ClickScore>() == null)
        {
            entities.AddComponent<ClickScore>(player.Entity);
        }

        try
        {
            _shared.Add(player);
            player.SelectTextDraw(Color.Yellow);
        }
        catch (InvalidOperationException e)
        {
            player.SendClientMessage(Color.Red, e.Message);
        }
    }

    // Leaves the player only a number of text draws, to see the editor shorten its preview.
    [PlayerCommand("uiroom")]
    public void Room(Player player, int count = 100)
    {
        Full(player);
        var created = Created(player);

        foreach (var entity in created.TakeLast(count).ToArray())
        {
            entities.Destroy(entity);
            created.Remove(entity);
        }

        player.SendClientMessage(Color.Yellow, $"{count} are free again.");
    }

    // Takes all 2048 global text draws of the server.
    [PlayerCommand("uiglobalfull")]
    public void GlobalFull(Player player)
    {
        Clear(player);
        var created = Created(player);

        try
        {
            TextDraw textDraw;

            do
            {
                textDraw = world.CreateTextDraw(new Vector2(5, 440), "_");
                created.Add(textDraw.Entity);
            }
            while (textDraw.Id < 2047);
        }
        catch (InvalidOperationException e)
        {
            player.SendClientMessage(Color.Red, $"Failed after {created.Count}: {e.Message}");
            return;
        }

        player.SendClientMessage(Color.Yellow, $"Made {created.Count} global ones. Now try /uiboard; /uiclear gives them back.");
    }

    // Takes all 256 player text draws of the player.
    [PlayerCommand("uifull")]
    public void Full(Player player)
    {
        Clear(player);
        var created = Created(player);

        try
        {
            PlayerTextDraw textDraw;

            // The lowest free ID is used, so all are taken once the last one is. Others may already be in use.
            do
            {
                textDraw = world.CreatePlayerTextDraw(player, new Vector2(5, 440), "_", player.Entity);
                created.Add(textDraw.Entity);
            }
            while (textDraw.Id < 255);
        }
        catch (Exception e)
        {
            player.SendClientMessage(Color.Red, $"Failed after {created.Count}: {e.Message}");
            return;
        }

        player.SendClientMessage(Color.Yellow, $"Made {created.Count}. /uioverflow makes one more, which may crash the server.");
    }

    [PlayerCommand("uioverflow")]
    public void Overflow(Player player)
    {
        player.SendClientMessage(Color.Yellow, "Making one more...");

        try
        {
            var textDraw = world.CreatePlayerTextDraw(player, new Vector2(5, 440), "_", player.Entity);
            Created(player).Add(textDraw.Entity);
            player.SendClientMessage(Color.Yellow, $"It was made, with ID {textDraw.Id}.");
        }
        catch (Exception e)
        {
            player.SendClientMessage(Color.Red, $"{e.GetType().Name}: {e.Message}");
        }
    }

    // Two text draws of the player, of which the first one made is shown last.
    private void OwnPair(Player player)
    {
        var position = new Vector2(100, 270);
        var first = Square(position, new Color(0, 160, 0));
        var second = Square(position + new Vector2(25, 20), Color.White);

        second.Show();
        first.Show();

        var caption = world.CreatePlayerTextDraw(player, position + new Vector2(30, 75), "5", player.Entity);
        caption.Show();
        Created(player).AddRange([first.Entity, second.Entity, caption.Entity]);

        PlayerTextDraw Square(Vector2 at, Color color)
        {
            var textDraw = world.CreatePlayerTextDraw(player, at, White, player.Entity);
            textDraw.Font = TextDrawFont.DrawSprite;
            textDraw.TextSize = new Vector2(60, 45);
            textDraw.ForeColor = color;
            return textDraw;
        }
    }

    private void Pair(Player player, int column, string label, bool playerMadeFirst, bool playerShownFirst)
    {
        var position = new Vector2(100 + column * 120, 150);
        var offset = new Vector2(25, 20);

        PlayerTextDraw own;
        TextDraw global;

        if (playerMadeFirst)
        {
            own = Own();
            global = Global();
        }
        else
        {
            global = Global();
            own = Own();
        }

        if (playerShownFirst)
        {
            own.Show();
            global.Show(player);
        }
        else
        {
            global.Show(player);
            own.Show();
        }

        var caption = world.CreatePlayerTextDraw(player, position + new Vector2(30, 75), label, player.Entity);
        caption.Show();
        Created(player).AddRange([own.Entity, global.Entity, caption.Entity]);

        PlayerTextDraw Own()
        {
            var textDraw = world.CreatePlayerTextDraw(player, position + offset, White, player.Entity);
            textDraw.Font = TextDrawFont.DrawSprite;
            textDraw.TextSize = new Vector2(60, 45);
            textDraw.ForeColor = Color.Blue;
            return textDraw;
        }

        TextDraw Global()
        {
            var textDraw = world.CreateTextDraw(position, White, player.Entity);
            textDraw.Font = TextDrawFont.DrawSprite;
            textDraw.TextSize = new Vector2(60, 45);
            textDraw.ForeColor = Color.Red;
            return textDraw;
        }
    }

    private List<EntityId> Created(Player player)
    {
        if (!_created.TryGetValue(player, out var created))
        {
            _created[player] = created = [];
        }

        return created;
    }

    private void Clear(Player player)
    {
        if (!_created.Remove(player, out var created))
        {
            return;
        }

        foreach (var entity in created)
        {
            entities.Destroy(entity);
        }
    }

    // How often a player pressed the button of the board.
    private sealed class ClickScore : Component
    {
        public int Clicks { get; set; }
    }

    private sealed class BoardModel
    {
        public int Count { get; private set; }

        // The library passes the component of the player who clicked.
        public Action<ClickScore> Add => score =>
        {
            Count++;
            score.Clicks++;
            score.NotifyChanged();
            this.NotifyChanged();
        };
    }
}
