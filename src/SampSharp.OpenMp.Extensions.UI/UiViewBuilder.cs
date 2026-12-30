namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// Adds elements to a view.
/// </summary>
/// <typeparam name="TModel">The type of the model.</typeparam>
public sealed class UiViewBuilder<TModel> where TModel : class
{
    private readonly List<UiElement<TModel>> _elements = [];

    internal UiViewBuilder()
    {
    }

    /// <summary>
    /// Adds a filled rectangle.
    /// </summary>
    public UiViewBuilder<TModel> Panel(UiRect rect, UiValue<TModel, Color> color, Func<TModel, bool>? visible = null)
    {
        _elements.Add(new UiElement<TModel>(1,
            (model, target) => target[0] = UiPrimitive.Rectangle(rect, color.Get(model), visible?.Invoke(model) ?? true)));
        return this;
    }

    /// <summary>
    /// Adds a line of text. The text is hidden while it is empty.
    /// </summary>
    public UiViewBuilder<TModel> Text(UiRect rect, UiValue<TModel, string> text, UiTextStyle? style = null,
        UiValue<TModel, Color>? color = null, Func<TModel, bool>? visible = null)
    {
        style ??= new UiTextStyle();
        var textColor = color ?? Color.White;

        _elements.Add(new UiElement<TModel>(1,
            (model, target) => target[0] = UiPrimitive.Label(rect, text.Get(model), style, textColor.Get(model), visible?.Invoke(model) ?? true)));
        return this;
    }

    /// <summary>
    /// Adds a bar which is filled from the left for the specified fraction between 0 and 1.
    /// </summary>
    public UiViewBuilder<TModel> ProgressBar(UiRect rect, Func<TModel, float> fraction, UiValue<TModel, Color> fill, Color background,
        Func<TModel, bool>? visible = null)
    {
        ArgumentNullException.ThrowIfNull(fraction);

        _elements.Add(new UiElement<TModel>(2, (model, target) =>
        {
            var isVisible = visible?.Invoke(model) ?? true;
            var value = fraction(model);
            value = float.IsNaN(value) ? 0 : float.Clamp(value, 0, 1);

            target[0] = UiPrimitive.Rectangle(rect, background, isVisible);
            target[1] = UiPrimitive.Rectangle(rect with { Width = rect.Width * value }, fill.Get(model), isVisible);
        }));
        return this;
    }

    /// <summary>
    /// Adds a clickable rectangle with a caption. The player needs to be selecting text draws to click it.
    /// </summary>
    public UiViewBuilder<TModel> Button(UiRect rect, UiValue<TModel, string> caption, Action<UiInstance<TModel>> click,
        UiValue<TModel, Color> background, UiTextStyle? style = null, Func<TModel, bool>? visible = null)
    {
        ArgumentNullException.ThrowIfNull(click);

        style ??= new UiTextStyle { Alignment = TextDrawAlignment.Center };
        var textRect = rect with { Y = rect.Y + (rect.Height - style.Height) / 2, Height = style.Height };

        _elements.Add(new UiElement<TModel>(2, (model, target) =>
        {
            var isVisible = visible?.Invoke(model) ?? true;

            target[0] = UiPrimitive.Rectangle(rect, background.Get(model), isVisible, selectable: true);
            target[1] = UiPrimitive.Label(textRect, caption.Get(model), style, Color.White, isVisible);
        }, click));
        return this;
    }

    internal UiView<TModel> Build()
    {
        return new UiView<TModel>([.. _elements]);
    }
}
