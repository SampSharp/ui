using System.Globalization;
using System.Reflection;
using System.Text;

namespace SampSharp.Entities.SAMP.UI;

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
                var property = Property(placeholder[0]);
                var format = placeholder.Length > 1 ? $"{{0:{placeholder[1]}}}" : "{0}";
                parts.Add(model =>
                {
                    if (placeholders == null)
                    {
                        return string.Format(CultureInfo.CurrentCulture, format, property.GetValue(model));
                    }

                    var value = UiPlaceholders.Read(property, model);
                    return value is null or "" ? $"{{{property.Name}}}" : string.Format(CultureInfo.CurrentCulture, format, value);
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

        var property = Property(expression[1..^1]);
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

        if (!types.Contains(type))
        {
            throw new UiDocumentException($"Property '{property.Name}' of '{typeof(TModel).Name}' cannot be used here.");
        }

        if (placeholders != null)
        {
            // A color which was never set is transparent, which would hide the element.
            return model => convert(UiPlaceholders.Read(property, model) switch
            {
                null or Color { A: 0 } when type == typeof(Color) => Color.White,
                null => Activator.CreateInstance(type)!,
                var value => value
            });
        }

        return model => convert(property.GetValue(model) ?? throw new InvalidOperationException($"Property '{property.Name}' is null."));
    }

    // A property with an action. The element cannot be clicked while it is null.
    public static (Action<UiInstance<TModel>> Click, Func<TModel, bool> Available) Click(string name)
    {
        var property = Property(name);

        if (!IsClick(property.PropertyType))
        {
            throw new UiDocumentException($"Property '{name}' of '{typeof(TModel).Name}' is not an Action, Action<Player> or Action<UiInstance>.");
        }

        return (instance =>
        {
            switch (property.GetValue(instance.Model))
            {
                case Action action:
                    action();
                    break;
                case Action<UiInstance<TModel>> action:
                    action(instance);
                    break;
                case Action<Player> action:
                    action(instance.Player);
                    break;
            }
        }, model => property.GetValue(model) != null);
    }

    public static bool IsClick(Type type)
    {
        return type == typeof(Action) || type == typeof(Action<Player>) ||
               (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Action<>) &&
                type.IsAssignableTo(typeof(Action<UiInstance<TModel>>)));
    }

    public static PropertyInfo Property(string name)
    {
        var property = typeof(TModel).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        return property?.GetMethod?.IsPublic == true
            ? property
            : throw new UiDocumentException($"'{typeof(TModel).Name}' has no public property '{name}'.");
    }
}
