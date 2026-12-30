using System.Globalization;
using System.Reflection;
using System.Text;

namespace SampSharp.Entities.SAMP.UI;

// Turns the strings of a view file into bindings to members of the model. Names are checked when the file is loaded.
internal static class UiBindings<TModel> where TModel : class
{
    // A text with placeholders such as "Health: {Health:0}". Braces are escaped by doubling them.
    public static Func<TModel, string> Text(string template)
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
                parts.Add(model => string.Format(CultureInfo.CurrentCulture, format, property.GetValue(model)));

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
    public static Func<TModel, TValue> Value<TValue>(string expression, Func<object, TValue> convert, params Type[] types)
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

        return model => convert(property.GetValue(model) ?? throw new InvalidOperationException($"Property '{property.Name}' is null."));
    }

    public static Action<UiInstance<TModel>> Click(string name)
    {
        var methods = typeof(TModel).GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(x => x.Name == name)
            .ToArray();

        if (methods.Length != 1)
        {
            throw new UiDocumentException($"'{typeof(TModel).Name}' must have exactly one public method '{name}'.");
        }

        var method = methods[0];
        var parameters = method.GetParameters().Select(x => x.ParameterType).ToArray();

        if (parameters.Length > 1 || parameters.Any(x => x != typeof(Player) && !x.IsAssignableFrom(typeof(UiInstance<TModel>))))
        {
            throw new UiDocumentException($"Method '{name}' may only have a parameter of type Player or UiInstance.");
        }

        return instance =>
        {
            object[] arguments = parameters.Length == 0
                ? []
                : [parameters[0] == typeof(Player) ? instance.Player : instance];

            method.Invoke(instance.Model, BindingFlags.DoNotWrapExceptions, null, arguments, null);
        };
    }

    private static PropertyInfo Property(string name)
    {
        var property = typeof(TModel).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        return property?.GetMethod?.IsPublic == true
            ? property
            : throw new UiDocumentException($"'{typeof(TModel).Name}' has no public property '{name}'.");
    }
}
