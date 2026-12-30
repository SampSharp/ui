using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// Base class for models of which changes are shown automatically.
/// </summary>
public abstract class UiViewModel : INotifyPropertyChanged
{
    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Sets the backing field of a property and raises <see cref="PropertyChanged" /> if the value changed.
    /// </summary>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
