using System.Globalization;
using System.Reflection;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

internal sealed class UiEditorService(
    IUiSurface surface,
    IDialogService dialogs,
    SampSharpEnvironment environment,
    UiEditorOptions options,
    TimeProvider time,
    IEntityManager entities,
    UiViewLibrary? views = null,
    UiModels? models = null,
    UiService? ui = null) : IUiEditorService
{
    private readonly List<string> _recentColors = [];

    public void Open<TModel>(Player player, string path, TModel sample) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(sample);
        CheckAllowed();

        var json = File.Exists(path) ? File.ReadAllText(path) : null;
        Start(player, new EditorFile(Path.GetFileName(path), x => File.WriteAllText(path, x)), json, sample);
    }

    public void Open(Player player, string view)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentException.ThrowIfNullOrEmpty(view);
        CheckAllowed();

        OpenView(player, view, null);
    }

    public void Browse(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        CheckAllowed();

        var library = Library;
        library.EnsureStore();
        Find(player)?.Close();

        new UiViewBrowser(player, dialogs, library, Models, (view, closed) => OpenView(player, view, closed)).Show();
    }

    private UiViewLibrary Library => views ?? throw new InvalidOperationException("The views of the game mode are not available.");

    private UiModels Models => models ?? throw new InvalidOperationException("The view models of the game mode are not available.");

    private void CheckAllowed()
    {
        if (!options.AllowOutsideDevelopment &&
            !string.Equals(environment.EnvironmentName, Environments.Development, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The UI editor is only allowed in the Development environment.");
        }
    }

    private void OpenView(Player player, string view, Action? closed)
    {
        var library = Library;
        var json = library.ReadJson(view) ?? throw new UiDocumentException($"There is no view \"{view}\".");
        var name = UiDocument.Parse(json).Model;
        var model = Models.Find(name) ??
                    throw new UiDocumentException($"There is no view model '{name}'. Mark the class with [UiModel].");

        var method = typeof(UiEditorService).GetMethod(nameof(Start), BindingFlags.Instance | BindingFlags.NonPublic)!
            .MakeGenericMethod(model);
        Action<string>? write = library.CanWrite(view) ? x => library.Write(view, x) : null;
        var file = new EditorFile(view, write, closed);

        var (sample, placeholders) = Models.CreateSample(model);
        method.Invoke(this, BindingFlags.DoNotWrapExceptions, null, [player, file, json, sample, placeholders], null);
    }

    private void Start<TModel>(Player player, EditorFile file, string? json, TModel sample, UiPlaceholders? placeholders = null)
        where TModel : class
    {
        var document = EditorDocument.Load(json, sample, placeholders, ui == null ? null : () => ui.GetCulture(player),
            views);

        Find(player)?.Close(replaced: true);

        var entity = EntityId.NewEntityId();
        var component = entities.AddComponent<EditorSessionComponent>(entity, player.Entity);
        var session = new EditorSession(player, file, document, surface, dialogs, time, _recentColors, entity,
            () => entities.Destroy(entity));
        component.Session = session;
        session.Open();

        player.SendClientMessage(Color.White, $"Sample data of {typeof(TModel).Name}:");
        foreach (var line in SampleText.Lines(sample))
        {
            player.SendClientMessage(Color.White, line);
        }
    }

    public void Close(Player player)
    {
        Find(player)?.Close();
    }

    public EditorSession? Find(Player player)
    {
        return entities.GetComponentInChildren<EditorSessionComponent>(player.Entity)?.Session;
    }

    public void Tick()
    {
        foreach (var component in entities.GetComponents<EditorSessionComponent>())
        {
            component.Session?.Tick();
        }
    }
}
