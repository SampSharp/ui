using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.Extensions.UI;

// The content of a *.ui.json file.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class UiDocument
{
    internal static JsonSerializerOptions Options { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    // The type of the model for which the view is designed. Used by editors.
    public string? Model { get; set; }

    public List<UiDocumentElement> Elements { get; set; } = [];

    // The type of the items of a list, or null if the type is not one.
    public static Type? ItemType(Type list)
    {
        return new[] { list }.Concat(list.GetInterfaces())
            .FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
            ?.GetGenericArguments()[0];
    }

    // Parts which elements of the type "include" and "repeat" show, by name.
    public Dictionary<string, UiDocumentComponent>? Components { get; set; }

    // The components which are not in the file itself, but in files of their own.
    [JsonIgnore]
    public HashSet<string> Shared { get; } = new(StringComparer.Ordinal);

    // Adds the components which elements use and the file does not have, from their own files.
    public void AddShared(Func<string, UiDocumentComponent?> read)
    {
        var pending = new Queue<(List<UiDocumentElement> Elements, bool Shared)>();
        pending.Enqueue((Elements, false));

        foreach (var (name, component) in Components ?? [])
        {
            pending.Enqueue((component.Elements, Shared.Contains(name)));
        }

        while (pending.TryDequeue(out var current))
        {
            foreach (var name in current.Elements.Select(x => x.Component).OfType<string>())
            {
                if (Components?.ContainsKey(name) == true)
                {
                    // A file cannot mean a component of the view which happens to use it.
                    if (current.Shared && !Shared.Contains(name))
                    {
                        throw new UiDocumentException($"\"{name}\" is both a component of the view and one of a file.");
                    }

                    continue;
                }

                if (read(name) is { } component)
                {
                    (Components ??= []).Add(name, component);
                    Shared.Add(name);
                    pending.Enqueue((component.Elements, true));
                }
            }
        }
    }

    public static UiDocument Parse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<UiDocument>(json, Options) ?? throw new UiDocumentException("The view file is empty.");
        }
        catch (JsonException e)
        {
            throw new UiDocumentException($"The view file is not valid: {e.Message}", e);
        }
    }
}
