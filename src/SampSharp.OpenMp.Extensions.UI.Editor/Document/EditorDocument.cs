using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.Extensions.UI.Editor;

// The document being edited, with its history.
internal sealed partial class EditorDocument
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly Func<UiDocument, UiPrimitive[]> _render;
    private UiDocument _document;

    // The history of this session. A group of changes, such as a held movement key, is undone at once.
    private readonly Stack<UiDocument> _undo = new();
    private readonly Stack<UiDocument> _redo = new();
    private UiDocument _saved;
    private bool _grouping;
    private bool _grouped;
    private bool _previewing;

    // The view, and the components which were opened from it.
    private readonly Stack<EditorScope> _scopes = new();

    private EditorDocument(UiDocument document, Func<UiDocument, UiPrimitive[]> render, EditorScope root,
        UiViewLibrary? library)
    {
        _library = library;
        document.AddShared(ReadShared);

        _scopes.Push(root);
        _document = document;
        _saved = document;
        _render = render;
        Preview = render(document);
    }

    public IReadOnlyList<UiDocumentElement> Elements => ElementsOf(_document);

    public EditorScope Scope => _scopes.Peek();

    // What the model offers, to show while editing.
    public string Bindings => Scope.Bindings;

    public string? NumericBinding => Scope.NumericBinding;

    public string? ClickMethod => ClickMethods.Count == 0 ? null : ClickMethods[0];

    public IReadOnlyList<string> ClickMethods => Scope.ClickMethods;

    public IReadOnlyList<string> VisibleBindings => Scope.VisibleBindings;

    public UiPrimitive[] Preview { get; private set; }

    public bool IsModified => !ReferenceEquals(_document, _saved);

    // In a component only the changes which were made in it can be undone, so that it cannot disappear.
    private readonly Stack<int> _floors = new();

    public bool CanUndo => _undo.Count > (_floors.Count == 0 ? 0 : _floors.Peek());

    public bool CanRedo => _redo.Count > 0;

    public static EditorDocument Load<TModel>(string? json, TModel sample, UiPlaceholders? placeholders = null,
        Func<CultureInfo>? culture = null, UiViewLibrary? library = null) where TModel : class
    {
        var document = json == null ? new UiDocument { Model = typeof(TModel).FullName } : UiDocument.Parse(json);

        return new EditorDocument(document, x =>
            {
                using var _ = new UiCulture(culture?.Invoke());
                return UiDocumentLoader<TModel>.Load(x, placeholders).Render(sample);
            },
            EditorScope.Root(sample, placeholders), library);
    }

    // Edits the component of an element, until Leave.
    public void Enter(int index)
    {
        var element = Elements[index];
        _scopes.Push(Scope.Enter(element, RectOf(element)));
        _floors.Push(_undo.Count);
        _redo.Clear();
        EndGroup();
    }

    public void Leave()
    {
        _scopes.Pop();
        _floors.Pop();
        EndGroup();
    }

    // Where the element is on the screen for the sample model.
    public UiRect RectOf(UiDocumentElement element)
    {
        var rect = LocalRectOf(element);
        return rect with { X = rect.X + Scope.Cell.X, Y = rect.Y + Scope.Cell.Y };
    }

    // As in the file: relative to the component which contains the element.
    public UiRect LocalRectOf(UiDocumentElement element)
    {
        var resolve = Scope.Resolve;

        return element.Rect is [var x, var y, var width, var height]
            ? new UiRect(resolve(x), resolve(y), resolve(width), resolve(height))
            : default;
    }

    private List<UiDocumentElement> ElementsOf(UiDocument document)
    {
        return Scope.Component is { } name ? document.Components![name].Elements : document.Elements;
    }

    // Changes the elements which are being edited.
    public void Change(Action<List<UiDocumentElement>> change)
    {
        ChangeDocument(x => change(ElementsOf(x)));
    }

    // Applies a change to a copy, which replaces the document only if it is valid.
    private void ChangeDocument(Action<UiDocument> change)
    {
        var before = State(_document);
        var copy = Clone(_document);
        change(copy);
        copy.AddShared(ReadShared);

        var preview = _render(copy);
        if (State(copy) == before)
        {
            return;
        }

        var previous = _document;
        _document = copy;
        Preview = preview;

        if (_previewing)
        {
            return;
        }

        if (!_grouping || !_grouped)
        {
            _undo.Push(previous);
        }

        _grouped = _grouping;
        _redo.Clear();
    }

    public void BeginGroup()
    {
        _grouping = true;
        _grouped = false;
    }

    public void EndGroup()
    {
        _grouping = false;
        _grouped = false;
    }

    public void Undo()
    {
        if (CanUndo)
        {
            Restore(_undo, _redo);
        }
    }

    public void Redo()
    {
        Restore(_redo, _undo);
    }

    private void Restore(Stack<UiDocument> from, Stack<UiDocument> to)
    {
        EndGroup();

        if (from.TryPop(out var document))
        {
            to.Push(_document);
            _document = document;
            Preview = _render(document);
        }
    }

    public void MarkSaved()
    {
        _saved = _document;
    }
}
