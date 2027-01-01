using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.Extensions.UI.Editor;

// Duplicating elements and the components which they are in.
internal sealed partial class EditorDocument
{
    // All the space which the element takes: for a list that of all its items, for which its rectangle is the first one.
    public UiRect BoundsOf(UiDocumentElement element)
    {
        var rect = RectOf(element);

        if (element is not { Type: "repeat", Count: { } count })
        {
            return rect;
        }

        var columns = Math.Clamp(element.Columns ?? 1, 1, count);
        var rows = (count + columns - 1) / columns;
        return rect with { Width = rect.Width * columns, Height = rect.Height * rows };
    }

    // Adds a copy of an element right above it, moved a bit so that both can be seen.
    public void Duplicate(int index)
    {
        const float offset = 10;

        var bounds = BoundsOf(Elements[index]);

        Change(elements =>
        {
            var copy = JsonSerializer.Deserialize<UiDocumentElement>(JsonSerializer.Serialize(elements[index], _options), _options)!;

            if (copy.Rect is [var x, var y, ..])
            {
                // A bound position stays bound. Without room on the screen, the copy goes the other way.
                copy.Rect[0] = x.Binding != null ? x : x.Value + (bounds.X + bounds.Width + offset > 640 ? -offset : offset);
                copy.Rect[1] = y.Binding != null ? y : y.Value + (bounds.Y + bounds.Height + offset > 448 ? -offset : offset);
            }

            elements.Insert(index + 1, copy);
        });
    }

    // Moves an element into a new component, and puts an element which shows it in its place: once, or for each item of a list.
    public void MakeComponent(int index, string name, string? list, bool shared = false)
    {
        const int count = 4;
        const float gap = 2;

        if (shared)
        {
            CheckNewFile(name);
        }

        ChangeDocument(document =>
        {
            var elements = ElementsOf(document);
            var element = elements[index];
            var components = document.Components ??= [];

            if (name.Length == 0 || components.ContainsKey(name))
            {
                throw new UiDocumentException(name.Length == 0 ? "A component needs a name." : $"There already is a component \"{name}\".");
            }

            var (x, y, width, height) = (element.Rect![0], element.Rect[1], element.Rect[2], element.Rect[3]);

            // Whether it is visible depends on the model of the view, so that stays outside the component.
            if (shared)
            {
                CheckShareable(document, [element]);
            }

            var shown = new UiDocumentElement
            {
                Type = list == null ? "include" : "repeat", Component = name, Source = list, Visible = element.Visible,
                Rect = [x, y, width, height]
            };

            if (list != null)
            {
                // The cells of the list are a bit apart.
                shown.Count = count;
                shown.Rect[2] = width.Binding != null ? width : width.Value + gap;
                shown.Rect[3] = height.Binding != null ? height : height.Value + gap;
            }

            element.Visible = null;
            element.Rect = [0, 0, width, height];
            components.Add(name, new UiDocumentComponent { Elements = [element] });

            if (shared)
            {
                document.Shared.Add(name);
            }

            elements[index] = shown;
        });
    }

    // The space which the elements of a component take from its corner. Bound values are not counted.
    public (float Width, float Height) SizeOf(string component)
    {
        var elements = _document.Components?.GetValueOrDefault(component)?.Elements ??
                       _library?.ReadComponent(component)?.Elements ?? [];

        var rects = elements
            .Select(x => x.Rect)
            .Where(x => x != null && x.All(n => n.Binding == null))
            .Select(x => (Width: x![0].Value + x[2].Value, Height: x[1].Value + x[3].Value))
            .ToArray();

        return rects.Length == 0 ? (100, 20) : (rects.Max(x => x.Width), rects.Max(x => x.Height));
    }

    // The components which no element of the view shows, also not through another component.
    public IReadOnlyList<string> UnusedComponents => Unused(_document);

    public void RemoveUnusedComponents()
    {
        ChangeDocument(document =>
        {
            foreach (var name in Unused(document))
            {
                document.Components!.Remove(name);
            }
        });
    }

    private static List<string> Unused(UiDocument document)
    {
        var used = new HashSet<string>();
        Visit(document.Elements);
        return [.. document.Components?.Keys.Where(x => !used.Contains(x) && !document.Shared.Contains(x)) ?? []];

        void Visit(List<UiDocumentElement> elements)
        {
            foreach (var element in elements)
            {
                if (element.Component is { } name && used.Add(name) && document.Components?.GetValueOrDefault(name) is { } component)
                {
                    Visit(component.Elements);
                }
            }
        }
    }
}
