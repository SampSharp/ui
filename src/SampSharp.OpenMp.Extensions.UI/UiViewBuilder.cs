namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// Adds elements to a view.
/// </summary>
/// <typeparam name="TModel">The type of the model.</typeparam>
public sealed class UiViewBuilder<TModel> where TModel : class
{
    private readonly List<UiElement<TModel>> _elements = [];
    private Func<TModel, UiRect>? _nextRect;
    private bool _nextHeightFollowsRect;

    internal UiViewBuilder()
    {
    }

    /// <summary>
    /// Adds a filled rectangle.
    /// </summary>
    public UiViewBuilder<TModel> Panel(UiRect rect, UiValue<TModel, Color> color, Func<TModel, bool>? visible = null)
    {
        var area = Area(rect);

        _elements.Add(new UiElement<TModel>(1,
            (model, target) => target[0] = UiPrimitive.Rectangle(area.Get(model), color.Get(model), visible?.Invoke(model) ?? true)));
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
        var heightFollowsRect = _nextHeightFollowsRect;
        var area = Area(rect);

        _elements.Add(new UiElement<TModel>(1, (model, target) =>
        {
            var at = area.Get(model);
            var textStyle = heightFollowsRect ? style with { Height = at.Height } : style;

            target[0] = UiPrimitive.Label(at, text.Get(model), textStyle, textColor.Get(model), visible?.Invoke(model) ?? true);
        }));
        return this;
    }

    /// <summary>
    /// Adds a bar which is filled from the left for the specified fraction between 0 and 1.
    /// </summary>
    public UiViewBuilder<TModel> ProgressBar(UiRect rect, Func<TModel, float> fraction, UiValue<TModel, Color> fill, Color background,
        Func<TModel, bool>? visible = null)
    {
        ArgumentNullException.ThrowIfNull(fraction);
        var area = Area(rect);

        _elements.Add(new UiElement<TModel>(2, (model, target) =>
        {
            var isVisible = visible?.Invoke(model) ?? true;
            var value = fraction(model);
            value = float.IsNaN(value) ? 0 : float.Clamp(value, 0, 1);

            var at = area.Get(model);
            target[0] = UiPrimitive.Rectangle(at, background, isVisible);
            target[1] = UiPrimitive.Rectangle(at with { Width = at.Width * value }, fill.Get(model), isVisible);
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
        var area = Area(rect);

        _elements.Add(new UiElement<TModel>(2, (model, target) =>
        {
            var isVisible = visible?.Invoke(model) ?? true;

            var at = area.Get(model);
            var textRect = at with { Y = at.Y + (at.Height - style.Height) / 2, Height = style.Height };

            target[0] = UiPrimitive.Rectangle(at, background.Get(model), isVisible, selectable: true);
            target[1] = UiPrimitive.Label(textRect, caption.Get(model), style, Color.White, isVisible);
        }, click));
        return this;
    }

    /// <summary>
    /// Adds a sprite of a texture dictionary, such as <c>"LD_BEAT:chit"</c>. It is hidden while the name is empty.
    /// </summary>
    public UiViewBuilder<TModel> Sprite(UiRect rect, UiValue<TModel, string> sprite, UiValue<TModel, Color>? color = null,
        Func<TModel, bool>? visible = null)
    {
        var tint = color ?? Color.White;
        var area = Area(rect);

        _elements.Add(new UiElement<TModel>(1,
            (model, target) => target[0] = UiPrimitive.Sprite(area.Get(model), sprite.Get(model), tint.Get(model), visible?.Invoke(model) ?? true)));
        return this;
    }

    /// <summary>
    /// Adds a preview of a 3D model: an object, a skin or a vehicle.
    /// </summary>
    public UiViewBuilder<TModel> PreviewModel(UiRect rect, UiValue<TModel, int> model, UiPreviewOptions? options = null,
        UiValue<TModel, Color>? color = null, Func<TModel, bool>? visible = null)
    {
        options ??= new UiPreviewOptions();
        var tint = color ?? Color.White;
        var area = Area(rect);

        _elements.Add(new UiElement<TModel>(1,
            (state, target) => target[0] =
                UiPrimitive.Preview(area.Get(state), model.Get(state), options, tint.Get(state), visible?.Invoke(state) ?? true)));
        return this;
    }

    // Binds the rectangle of the next element to the model, in which case the rectangle passed to it is ignored.
    internal void BindNextRect(Func<TModel, UiRect>? rect, bool heightFollowsRect)
    {
        _nextRect = rect;
        _nextHeightFollowsRect = heightFollowsRect;
    }

    private UiValue<TModel, UiRect> Area(UiRect rect)
    {
        var bound = _nextRect;
        _nextRect = null;
        _nextHeightFollowsRect = false;

        return bound == null ? rect : bound;
    }

    internal UiView<TModel> Build()
    {
        return new UiView<TModel>([.. _elements]);
    }
}
