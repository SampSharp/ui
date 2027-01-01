namespace SampSharp.Entities.Extensions.UI;

// An element always renders the same number of primitives; hidden ones are marked invisible. This keeps the
// primitives of a view at a fixed index, which is what updates and clicks rely on.
internal sealed class UiElement<TModel>(int primitiveCount, Action<TModel, UiFrame> render) where TModel : class
{
    public int PrimitiveCount => primitiveCount;

    public void Render(TModel model, UiFrame frame)
    {
        render(model, frame);
    }
}
