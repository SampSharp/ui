namespace SampSharp.Entities.Extensions.UI.Editor;

// How properties are presented in the dialogs.
internal sealed partial class EditorSession
{
    // How a property is called on screen; the names in the view file are shorter.
    private string Caption(string property)
    {
        return property switch
        {
            _ when property.Split('$') is [_, var parameter] => $"${parameter}",
            "rect" when Element?.Type == "repeat" => "position and size of the first item",
            "rect" => "position and size",
            "source" => "shown property",
            "count" => "number of items",
            "columns" => "items per row",
            "caption" => "button text",
            "color" => Element?.Type switch
            {
                "text" or "button" => "text color",
                "sprite" or "previewModel" => "tint color",
                _ => property
            },
            "box" or "background" => "background color",
            "fill" => "bar color",
            "direction" => "fill direction",
            "border" => "border size (x y)",
            "borderColor" => "border color",
            "max" => "maximum value",
            "click" => "on click",
            "visible" => "visible when",
            "enabled" => "enabled when",
            "align" => "text alignment",
            "height" => "letter height",
            "letterWidth" => "letter width",
            "outlineColor" => "outline and shadow color",
            "proportional" => "proportional spacing",
            "outline" => "outline size",
            "shadow" => "shadow size",
            "sprite" => "sprite name",
            "model" => "model ID",
            "rotation" => "rotation (x y z)",
            "vehicleColors" => "vehicle colors",
            _ => property
        };
    }

    // What applies to a property without a value, or null when there is nothing to say.
    internal static string? DefaultOf(string type, string property)
    {
        return property switch
        {
            "visible" or "enabled" => "always",
            "click" => type == "button" ? null : "none",
            "font" => "Normal",
            "align" => type == "button" ? "Center" : "Left",
            "height" => type == "button" ? "10" : "height of the rectangle",
            "letterWidth" => "follows the height",
            "outline" => "1",
            "shadow" => "0",
            "outlineColor" => "black",
            "proportional" => "game default",
            "box" => "none",
            "compact" => "false",
            "color" => "white",
            "background" => type switch { "progressBar" => "darker bar color", "previewModel" => "transparent", _ => null },
            "max" => "100",
            "direction" => "Right",
            "border" => "2 2",
            "borderColor" => "black",
            "rotation" => "0 0 0",
            "zoom" => "1",
            "vehicleColors" => "game default",
            "columns" => "1",
            _ => null
        };
    }

    // A dialog with text explains its property itself; lists and panels have no room for it.
    private void ExplainInChat(string property)
    {
        Explain($"{Caption(property)}: {Explanation(EditorDocument.KindOf(property))}");
    }

    private string Sentence(string property)
    {
        var text = Explanation(EditorDocument.KindOf(property));
        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    // What a property does, told when it is chosen.
    private string Explanation(string property)
    {
        return property switch
        {
            "rect" => "where the element is and how large, on a screen of 640 x 448.",
            "text" => "the text to show. {Property} shows a value of the model.",
            "caption" => "the text on the button.",
            "color" => Element?.Type is "text" or "button" ? "the color of the letters." : "the color of the element.",
            "background" => "the color behind the element.",
            "fill" => "the color of the filled part of the bar.",
            "borderColor" => "the color of the border of the bar.",
            "box" => "the color of the box behind the text.",
            "outlineColor" => "the color of the outline and shadow of the letters.",
            "value" => "how far the bar is filled, from 0 to the maximum.",
            "max" => "the value at which the bar is full.",
            "direction" => "the side towards which the bar fills.",
            "border" => "the width of the border at the sides and at the top and bottom.",
            "click" => "what happens when a player clicks the element.",
            "visible" => "the element is only shown while this is true.",
            "enabled" => "the element can only be clicked while this is true.",
            "font" => "the font of the letters.",
            "align" => "where the text is within its rectangle.",
            "height" => "the height of the letters.",
            "letterWidth" => "the width of the letters.",
            "outline" => "the thickness of the outline around the letters, 0 for none.",
            "shadow" => "the size of the shadow behind the letters, 0 for none.",
            "proportional" => "whether each letter takes only the width it needs.",
            "compact" => "one text draw with a box instead of a background and a caption.",
            "sprite" => "the image to show, from a texture library of the game.",
            "model" => "the object, skin or vehicle to show.",
            "rotation" => "the angles of the model.",
            "zoom" => "the size of the model. A smaller zoom is closer.",
            "vehicleColors" => "the two colors of a vehicle.",
            "component" => "the component which is shown here.",
            "source" => "the property of the model which the component shows.",
            "count" => "how many items are shown at most.",
            "columns" => "how many items are next to each other.",
            _ => "a value of this component."
        };
    }

    // What can be typed for a property.
    private string Format(string property)
    {
        const string color = "#RRGGBB or #RRGGBBAA (the last two digits are the opacity)";

        return property switch
        {
            "rect" => "x y width height, such as 20 100 150 14 (screen: 640 x 448)\nEach value is a number or a {Property}",
            "text" or "caption" => "any text, which may contain {Property} or {Property:format}",
            "color" or "fill" => $"{color}, or a {{Property}}",
            "background" when Element?.Type is "button" => $"{color}, or a {{Property}}",
            "background" or "borderColor" or "box" or "outlineColor" => color,
            "border" => "width at the sides and height at the top and bottom, such as 2 2; 0 0 for none",
            "value" => "a number, such as 75, or a {Property}",
            "source" => "a {Property} which is the model of the component, or a list of them",
            "count" or "columns" => "a whole number, such as 4",
            "max" or "height" or "letterWidth" or "zoom" => "a number, such as 12.5",
            "outline" or "shadow" => "a whole number, such as 1",
            "sprite" => "library:name, such as LD_BEAT:chit, which may contain {Property}",
            "model" => "a model ID such as 411, or a {Property}",
            "rotation" => "three angles in degrees: x y z, such as 0 0 90",
            "vehicleColors" => "two color numbers: first second, such as 3 6",
            _ => "text"
        };
    }
}
