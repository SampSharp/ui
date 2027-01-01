using System.Reflection;

namespace SampSharp.Entities.Extensions.UI.Editor;

// The elements which are being edited: those of the view, or those of a component which it contains.
internal sealed class EditorScope
{
    private readonly UiPlaceholders? _placeholders;

    private EditorScope(Type model, object sample, string? component, UiRect cell, Func<UiNumber, float> resolve,
        UiPlaceholders? placeholders)
    {
        _placeholders = placeholders;
        Model = model;
        Sample = sample;
        Component = component;
        Cell = cell;
        Resolve = resolve;

        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var properties = model.GetProperties(flags);
        // Actions are only chosen for "click".
        Bindings = $"Properties: {string.Join(" ", properties.Where(x => !IsClick(model, x.PropertyType)).Select(x => $"{{{x.Name}}}"))}";
        ClickMethods = [.. properties.Where(x => IsClick(model, x.PropertyType)).Select(x => x.Name)];
        VisibleBindings = [.. properties.Where(x => x.PropertyType == typeof(bool)).Select(x => $"{{{x.Name}}}")];

        var numeric = properties.FirstOrDefault(x => x.PropertyType == typeof(float) || x.PropertyType == typeof(int));
        NumericBinding = numeric == null ? null : $"{{{numeric.Name}}}";

        ListBindings = [.. properties
            .Where(x => UiDocument.ItemType(x.PropertyType) is { IsValueType: false } item && item != typeof(string))
            .Select(x => $"{{{x.Name}}}")];
    }

    // The lists of which a component can show the items.
    public IReadOnlyList<string> ListBindings { get; }

    public Type Model { get; }

    // The model which the elements show.
    public object Sample { get; }

    // Null for the view itself.
    public string? Component { get; }

    // Where the component is on the screen, for the first item of a list. Empty for the view itself.
    public UiRect Cell { get; }

    // The value of a number for the sample.
    public Func<UiNumber, float> Resolve { get; }

    // What the model offers, to show while editing.
    public string Bindings { get; }

    public string? NumericBinding { get; }

    public IReadOnlyList<string> ClickMethods { get; }

    public IReadOnlyList<string> VisibleBindings { get; }

    public static EditorScope Root<TModel>(TModel sample, UiPlaceholders? placeholders = null) where TModel : class
    {
        return Create(sample, null, default, placeholders);
    }

    // The scope of the component of an "include" or "repeat" element of this scope.
    public EditorScope Enter(UiDocumentElement element, UiRect cell)
    {
        var type = Model;
        object? sample = Sample;

        if (element.Source is ['{', .. var name, '}'])
        {
            var property = Model.GetProperty(name, BindingFlags.Public | BindingFlags.Instance)!;
            type = property.PropertyType;
            sample = _placeholders == null ? property.GetValue(Sample) : UiPlaceholders.Read(property, Sample);
        }

        if (element.Type == "repeat")
        {
            type = UiDocument.ItemType(type)!;
            sample = (sample as System.Collections.IEnumerable)?.Cast<object>().FirstOrDefault();
        }

        sample ??= _placeholders?.Create(type);

        if (sample == null)
        {
            throw new UiDocumentException("The sample model has nothing to show in this component.");
        }

        var method = typeof(EditorScope).GetMethod(nameof(Create), BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(type);

        return (EditorScope)method.Invoke(null, BindingFlags.DoNotWrapExceptions, null, [sample, element.Component, cell, _placeholders], null)!;
    }

    private static EditorScope Create<TModel>(TModel sample, string? component, UiRect cell, UiPlaceholders? placeholders)
        where TModel : class
    {
        return new EditorScope(typeof(TModel), sample, component, cell,
            x => UiDocumentLoader<TModel>.Coordinate(x, placeholders)(sample), placeholders);
    }

    // The same types as the document loader accepts.
    private static bool IsClick(Type model, Type property)
    {
        return (bool)typeof(UiBindings<>).MakeGenericType(model).GetMethod(nameof(UiBindings<object>.IsClick))!.Invoke(null, [property])!;
    }
}
