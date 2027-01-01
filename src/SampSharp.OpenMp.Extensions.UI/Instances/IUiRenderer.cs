namespace SampSharp.Entities.Extensions.UI;

// A view of which a change has to be shown on the next tick.
internal interface IUiRenderer
{
    void Flush();
}
