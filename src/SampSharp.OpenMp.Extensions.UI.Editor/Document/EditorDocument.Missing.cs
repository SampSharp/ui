using System.Reflection;
using System.Text.RegularExpressions;

namespace SampSharp.Entities.Extensions.UI.Editor;

// Adding a component which needs something that the model does not have.
internal sealed partial class EditorDocument
{
    // Adds an element which shows a component. Each value of the component which refers to something that the model lacks
    // becomes a parameter, which is left empty for this element. Returns what is lacking.
    public IReadOnlyList<string> AddComponentUse(UiDocumentElement use)
    {
        var scope = Scope.Enter(use, default);
        var missing = new List<string>();

        ChangeDocument(document =>
        {
            ElementsOf(document).Add(use);
            document.AddShared(ReadShared);
            LeaveEmpty(document.Components![use.Component!], use, scope, missing);
        });

        return [.. missing.Distinct()];
    }

    private static void LeaveEmpty(UiDocumentComponent component, UiDocumentElement use, EditorScope scope, List<string> missing)
    {
        foreach (var element in component.Elements)
        {
            foreach (var (property, value) in Properties(element))
            {
                if (value == null || !_parameterProperties.Contains(property))
                {
                    continue;
                }

                var parameter = WholeParameter().Match(value) is { Success: true } match ? match.Groups[1].Value : null;
                var effective = parameter == null
                    ? value
                    : use.Parameters?.GetValueOrDefault(parameter) ?? component.Parameters?.GetValueOrDefault(parameter);
                var lacking = effective == null ? [] : Lacking(property, effective, scope).ToArray();

                if (lacking.Length == 0)
                {
                    continue;
                }

                missing.AddRange(lacking);

                if (parameter == null)
                {
                    // The default keeps the component as it was for the other elements which show it.
                    var parameters = component.Parameters ??= [];
                    parameter = property;

                    for (var i = 2; !parameters.TryAdd(parameter, value); i++)
                    {
                        parameter = $"{property}{i}";
                    }

                    Apply(element, property, $"{{${parameter}}}");
                }

                use.Parameters = new Dictionary<string, string>(use.Parameters ?? []) { [parameter] = string.Empty };
            }
        }
    }

    private static IEnumerable<string> Lacking(string property, string value, EditorScope scope)
    {
        if (property == "click")
        {
            return value.Length == 0 || scope.ClickMethods.Contains(value) ? [] : [value];
        }

        return Binding().Matches(value)
            .Select(x => x.Groups[1].Value)
            .Where(x => scope.Model.GetProperty(x, BindingFlags.Public | BindingFlags.Instance) == null);
    }

    [GeneratedRegex(@"^\{\$(\w+)\}$")]
    private static partial Regex WholeParameter();

    // The property in a binding such as "{Name}" or "{Health:0}", but not in the literal "{{".
    [GeneratedRegex(@"(?<!\{)\{([A-Za-z_]\w*)(?=[:}.])")]
    private static partial Regex Binding();
}
