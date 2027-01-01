namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// Marks the static method of a view model which creates the example data which the editor shows. Its parameters are
/// resolved from the services. Without such a method the editor creates the model and shows placeholders.
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class UiSampleAttribute : Attribute;
