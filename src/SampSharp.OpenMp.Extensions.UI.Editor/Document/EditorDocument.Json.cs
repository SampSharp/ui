using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.Extensions.UI.Editor;

// Writing the file.
internal sealed partial class EditorDocument
{
    // One element per line, which keeps the file readable and the differences small. Comments are not preserved.
    public string ToJson()
    {
        return ToJson(_document);
    }

    private static string ToJson(UiDocument document)
    {
        var result = new StringBuilder("{\n");

        if (document.Model != null)
        {
            result.Append("  \"model\": ").Append(JsonSerializer.Serialize(document.Model, _options)).Append(",\n");
        }

        result.Append("  \"elements\": [");
        AppendElements(result, document.Elements, "    ");
        result.Append("\n  ]");

        // Those in files of their own are not part of the view file.
        var components = document.Components?.Where(x => !document.Shared.Contains(x.Key)).ToList();

        if (components is { Count: > 0 })
        {
            result.Append(",\n  \"components\": {");
            var separator = string.Empty;

            foreach (var (name, component) in components)
            {
                result.Append(separator).Append("\n    ").Append(JsonSerializer.Serialize(name, _options)).Append(": {\n      ");

                if (component.Parameters is { Count: > 0 } parameters)
                {
                    result.Append("\"parameters\": ").Append(JsonSerializer.Serialize(parameters, _options)).Append(",\n      ");
                }

                result.Append("\"elements\": [");
                AppendElements(result, component.Elements, "        ");
                result.Append("\n      ]\n    }");
                separator = ",";
            }

            result.Append("\n  }");
        }

        return result.Append("\n}\n").ToString();
    }

    // A component in a file of its own.
    private static string ToJson(UiDocumentComponent component)
    {
        var result = new StringBuilder("{\n");

        if (component.Parameters is { Count: > 0 } parameters)
        {
            result.Append("  \"parameters\": ").Append(JsonSerializer.Serialize(parameters, _options)).Append(",\n");
        }

        result.Append("  \"elements\": [");
        AppendElements(result, component.Elements, "    ");
        return result.Append("\n  ]\n}\n").ToString();
    }

    private static void AppendElements(StringBuilder result, List<UiDocumentElement> elements, string indent)
    {
        result.AppendJoin(',', elements.Select(x => "\n" + indent + JsonSerializer.Serialize(x, _options)));
    }

    // Those of the view and those of the files which can be used.
    public IReadOnlyList<string> ComponentNames =>
    [
        .. (_document.Components?.Keys ?? Enumerable.Empty<string>()).Union(_library?.ComponentFiles() ?? [], StringComparer.Ordinal)
    ];
}
