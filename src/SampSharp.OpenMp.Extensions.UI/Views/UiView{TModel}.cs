namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// The definition of a user interface. A view holds no state per player, so a single instance can be shared.
/// </summary>
/// <typeparam name="TModel">The type of the model which provides the values of the view.</typeparam>
public sealed class UiView<TModel> where TModel : class
{
    private readonly UiElement<TModel>[] _elements;

    internal UiView(UiElement<TModel>[] elements)
    {
        _elements = elements;
        PrimitiveCount = elements.Sum(e => e.PrimitiveCount);
    }

    internal int PrimitiveCount { get; }

    internal UiPrimitive[] Render(TModel model)
    {
        var result = new UiPrimitive[PrimitiveCount];
        Render(model, new UiFrame(result, new Action<UiInstance>?[PrimitiveCount], default, null));
        return result;
    }

    internal void Render(TModel model, UiFrame frame)
    {
        var offset = 0;

        foreach (var element in _elements)
        {
            element.Render(model, frame.Slice(offset, element.PrimitiveCount));
            offset += element.PrimitiveCount;
        }
    }
}
