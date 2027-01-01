using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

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
    /// Creates a value which is bound to the model, for example <c>ui.Bind(x => x.Area)</c>.
    /// </summary>
    public UiValue<TModel, TValue> Bind<TValue>(Func<TModel, TValue> binding)
    {
        return binding;
    }

    /// <summary>
    /// Adds a filled rectangle. With <paramref name="click" /> it can be clicked, except while <paramref name="enabled" /> is false.
    /// </summary>
    public UiViewBuilder<TModel> Panel(UiValue<TModel, UiRect> rect, UiValue<TModel, Color> color, Func<TModel, bool>? visible = null,
        Action<UiInstance<TModel>>? click = null, Func<TModel, bool>? enabled = null)
    {
        return Add(1, (model, frame) =>
        {
            var primitive = UiPrimitive.Rectangle(frame.Place(rect.Get(model)), color.Get(model), visible?.Invoke(model) ?? true);
            Clickable(frame, model, 0, primitive, enabled?.Invoke(model) ?? true ? click : null);
        });
    }

    /// <summary>
    /// Adds a line of text. The text is hidden while it is empty.
    /// </summary>
    public UiViewBuilder<TModel> Text(UiValue<TModel, UiRect> rect, UiValue<TModel, string> text, UiTextStyle? style = null,
        UiValue<TModel, Color>? color = null, Func<TModel, bool>? visible = null)
    {
        return Text(rect, text, style, color, visible, false);
    }

    /// <summary>
    /// Adds a line of text which is bound to the model, such as <c>ui.Text(rect, x => x.Title)</c>. The text is hidden while
    /// it is empty.
    /// </summary>
    public UiViewBuilder<TModel> Text(UiValue<TModel, UiRect> rect, Func<TModel, string> text, UiTextStyle? style = null,
        UiValue<TModel, Color>? color = null, Func<TModel, bool>? visible = null)
    {
        return Text(rect, Bind(text), style, color, visible);
    }

    // The letter height of a text without one in a view file follows its rectangle, also when that is bound.
    internal UiViewBuilder<TModel> Text(UiValue<TModel, UiRect> rect, UiValue<TModel, string> text, UiTextStyle? style,
        UiValue<TModel, Color>? color, Func<TModel, bool>? visible, bool heightFollowsRect)
    {
        style ??= new UiTextStyle();
        var textColor = color ?? Color.White;

        return Add(1, (model, frame) =>
        {
            var at = frame.Place(rect.Get(model));
            var textStyle = heightFollowsRect ? style with { Height = at.Height } : style;

            frame.Primitives[0] = UiPrimitive.Label(at, text.Get(model), textStyle, textColor.Get(model), visible?.Invoke(model) ?? true);
        });
    }

    /// <summary>
    /// Adds a bar which is filled for the specified fraction between 0 and 1. Without a background the part which is not
    /// filled has the color of the bar at half its brightness.
    /// </summary>
    public UiViewBuilder<TModel> ProgressBar(UiValue<TModel, UiRect> rect, Func<TModel, float> fraction, UiValue<TModel, Color> fill,
        Color? background = null, Func<TModel, bool>? visible = null, UiProgressBarStyle? style = null)
    {
        ArgumentNullException.ThrowIfNull(fraction);
        style ??= new UiProgressBarStyle();

        return Add(3, (model, frame) =>
        {
            var isVisible = visible?.Invoke(model) ?? true;
            var value = fraction(model);
            value = float.IsNaN(value) ? 0 : float.Clamp(value, 0, 1);

            var at = frame.Place(rect.Get(model));
            var color = fill.Get(model);
            var border = style.Border;
            var inner = new UiRect(at.X + border.X, at.Y + border.Y, at.Width - 2 * border.X, at.Height - 2 * border.Y);
            var bordered = border.X > 0 || border.Y > 0;

            // The border lies below the bar as one rectangle, so it also shows through a transparent background.
            frame.Primitives[0] = UiPrimitive.Rectangle(at, style.BorderColor ?? new Color(0, 0, 0, (int)color.A), isVisible && bordered);
            frame.Primitives[1] = UiPrimitive.Rectangle(inner,
                background ?? new Color(color.R / 2, color.G / 2, color.B / 2, (int)color.A), isVisible);
            frame.Primitives[2] = UiPrimitive.Rectangle(Filled(inner, value, style.Direction), color, isVisible);
        });
    }

    private static UiRect Filled(UiRect rect, float fraction, UiProgressDirection direction)
    {
        var width = rect.Width * fraction;
        var height = rect.Height * fraction;

        return direction switch
        {
            UiProgressDirection.Left => rect with { X = rect.X + rect.Width - width, Width = width },
            UiProgressDirection.Up => rect with { Y = rect.Y + rect.Height - height, Height = height },
            UiProgressDirection.Down => rect with { Height = height },
            _ => rect with { Width = width }
        };
    }

    /// <summary>
    /// Adds a clickable rectangle with a caption. The player needs to be selecting text draws to click it. While
    /// <paramref name="enabled" /> is false it cannot be clicked.
    /// </summary>
    public UiViewBuilder<TModel> Button(UiValue<TModel, UiRect> rect, UiValue<TModel, string> caption, Action<UiInstance<TModel>> click,
        UiValue<TModel, Color> background, UiTextStyle? style = null, Func<TModel, bool>? visible = null,
        UiValue<TModel, Color>? captionColor = null, Func<TModel, bool>? enabled = null)
    {
        ArgumentNullException.ThrowIfNull(click);

        style ??= new UiTextStyle { Alignment = TextDrawAlignment.Center };
        var textColor = captionColor ?? Color.White;

        return Add(2, (model, frame) =>
        {
            var isVisible = visible?.Invoke(model) ?? true;
            var at = frame.Place(rect.Get(model));
            var textRect = at with { Y = at.Y + (at.Height - style.Height) / 2, Height = style.Height };
            var action = enabled?.Invoke(model) ?? true ? click : null;

            Clickable(frame, model, 0, UiPrimitive.Rectangle(at, background.Get(model), isVisible), action);
            frame.Primitives[1] = UiPrimitive.Label(textRect, caption.Get(model), style, textColor.Get(model), isVisible);
        });
    }

    /// <summary>
    /// Adds a button of which the caption is bound to the model.
    /// </summary>
    public UiViewBuilder<TModel> Button(UiValue<TModel, UiRect> rect, Func<TModel, string> caption, Action<UiInstance<TModel>> click,
        UiValue<TModel, Color> background, UiTextStyle? style = null, Func<TModel, bool>? visible = null,
        UiValue<TModel, Color>? captionColor = null, Func<TModel, bool>? enabled = null)
    {
        return Button(rect, Bind(caption), click, background, style, visible, captionColor, enabled);
    }

    /// <summary>
    /// Adds a button which uses one text draw instead of two: the caption with a box behind it. The box is less exact than
    /// the background of <c>Button</c>: its size follows from the letters, and the area which can be clicked may not
    /// match it.
    /// </summary>
    public UiViewBuilder<TModel> CompactButton(UiValue<TModel, UiRect> rect, UiValue<TModel, string> caption,
        Action<UiInstance<TModel>> click, UiValue<TModel, Color> background, UiTextStyle? style = null,
        Func<TModel, bool>? visible = null, UiValue<TModel, Color>? captionColor = null, Func<TModel, bool>? enabled = null)
    {
        ArgumentNullException.ThrowIfNull(click);

        style ??= new UiTextStyle { Alignment = TextDrawAlignment.Center };
        var textColor = captionColor ?? Color.White;

        return Add(1, (model, frame) =>
        {
            var primitive = UiPrimitive.BoxLabel(frame.Place(rect.Get(model)), caption.Get(model), style, textColor.Get(model),
                background.Get(model), visible?.Invoke(model) ?? true);

            Clickable(frame, model, 0, primitive, enabled?.Invoke(model) ?? true ? click : null);
        });
    }

    /// <summary>
    /// Adds a compact button of which the caption is bound to the model.
    /// </summary>
    public UiViewBuilder<TModel> CompactButton(UiValue<TModel, UiRect> rect, Func<TModel, string> caption,
        Action<UiInstance<TModel>> click, UiValue<TModel, Color> background, UiTextStyle? style = null,
        Func<TModel, bool>? visible = null, UiValue<TModel, Color>? captionColor = null, Func<TModel, bool>? enabled = null)
    {
        return CompactButton(rect, Bind(caption), click, background, style, visible, captionColor, enabled);
    }

    /// <summary>
    /// Adds a sprite of a texture dictionary, such as <c>"LD_BEAT:chit"</c>. It is hidden while the name is empty.
    /// </summary>
    public UiViewBuilder<TModel> Sprite(UiValue<TModel, UiRect> rect, UiValue<TModel, string> sprite, UiValue<TModel, Color>? color = null,
        Func<TModel, bool>? visible = null, Action<UiInstance<TModel>>? click = null, Func<TModel, bool>? enabled = null)
    {
        var tint = color ?? Color.White;

        return Add(1, (model, frame) =>
        {
            var primitive = UiPrimitive.Sprite(frame.Place(rect.Get(model)), sprite.Get(model), tint.Get(model), visible?.Invoke(model) ?? true);
            Clickable(frame, model, 0, primitive, enabled?.Invoke(model) ?? true ? click : null);
        });
    }

    /// <summary>
    /// Adds a sprite of which the name is bound to the model.
    /// </summary>
    public UiViewBuilder<TModel> Sprite(UiValue<TModel, UiRect> rect, Func<TModel, string> sprite, UiValue<TModel, Color>? color = null,
        Func<TModel, bool>? visible = null, Action<UiInstance<TModel>>? click = null, Func<TModel, bool>? enabled = null)
    {
        return Sprite(rect, Bind(sprite), color, visible, click, enabled);
    }

    /// <summary>
    /// Adds a preview of a 3D model: an object, a skin or a vehicle.
    /// </summary>
    public UiViewBuilder<TModel> PreviewModel(UiValue<TModel, UiRect> rect, UiValue<TModel, int> model, UiPreviewOptions? options = null,
        UiValue<TModel, Color>? color = null, Func<TModel, bool>? visible = null, Action<UiInstance<TModel>>? click = null, Func<TModel, bool>? enabled = null)
    {
        options ??= new UiPreviewOptions();
        var tint = color ?? Color.White;

        return Add(1, (state, frame) =>
        {
            var primitive = UiPrimitive.Preview(frame.Place(rect.Get(state)), model.Get(state), options, tint.Get(state),
                visible?.Invoke(state) ?? true);
            Clickable(frame, state, 0, primitive, enabled?.Invoke(state) ?? true ? click : null);
        });
    }

    /// <summary>
    /// Adds a component: another view with its own model, of which the origin is at <paramref name="position" />.
    /// </summary>
    public UiViewBuilder<TModel> Include<TChild>(UiView<TChild> view, Func<TModel, TChild?> child, UiValue<TModel, Vector2>? position = null,
        Func<TModel, bool>? visible = null) where TChild : class
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(child);
        var at = position ?? Vector2.Zero;

        return Slot(view.PrimitiveCount,
            model => child(model) is { } item ? UiContent.Of(view, item).At(at.Get(model)) : default, visible);
    }

    /// <summary>
    /// Adds a list: a component for each of the first <paramref name="count" /> items.
    /// </summary>
    /// <param name="count">The number of components. Items beyond it are not shown.</param>
    /// <param name="view">The view of an item.</param>
    /// <param name="items">The items.</param>
    /// <param name="position">Where the origin of the component at an index is; by default the items place themselves.</param>
    /// <param name="visible">Whether the list is shown.</param>
    public UiViewBuilder<TModel> Repeat<TItem>(int count, UiView<TItem> view, Func<TModel, IReadOnlyList<TItem>> items,
        Func<int, Vector2>? position = null, Func<TModel, bool>? visible = null) where TItem : class
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentNullException.ThrowIfNull(items);

        for (var i = 0; i < count; i++)
        {
            var index = i;
            Include(view, model => items(model) is var list && index < list.Count ? list[index] : null,
                position?.Invoke(index) ?? Vector2.Zero, visible);
        }

        return this;
    }

    /// <summary>
    /// Adds content which is chosen while the view is shown.
    /// </summary>
    /// <param name="capacity">The number of text draws of the content. What does not fit is not shown.</param>
    /// <param name="content">The content.</param>
    /// <param name="visible">Whether the content is shown.</param>
    /// <param name="interactive">Whether the buttons of the content can be clicked.</param>
    public UiViewBuilder<TModel> Slot(int capacity, Func<TModel, UiContent> content, Func<TModel, bool>? visible = null,
        bool interactive = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        ArgumentNullException.ThrowIfNull(content);

        return Add(capacity, (model, frame) =>
        {
            var shown = visible?.Invoke(model) ?? true ? content(model) : default;

            if (shown.PrimitiveCount > capacity)
            {
                var all = new UiPrimitive[shown.PrimitiveCount];
                var clicks = new Action<UiInstance>?[all.Length];
                shown.Render(frame.Elsewhere(all, clicks));
                all.AsSpan(0, capacity).CopyTo(frame.Primitives);
                clicks.AsSpan(0, capacity).CopyTo(frame.Clicks);
            }
            else
            {
                shown.Render(frame.Slice(0, shown.PrimitiveCount));
            }

            if (!interactive)
            {
                frame.Clicks.Clear();

                foreach (ref var primitive in frame.Primitives)
                {
                    primitive = primitive with { Selectable = false };
                }
            }
        });
    }

    /// <summary>
    /// Marks the elements which are added by <paramref name="add" /> as personal: in a shared view each player has their
    /// own, which is drawn on top of the shared elements. In a view file this is <c>"personal": true</c>.
    /// </summary>
    public UiViewBuilder<TModel> Personal(Action<UiViewBuilder<TModel>> add)
    {
        ArgumentNullException.ThrowIfNull(add);

        var first = _elements.Count;
        add(this);

        for (var i = first; i < _elements.Count; i++)
        {
            var element = _elements[i];
            _elements[i] = new UiElement<TModel>(element.PrimitiveCount, (model, frame) =>
            {
                element.Render(model, frame);

                foreach (ref var primitive in frame.Primitives)
                {
                    primitive = primitive with { Personal = true };
                }
            });
        }

        return this;
    }

    internal UiView<TModel> Build()
    {
        return new UiView<TModel>([.. _elements]);
    }

    private static void Clickable(UiFrame frame, TModel model, int index, UiPrimitive primitive, Action<UiInstance<TModel>>? click)
    {
        frame.Primitives[index] = primitive with { Selectable = click != null };
        frame.Clicks[index] = click == null ? null : root => click(UiInstance<TModel>.For(root, model));
    }

    private UiViewBuilder<TModel> Add(int primitiveCount, Action<TModel, UiFrame> render)
    {
        _elements.Add(new UiElement<TModel>(primitiveCount, render));
        return this;
    }
}
