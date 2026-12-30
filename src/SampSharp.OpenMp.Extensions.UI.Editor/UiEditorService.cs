namespace SampSharp.Entities.SAMP.UI.Editor;

internal sealed class UiEditorService(
    IUiSurface surface,
    IDialogService dialogs,
    SampSharpEnvironment environment,
    UiEditorOptions options,
    TimeProvider time) : IUiEditorService
{
    private readonly Dictionary<Player, EditorSession> _sessions = [];
    private readonly List<string> _recentColors = [];

    public void Open<TModel>(Player player, string path, TModel sample) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(sample);

        if (!options.AllowOutsideDevelopment &&
            !string.Equals(environment.EnvironmentName, Environments.Development, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The UI editor is only allowed in the Development environment.");
        }

        var json = File.Exists(path) ? File.ReadAllText(path) : null;
        var document = EditorDocument.Load(json, sample);

        Find(player)?.Close(replaced: true);

        var session = new EditorSession(player, path, document, surface, dialogs, time, _recentColors,
            x => _sessions.Remove(x.Player));
        _sessions[player] = session;
        session.Open();
    }

    public void Close(Player player)
    {
        if (_sessions.TryGetValue(player, out var session))
        {
            session.Close();
        }
    }

    public EditorSession? Find(Player player)
    {
        return _sessions.GetValueOrDefault(player);
    }

    public void Tick()
    {
        foreach (var session in _sessions.Values.ToArray())
        {
            session.Tick();
        }
    }
}
