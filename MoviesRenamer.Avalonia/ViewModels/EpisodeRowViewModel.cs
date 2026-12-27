using System.Windows.Input;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia.ViewModels;

/// <summary>Une ligne de l'écran Séries : le fichier d'origine à gauche, son épisode à droite.</summary>
public class EpisodeRowViewModel : ObservableViewModel
{
    private FileEntryViewModel _file;
    private EpisodeMatch? _match;
    private bool _isExcluded;
    private bool _isSearchNeeded;
    private bool _isEditing;
    private string _editedName = "";
    private string _editError = "";

    public EpisodeRowViewModel(string filePath, bool showDirectory)
    {
        _file = CreateFile(filePath, showDirectory);

        ToggleExclusionCommand = new RelayCommand(_ => ToggleExclusion());
        EditNameCommand = new RelayCommand(_ => EditName());
        ConfirmNameCommand = new RelayCommand(_ => TryConfirmName());
        CancelNameCommand = new RelayCommand(_ => IsEditing = false);
        UseAutomaticNameCommand = new RelayCommand(_ => UseAutomaticName());
    }

    /// <summary>L'utilisateur a exclu, rétabli ou nommé ce fichier : les noms de toute la liste sont à recalculer.</summary>
    public event EventHandler? NamingChanged;

    public ICommand ToggleExclusionCommand { get; }
    public ICommand EditNameCommand { get; }
    public ICommand ConfirmNameCommand { get; }
    public ICommand CancelNameCommand { get; }
    public ICommand UseAutomaticNameCommand { get; }

    /// <summary>Ligne grisée, ignorée par la recherche et le renommage jusqu'à ce qu'elle soit rétablie.</summary>
    public bool IsExcluded
    {
        get => _isExcluded;
        private set => SetProperty(ref _isExcluded, value);
    }

    /// <summary>Fichier rétabli après une recherche faite sans lui.</summary>
    public bool IsSearchNeeded
    {
        get => _isSearchNeeded;
        private set => SetProperty(ref _isSearchNeeded, value);
    }

    public bool IsEditing
    {
        get => _isEditing;
        private set
        {
            if (!SetProperty(ref _isEditing, value))
                return;

            EditError = "";
            RefreshMatchProperties();
        }
    }

    /// <summary>Nom en cours de saisie, sans l'extension.</summary>
    public string EditedName
    {
        get => _editedName;
        set => SetProperty(ref _editedName, value);
    }

    public string EditError
    {
        get => _editError;
        private set
        {
            if (SetProperty(ref _editError, value))
                OnPropertyChanged(nameof(HasEditError));
        }
    }

    public bool HasEditError => EditError.Length > 0;
    public string Extension => Path.GetExtension(File.FullPath);

    public FileEntryViewModel File
    {
        get => _file;
        private set => SetProperty(ref _file, value);
    }

    public bool HasMatch => _match != null;
    public bool ShowsMatch => HasMatch && !IsExcluded;
    public bool CanEditName => ShowsMatch && !IsEditing;
    public bool CanUseAutomaticName => ShowsMatch && _match?.ManualName != null;
    public bool HasEpisode => _match is { Episodes.Count: > 0 };
    public bool HasNewName => _match?.NewFileName != null && !IsEditing;
    public bool HasError => _match?.Error != null;
    public bool ShowsError => HasError && !IsEditing;
    public bool IsRenamed => _match is { IsRenamed: true };
    public bool IsPending => HasMatch && !HasError && !IsRenamed;

    public string EpisodeDisplay => _match is { Episodes.Count: > 0, File: not null } match
        ? $"S{match.File.Season:00}E{string.Join("E", match.Episodes.Select(episode => $"{episode.Number:00}"))} — {string.Join(" & ", match.Episodes.Select(episode => episode.Title))}"
        : "";

    public string NewFileName => _match?.NewFileName ?? "";
    public string ErrorMessage => _match?.Error ?? "";

    public string StatusText => !HasMatch ? ""
        : IsRenamed ? UiTexts.StatusRenamed
        : !HasError ? UiTexts.StatusPending
        : HasEpisode || _match?.ManualName != null ? UiTexts.StatusError
        : UiTexts.StatusNotFound;

    /// <summary>Associe le fichier au résultat de la recherche, <c>null</c> pour l'effacer.</summary>
    public void SetMatch(EpisodeMatch? match)
    {
        IsEditing = false;
        _match = match;
    }

    /// <summary>Affiche l'état de la correspondance, après une recherche, un renommage ou un nouveau calcul des noms.</summary>
    public void Refresh(bool hasSearchResult)
    {
        if (_match != null && _match.FilePath != File.FullPath)
            File = CreateFile(_match.FilePath, File.ShowDirectorySubtitle);

        IsSearchNeeded = hasSearchResult && !HasMatch && !IsExcluded;
        RefreshMatchProperties();
    }

    /// <summary>
    /// Valide la saisie en cours, s'il y en a une. Retourne <c>false</c> si le nom est vide : la saisie reste ouverte.
    /// </summary>
    public bool TryConfirmName()
    {
        if (!IsEditing || _match == null)
            return true;

        // Nom laissé tel quel : il reste automatique et suit un changement de format
        if (EditedName != InitialName(_match))
        {
            if (!_match.TryUseManualName(EditedName))
            {
                EditError = UiTexts.InvalidName;
                return false;
            }
        }

        IsEditing = false;
        NamingChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void ToggleExclusion()
    {
        IsEditing = false;
        IsExcluded = !IsExcluded;
        if (_match != null)
            _match.IsExcluded = IsExcluded;
        NamingChanged?.Invoke(this, EventArgs.Empty);
    }

    private void EditName()
    {
        if (!CanEditName)
            return;

        EditedName = InitialName(_match!);
        IsEditing = true;
    }

    private void UseAutomaticName()
    {
        IsEditing = false;
        _match?.UseAutomaticName();
        NamingChanged?.Invoke(this, EventArgs.Empty);
    }

    // Sans nom proposé (épisode introuvable), la saisie part du nom actuel du fichier
    private static string InitialName(EpisodeMatch match) =>
        match.SuggestedName ?? Path.GetFileNameWithoutExtension(match.FilePath);

    /// <summary>Relit les textes traduits, après un changement de langue.</summary>
    public void RefreshTexts()
    {
        File.RefreshTexts();
        OnPropertyChanged(nameof(StatusText));
    }

    private void RefreshMatchProperties()
    {
        OnPropertyChanged(nameof(HasMatch));
        OnPropertyChanged(nameof(ShowsMatch));
        OnPropertyChanged(nameof(CanEditName));
        OnPropertyChanged(nameof(CanUseAutomaticName));
        OnPropertyChanged(nameof(ShowsError));
        OnPropertyChanged(nameof(HasEpisode));
        OnPropertyChanged(nameof(HasNewName));
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(IsRenamed));
        OnPropertyChanged(nameof(IsPending));
        OnPropertyChanged(nameof(EpisodeDisplay));
        OnPropertyChanged(nameof(NewFileName));
        OnPropertyChanged(nameof(ErrorMessage));
        OnPropertyChanged(nameof(StatusText));
    }

    private static FileEntryViewModel CreateFile(string path, bool showDirectory) => new()
    {
        FileName = Path.GetFileName(path),
        FullPath = path,
        SizeInBytes = ReadSize(path),
        ShowDirectorySubtitle = showDirectory
    };

    private static long ReadSize(string path)
    {
        try { return new FileInfo(path).Length; }
        catch (IOException) { return -1; }
        catch (UnauthorizedAccessException) { return -1; }
    }
}
