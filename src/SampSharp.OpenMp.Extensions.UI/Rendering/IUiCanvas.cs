namespace SampSharp.Entities.Extensions.UI;

// Where one view takes its text draws from: those of a player, or global ones.
internal interface IUiCanvas
{
    // A text draw which is drawn on top of those with an order up to "above", or null if there is none left there.
    IUiHandle? TryCreate(EntityId parent, int above);
}
