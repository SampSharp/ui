namespace SampSharp.Entities.SAMP.UI;

// An element always renders the same number of primitives; hidden ones are marked invisible. This keeps the
// primitives of a view at a fixed index, which is what updates and clicks rely on.
internal sealed class UiElement<TModel>(int primitiveCount, Action<TModel, Span<UiPrimitive>> render, Action<UiInstance<TModel>>? click = null) where TModel : class
{
    public int PrimitiveCount => primitiveCount;

    public Action<UiInstance<TModel>>? Click => click;

    public void Render(TModel model, Span<UiPrimitive> target)
    {
        render(model, target);
    }
}
