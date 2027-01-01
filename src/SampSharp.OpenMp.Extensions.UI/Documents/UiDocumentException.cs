namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// The exception which is thrown when a view file cannot be loaded.
/// </summary>
public class UiDocumentException : Exception
{
    /// <inheritdoc />
    public UiDocumentException()
    {
    }

    /// <inheritdoc />
    public UiDocumentException(string message) : base(message)
    {
    }

    /// <inheritdoc />
    public UiDocumentException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
