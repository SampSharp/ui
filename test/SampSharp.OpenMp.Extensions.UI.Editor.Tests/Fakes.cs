using Shouldly;

namespace SampSharp.Entities.SAMP.UI.Editor.Tests;

internal sealed class FakeDialogs : IDialogService
{
    private Action<object>? _respond;

    public void Show<TResponse>(Player player, IDialog<TResponse> dialog, Action<TResponse> responseHandler) where TResponse : struct
    {
        _respond = x => responseHandler((TResponse)x);
    }

    public Task<TResponse> ShowAsync<TResponse>(Player player, IDialog<TResponse> dialog) where TResponse : struct
    {
        throw new NotSupportedException();
    }

    public void Respond(object response)
    {
        var respond = _respond.ShouldNotBeNull();
        _respond = null;
        respond(response);
    }
}

internal sealed class FakeSurface : IUiSurface
{
    public List<FakeHandle> Handles { get; } = [];

    public IReadOnlyList<IUiHandle> Create(Player player, int count)
    {
        var created = Enumerable.Range(0, count).Select(_ => new FakeHandle()).ToList();
        Handles.AddRange(created);
        return created;
    }
}

internal sealed class FakeHandle : IUiHandle
{
    public EntityId Id { get; } = EntityId.NewEntityId();

    public List<UiPrimitive> Applied { get; } = [];

    public bool Destroyed { get; private set; }

    public void Apply(in UiPrimitive state, UiPrimitive? previous)
    {
        Applied.Add(state);
    }

    public void Destroy()
    {
        Destroyed = true;
    }
}
