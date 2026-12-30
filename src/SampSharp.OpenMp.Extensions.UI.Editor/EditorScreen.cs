namespace SampSharp.Entities.SAMP.UI.Editor;

// Everything the editor draws for a player: primitives in drawing order, each with an optional click action.
internal sealed class EditorScreen(IUiSurface surface, Player player)
{
    private IReadOnlyList<IUiHandle> _handles = [];
    private UiPrimitive[] _rendered = [];
    private Action?[] _actions = [];

    public void Render(IReadOnlyList<(UiPrimitive Primitive, Action? Click)> items)
    {
        if (items.Count != _handles.Count)
        {
            // New text draws, as the drawing order depends on their IDs.
            Destroy();
            _handles = surface.Create(player, items.Count);
        }

        for (var i = 0; i < items.Count; i++)
        {
            UiPrimitive? previous = i < _rendered.Length ? _rendered[i] : null;

            if (previous != items[i].Primitive)
            {
                _handles[i].Apply(items[i].Primitive, previous);
            }
        }

        _rendered = [.. items.Select(x => x.Primitive)];
        _actions = [.. items.Select(x => x.Click)];
    }

    public bool Click(EntityId element)
    {
        for (var i = 0; i < _handles.Count; i++)
        {
            if (_handles[i].Id == element)
            {
                _actions[i]?.Invoke();
                return true;
            }
        }

        return false;
    }

    public void Destroy()
    {
        foreach (var handle in _handles)
        {
            handle.Destroy();
        }

        _handles = [];
        _rendered = [];
        _actions = [];
    }
}
