using System.Globalization;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// A view which is shown to a player.
/// </summary>
/// <typeparam name="TModel">The type of the model.</typeparam>
public sealed class UiInstance<TModel> : UiInstance where TModel : class
{
    // An instance for a component has an owner, the instance of the view which contains it. Only the latter renders.
    private readonly UiInstance? _owner;
    private readonly UiRenderer<TModel>? _renderer;
    private EventHandler? _closed;
    private bool _isClosed;

    internal UiInstance(IUiSurface surface, Player player, EntityId parent, UiView<TModel> view, TModel model,
        UiPart part = UiPart.All) : base(player)
    {
        Model = model;
        _renderer = new UiRenderer<TModel>(new UiPlayerCanvas(surface, player), parent, view, model, part) { Viewer = player };
    }

    private UiInstance(UiInstance owner, TModel model) : base(owner.Player)
    {
        _owner = owner;
        Model = model;
    }

    // The instance which click handlers of a component receive.
    internal static UiInstance<TModel> For(UiInstance root, TModel model)
    {
        return root is UiInstance<TModel> typed && ReferenceEquals(typed.Model, model) ? typed : new UiInstance<TModel>(root, model);
    }

    /// <summary>
    /// Gets the model which provides the values of the view.
    /// </summary>
    public TModel Model { get; }

    /// <inheritdoc />
    public override bool IsClosed => _owner?.IsClosed ?? _isClosed;

    /// <inheritdoc />
    public override event EventHandler? Closed
    {
        add
        {
            if (_owner != null)
            {
                _owner.Closed += value;
            }
            else
            {
                _closed += value;
            }
        }
        remove
        {
            if (_owner != null)
            {
                _owner.Closed -= value;
            }
            else
            {
                _closed -= value;
            }
        }
    }

    // Set by who shows the view.
    internal Action? Detach { get; init; }

    internal Action<string>? Warned { get; init; }

    internal Action<IUiRenderer> Invalidated
    {
        init => _renderer!.Invalidated = value;
    }

    internal Func<CultureInfo?> Culture
    {
        init => _renderer!.Culture = value;
    }

    internal Func<bool>? Needed
    {
        init => _renderer!.Needed = value;
    }

    // The number of text draws which the view holds now.
    internal int TextDraws => _renderer!.TextDraws;

    internal void Open()
    {
        Refresh();
    }

    /// <inheritdoc />
    public override void Refresh()
    {
        ObjectDisposedException.ThrowIf(IsClosed, this);

        if (_owner != null)
        {
            _owner.Refresh();
            return;
        }

        _renderer!.Render();
    }

    /// <inheritdoc />
    public override void Close()
    {
        if (IsClosed)
        {
            return;
        }

        if (_owner != null)
        {
            _owner.Close();
            return;
        }

        _isClosed = true;
        _renderer!.Release();
        Detach?.Invoke();
        _closed?.Invoke(this, EventArgs.Empty);
    }

    internal override void Redraw()
    {
        _renderer?.Invalidate();
    }

    internal override void Click(EntityId element)
    {
        _renderer?.Click(element, this);
    }

    internal override void Warn(string message)
    {
        if (_owner != null)
        {
            _owner.Warn(message);
            return;
        }

        Warned?.Invoke(message);
    }
}
