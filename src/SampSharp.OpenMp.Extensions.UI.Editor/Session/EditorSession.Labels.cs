namespace SampSharp.Entities.SAMP.UI.Editor;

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
            "border" => "width at the sides and height at the top and bottom, such as 1.2 2; 0 0 for none",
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
