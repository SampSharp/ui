namespace SampSharp.Entities.Extensions.UI.Editor;

// Putting the elements of a component back in the view.
internal sealed partial class EditorDocument
{
    // Replaces an element which includes a component by a copy of its elements, with the values of its parameters. Only for
    // an "include" without "source", as the elements of other ones show another model.
    public void Inline(int index)
    {
        ChangeDocument(document =>
        {
            var elements = ElementsOf(document);
            var use = elements[index];
            var component = document.Components![use.Component!];
            var values = UiParameters.Values(use, component);

            var copies = component.Elements.Select(x =>
            {
                var copy = UiParameters.Apply(x, values);

                if (copy.Rect is { Length: 4 } rect && use.Rect is { Length: 4 } at)
                {
                    copy.Rect = [Add(at[0], rect[0]), Add(at[1], rect[1]), rect[2], rect[3]];
                }

                if (use.Visible != null)
                {
                    copy.Visible = copy.Visible == null
                        ? use.Visible
                        : throw new UiDocumentException("The component and its element both say when it is visible.");
                }

                // Only a button can have the empty click of a parameter which was left empty.
                if (copy is { Click: "", Type: not "button" })
                {
                    copy.Click = null;
                }

                return copy;
            }).ToList();

            elements.RemoveAt(index);
            elements.InsertRange(index, copies);
        });

        static UiNumber Add(UiNumber origin, UiNumber offset)
        {
            if (origin.Binding == null && offset.Binding == null)
            {
                return origin.Value + offset.Value;
            }

            if (offset.Binding == null && offset.Value == 0)
            {
                return origin;
            }

            return origin.Binding == null && origin.Value == 0
                ? offset
                : throw new UiDocumentException("A bound position cannot be added to another one.");
        }
    }
}
