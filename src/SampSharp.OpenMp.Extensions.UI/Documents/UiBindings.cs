using System.Globalization;
using System.Reflection;
using System.Text;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// Turns the strings of a view file into bindings to members of the model. Names are checked when the file is loaded.
internal static class UiBindings<TModel> where TModel : class
{
    // A text with placeholders such as "Health: {Health:0}". Braces are escaped by doubling them.
    public static Func<TModel, string> Text(string template, UiPlaceholders? placeholders = null)
    {
        var parts = new List<Func<TModel, string>>();
        var literal = new StringBuilder();

        for (var i = 0; i < template.Length; i++)
        {
            var c = template[i];

            if (c is '{' or '}' && i + 1 < template.Length && template[i + 1] == c)
            {
                literal.Append(c);
                i++;
            }
            else if (c == '{')
            {
                var end = template.IndexOf('}', i);
                if (end < 0)
                {
                    throw new UiDocumentException($"Missing '}}' in \"{template}\".");
                }

                AddLiteral();

                var placeholder = template[(i + 1)..end].Split(':', 2);
                var name = placeholder[0];
                var (_, read) = Member(name, placeholders);
                var format = placeholder.Length > 1 ? $"{{0:{placeholder[1]}}}" : "{0}";
                parts.Add(model =>
                {
                    var value = read(model);

                    if (placeholders == null)
                    {
                        // A player without the component sees nothing of it.
                        return value == null && name.Contains('.') ? "" : string.Format(CultureInfo.CurrentCulture, format, value);
                    }

                    return value is null or "" ? $"{{{name}}}" : string.Format(CultureInfo.CurrentCulture, format, value);
                });

                i = end;
            }
            else if (c == '}')
            {
                throw new UiDocumentException($"Unexpected '}}' in \"{template}\".");
            }
            else
            {
                literal.Append(c);
            }
        }

        AddLiteral();

        return model => string.Concat(parts.Select(x => x(model)));

        void AddLiteral()
        {
            if (literal.Length > 0)
            {
                var value = literal.ToString();
                parts.Add(_ => value);
                literal.Clear();
            }
        }
    }

    // A value such as "{Health}".
    public static Func<TModel, TValue> Value<TValue>(string expression, Func<object, TValue> convert,
        UiPlaceholders? placeholders, params Type[] types)
    {
        if (expression.Length < 3 || expression[0] != '{' || expression[^1] != '}')
        {
            throw new UiDocumentException($"Expected a binding such as \"{{Name}}\" instead of \"{expression}\".");
        }

        var name = expression[1..^1];
        var (property, read) = Member(name, placeholders);
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

        if (!types.Contains(type))
        {
            throw new UiDocumentException($"Property '{property.Name}' of '{typeof(TModel).Name}' cannot be used here.");
        }

        if (placeholders != null)
        {
            // A color which was never set is transparent, which would hide the element.
            return model => convert(read(model) switch
            {
                null or Color { A: 0 } when type == typeof(Color) => Color.White,
                null => Activator.CreateInstance(type)!,
                var value => value
            });
        }

        return model => convert(read(model) ?? (name.Contains('.')
            ? Activator.CreateInstance(type)!
            : throw new InvalidOperationException($"Property '{property.Name}' is null.")));
    }

    // A property of the model, or with a dot one of a component of the player who looks.
    private static (PropertyInfo Property, Func<TModel, object?> Read) Member(string name, UiPlaceholders? placeholders)
    {
        if (name.Contains('.'))
        {
            var (member, find) = UiComponentBinding.Parse(name);
            var readMember = UiPropertyGetter.Create(member);
            return (member, _ => find() is { } component ? readMember(component) : null);
        }

        var property = Property(name);
        if (placeholders != null)
        {
            return (property, model => UiPlaceholders.Read(property, model));
        }

        var get = UiPropertyGetter.Create(property);
        return (property, model => get(model));
    }

    private static readonly MethodInfo _invokeWithComponent =
        typeof(UiBindings<TModel>).GetMethod(nameof(InvokeWithComponent), BindingFlags.NonPublic | BindingFlags.Static)!;

    // A property with an action. The element cannot be clicked while it is null.
    public static (Action<UiInstance<TModel>> Click, Func<TModel, bool> Available) Click(string name)
    {
        var property = Property(name);

        if (!IsClick(property.PropertyType))
        {
            throw new UiDocumentException($"Property '{name}' of '{typeof(TModel).Name}' is not an Action, Action<UiInstance> or an Action of a component of the player.");
        }

        var component = ComponentOf(property.PropertyType);
        var withComponent = component == null
            ? null
            : _invokeWithComponent.MakeGenericMethod(component).CreateDelegate<Action<Delegate, UiInstance>>();

        var read = UiPropertyGetter.Create(property);

        return (instance =>
        {
            switch (read(instance.Model))
            {
                case Action action:
                    action();
                    break;
                case Action<UiInstance<TModel>> action:
                    action(instance);
                    break;
                case Delegate action:
                    withComponent?.Invoke(action, instance);
                    break;
            }
        }, model => read(model) != null);
    }

    public static bool IsClick(Type type)
    {
        return type == typeof(Action) || ComponentOf(type) != null ||
               (IsGenericAction(type) && type.IsAssignableTo(typeof(Action<UiInstance<TModel>>)));
    }

    private static bool IsGenericAction(Type type)
    {
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Action<>);
    }

    // The component of an Action of a component, such as Action<Player>.
    private static Type? ComponentOf(Type type)
    {
        return IsGenericAction(type) && type.GetGenericArguments()[0].IsAssignableTo(typeof(Component))
            ? type.GetGenericArguments()[0]
            : null;
    }

    private static void InvokeWithComponent<TComponent>(Delegate action, UiInstance instance) where TComponent : Component
    {
        if ((instance.Player as TComponent ?? instance.Player.GetComponent<TComponent>()) is { } component)
        {
            ((Action<TComponent>)action)(component);
        }
        else
        {
            instance.Warn($"A click was ignored: player {instance.Player.Entity} has no {typeof(TComponent).Name} component.");
        }
    }

    public static PropertyInfo Property(string name)
    {
        var property = typeof(TModel).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        return property?.GetMethod?.IsPublic == true
            ? property
            : throw new UiDocumentException($"'{typeof(TModel).Name}' has no public property '{name}'.");
    }
}
