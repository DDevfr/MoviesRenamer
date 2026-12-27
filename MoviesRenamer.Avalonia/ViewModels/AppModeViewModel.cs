using System.Windows.Input;
using MoviesRenamer.Avalonia.Services;

namespace MoviesRenamer.Avalonia.ViewModels;

/// <summary>
/// Mode affiché, Films ou Séries. Les boutons de l'en-tête sont communs : leurs commandes sont celles du mode en cours.
/// Chaque mode garde sa liste et ses résultats quand l'autre est affiché.
/// </summary>
public class AppModeViewModel : ObservableViewModel
{
    private readonly IAppModeStore _store;
    private bool _isSeriesMode;

    public AppModeViewModel(MainViewModel movies, SeriesViewModel series, IAppModeStore store)
    {
        Movies = movies;
        Series = series;
        _store = store;
        _isSeriesMode = store.LoadIsSeriesMode();

        movies.SettingsApplied += (_, _) => series.ApplySettings();
    }

    public MainViewModel Movies { get; }
    public SeriesViewModel Series { get; }

    public bool IsSeriesMode
    {
        get => _isSeriesMode;
        set
        {
            if (!SetProperty(ref _isSeriesMode, value))
                return;

            OnPropertyChanged(nameof(IsMovieMode));
            OnPropertyChanged(nameof(OpenCommand));
            OnPropertyChanged(nameof(SearchCommand));
            OnPropertyChanged(nameof(RenameCommand));
            OnPropertyChanged(nameof(ClearCommand));
            _store.SaveIsSeriesMode(value);
        }
    }

    public bool IsMovieMode
    {
        get => !IsSeriesMode;
        set => IsSeriesMode = !value;
    }

    public ICommand OpenCommand => IsSeriesMode ? Series.OpenCommand : Movies.OpenCommand;
    public ICommand SearchCommand => IsSeriesMode ? Series.SearchCommand : Movies.SearchCommand;
    public ICommand RenameCommand => IsSeriesMode ? Series.RenameCommand : Movies.RenameCommand;
    public ICommand ClearCommand => IsSeriesMode ? Series.ClearCommand : Movies.ClearCommand;
}
