namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// Lets the source generator implement the partial properties of a class which is not a view model itself, such as the
/// model of a component or of an item of a list.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class UiObservableAttribute : Attribute;
