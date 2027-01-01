using System.Globalization;

namespace SampSharp.Entities.Extensions.UI;

// Makes a culture the current culture of the thread while a view is rendered, so that all formatting follows it.
internal readonly struct UiCulture : IDisposable
{
    private readonly CultureInfo _previous;

    public UiCulture(CultureInfo? culture)
    {
        _previous = CultureInfo.CurrentCulture;

        if (culture != null)
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _previous;
    }
}
