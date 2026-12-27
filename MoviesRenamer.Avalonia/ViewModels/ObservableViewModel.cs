using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MoviesRenamer.Avalonia.ViewModels;

/// <summary>Base des ViewModels du mode Séries : signale les propriétés modifiées.</summary>
public abstract class ObservableViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>Affecte le champ et signale la propriété ; retourne <c>false</c> si la valeur est inchangée.</summary>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(name);
        return true;
    }
}
