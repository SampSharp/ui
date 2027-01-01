using SampSharp.Entities.SAMP;
using Shouldly;

namespace SampSharp.Entities.Extensions.UI.Editor.Tests;

internal sealed class FakeDialogs : IDialogService
{
    private Action<object>? _respond;
    private object? _dialog;

    public object? Dialog => _dialog;

    public void Show<TResponse>(Player player, IDialog<TResponse> dialog, Action<TResponse> responseHandler) where TResponse : struct
    {
        _dialog = dialog;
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

        // Tests pick a row of a table in the same way as one of a list.
        if (_dialog is TablistDialog && response is ListDialogResponse list)
        {
            response = new TablistDialogResponse(list.Response, list.ItemIndex, null);
        }

        respond(response);
    }
}
