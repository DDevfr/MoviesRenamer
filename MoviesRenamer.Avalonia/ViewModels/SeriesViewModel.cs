using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia.Controls;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia.ViewModels;

/// <summary>
/// État de l'écran Séries. Indépendant de <see cref="MainViewModel"/> (films) : seul le journal est commun.
/// </summary>
public class SeriesViewModel : ObservableViewModel
{
    private readonly ILogger _logger;
    private readonly Func<ISeriesSearchService> _searchServiceFactory;
    private readonly IEpisodeRenamer _episodeRenamer;
    private readonly IVideoFilePicker _filePicker;

    private SeriesSearchResult? _result;
    private bool _isBusy;
    private bool _isDragOver;
    private bool _isCandidatesPanelOpen;
    private bool _isActivityLogExpanded;
    private string _providerBadge = "";
    private string _searchErrorMessage = "";
    private string _commonDirectory = "";
    private GridLength _episodesRowHeight = new(2.6, GridUnitType.Star);
    private GridLength _activityLogRowHeight = new(1, GridUnitType.Star);

    public SeriesViewModel(ILogger logger, Func<ISeriesSearchService> searchServiceFactory, IEpisodeRenamer episodeRenamer,
        IVideoFilePicker filePicker, bool isActivityLogExpanded = true)
    {
        _logger = logger;
        _searchServiceFactory = searchServiceFactory;
        _episodeRenamer = episodeRenamer;
        _filePicker = filePicker;
        _isActivityLogExpanded = isActivityLogExpanded;

        OpenCommand = new RelayCommand(async void (_) => await OpenAsync());
        SearchCommand = new RelayCommand(async void (_) => await SearchAsync());
        RenameCommand = new RelayCommand(_ => Rename());
        ClearCommand = new RelayCommand(_ => Clear());
        ToggleCandidatesCommand = new RelayCommand(_ => IsCandidatesPanelOpen = !IsCandidatesPanelOpen);
        SelectSeriesCommand = new RelayCommand(async void (candidate) => await SelectSeriesAsync(candidate as SeriesCandidateViewModel));
        ToggleActivityLogCommand = new RelayCommand(_ => IsActivityLogExpanded = !IsActivityLogExpanded);
    }

    public ObservableCollection<EpisodeRowViewModel> Rows { get; } = [];
    public ObservableCollection<SeriesCandidateGroupViewModel> CandidateGroups { get; } = [];

    public ICommand OpenCommand { get; }
    public ICommand SearchCommand { get; }
    public ICommand RenameCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand ToggleCandidatesCommand { get; }
    public ICommand SelectSeriesCommand { get; }
    public ICommand ToggleActivityLogCommand { get; }

    /// <summary>Recherche en cours : la liste ne doit pas changer avant l'arrivée des résultats.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    /// <summary>Piloté par la vue pendant un glisser-déposer, pour le retour visuel de survol.</summary>
    public bool IsDragOver
    {
        get => _isDragOver;
        set => SetProperty(ref _isDragOver, value);
    }

    public bool IsCandidatesPanelOpen
    {
        get => _isCandidatesPanelOpen;
        set => SetProperty(ref _isCandidatesPanelOpen, value);
    }

    public string ProviderBadge
    {
        get => _providerBadge;
        private set => SetProperty(ref _providerBadge, value);
    }

    /// <summary>Erreur qui a empêché toute la recherche (clé API, réseau) ; les autres sont sur leur ligne.</summary>
    public string SearchErrorMessage
    {
        get => _searchErrorMessage;
        private set
        {
            if (SetProperty(ref _searchErrorMessage, value))
                OnPropertyChanged(nameof(HasSearchError));
        }
    }

    public bool HasSearchError => SearchErrorMessage.Length > 0;

    /// <summary>Dossier commun à tous les fichiers, vide s'ils viennent de plusieurs dossiers.</summary>
    public string CommonDirectory
    {
        get => _commonDirectory;
        private set => SetProperty(ref _commonDirectory, value);
    }

    public bool HasRows => Rows.Count > 0;
    public bool HasResult => _result != null;
    public bool CanChooseAnotherSeries => _result?.Groups.Any(group => group.Candidates.Count > 1) == true;

    private int FoundCount => IncludedMatches.Count(match => match.Episodes.Count > 0);
    private IReadOnlyList<EpisodeMatch> IncludedMatches => [.. (_result?.Matches ?? []).Where(match => !match.IsExcluded)];

    /// <summary>Version courte, seule à tenir dans l'en-tête quand la fenêtre est étroite.</summary>
    public string FoundCountBadge => _result == null ? "" : $"{FoundCount} / {IncludedMatches.Count}";

    public string FoundCountText => _result == null
        ? ""
        : string.Format(UiTexts.EpisodesFoundCount, FoundCount, IncludedMatches.Count);

    public bool IsActivityLogExpanded
    {
        get => _isActivityLogExpanded;
        set
        {
            if (!SetProperty(ref _isActivityLogExpanded, value))
                return;

            OnPropertyChanged(nameof(ActivityLogToggleIcon));
            OnPropertyChanged(nameof(ActivityLogRowHeight));
        }
    }

    public string ActivityLogToggleIcon => IsActivityLogExpanded ? "▾" : "▸";

    /// <summary>Hauteurs écrites par la barre de redimensionnement (liaison TwoWay), qui ne concerne que cet écran.</summary>
    public GridLength EpisodesRowHeight
    {
        get => _episodesRowHeight;
        set
        {
            if (value.IsStar)
                SetProperty(ref _episodesRowHeight, value);
        }
    }

    public GridLength ActivityLogRowHeight
    {
        get => IsActivityLogExpanded ? _activityLogRowHeight : GridLength.Auto;
        set
        {
            if (IsActivityLogExpanded && value.IsStar)
                SetProperty(ref _activityLogRowHeight, value);
        }
    }

    /// <summary>Remplace la liste par les fichiers donnés, triés par saison et épisode.</summary>
    public void AddFiles(IReadOnlyList<string> filePaths)
    {
        if (IsBusy || filePaths.Count == 0)
            return;

        Clear();

        var directories = filePaths.Select(path => Path.GetDirectoryName(path) ?? "").Distinct().ToList();
        CommonDirectory = directories.Count == 1 ? directories[0] : "";
        foreach (var path in EpisodeFileSorter.Sort(filePaths))
        {
            var row = new EpisodeRowViewModel(path, showDirectory: directories.Count > 1);
            row.NamingChanged += (_, _) => RebuildNames();
            Rows.Add(row);
        }
        OnPropertyChanged(nameof(HasRows));

        _logger.Log($"[INFO] ✓ {string.Format(UiTexts.LogFilesLoaded, filePaths.Count)}");
    }

    /// <summary>Un dépôt sans aucun fichier vidéo laisse la liste en cours intacte.</summary>
    public void OnFilesDropped(DroppedFilesResult dropped)
    {
        if (IsBusy)
            return;

        if (dropped.SupportedFilePaths.Count == 0)
            _logger.Log($"[INFO] ⊘ {UiTexts.LogNoValidDroppedFile}");
        else
            AddFiles(dropped.SupportedFilePaths);

        if (dropped.IgnoredFolderCount > 0)
            _logger.Log($"[INFO] ⊘ {string.Format(UiTexts.LogFoldersIgnored, dropped.IgnoredFolderCount)}");
        if (dropped.IgnoredUnsupportedFileCount > 0)
            _logger.Log($"[INFO] ⊘ {string.Format(UiTexts.LogUnsupportedFilesIgnored, dropped.IgnoredUnsupportedFileCount)}");
    }

    /// <summary>Applique les settings enregistrés : textes dans la nouvelle langue, noms dans le nouveau format.</summary>
    public void ApplySettings()
    {
        foreach (var row in Rows)
            row.RefreshTexts();
        OnPropertyChanged(nameof(FoundCountText));

        RebuildNames();
    }

    private void RebuildNames()
    {
        if (IsBusy)
            return;

        if (_result != null)
            _searchServiceFactory().RebuildNames(_result);
        ShowResult();
    }

    private async Task OpenAsync()
    {
        if (IsBusy)
            return;

        try
        {
            _logger.Log($"[INFO] 📂 {UiTexts.LogOpeningFilePicker}");
            var files = await _filePicker.PickAsync();
            if (files.Count == 0)
                _logger.Log($"[INFO] ⊘ {UiTexts.LogSelectionCancelled}");
            else
                AddFiles(files);
        }
        catch (Exception ex)
        {
            _logger.Log($"[INFO] ✗ {string.Format(UiTexts.LogOpenError, ex.Message)}");
        }
    }

    private async Task SearchAsync()
    {
        if (IsBusy)
            return;

        if (Rows.Count == 0)
        {
            _logger.Log($"[INFO] ⊘ {UiTexts.LogNoFileInList}");
            return;
        }

        var searchedRows = Rows.Where(row => !row.IsExcluded).ToList();
        if (searchedRows.Count == 0)
        {
            _logger.Log($"[INFO] ⊘ {UiTexts.LogAllFilesExcluded}");
            return;
        }

        ClearResult();
        await RunAsync(async () =>
        {
            ProviderBadge = SettingsManager.Load(SettingsManager.DefaultPath).MovieApiProvider == "OMDB" ? "OMDB" : "TMDB";
            var searchService = _searchServiceFactory();
            var paths = searchedRows.Select(row => row.File.FullPath).ToList();
            _result = await Task.Run(() => searchService.SearchAsync(paths));
            foreach (var (row, match) in searchedRows.Zip(_result.Matches))
                row.SetMatch(match);
        });
    }

    private async Task SelectSeriesAsync(SeriesCandidateViewModel? candidate)
    {
        if (candidate == null || _result == null || IsBusy || candidate.IsSelected || !TryConfirmNames())
            return;

        IsCandidatesPanelOpen = false;
        var result = _result;
        await RunAsync(() =>
        {
            var searchService = _searchServiceFactory();
            return Task.Run(() => searchService.SelectSeriesAsync(result, candidate.Group, candidate.Index));
        });
    }

    private async Task RunAsync(Func<Task> search)
    {
        IsBusy = true;
        SearchErrorMessage = "";
        try
        {
            await search();
            ShowResult();
        }
        catch (Exception ex)
        {
            _logger.Log($"[INFO] ✗ {string.Format(UiTexts.LogSearchError, ex.Message)}");
            SearchErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Rename()
    {
        if (IsBusy)
            return;

        if (_result == null)
        {
            _logger.Log($"[INFO] ⊘ {UiTexts.LogSearchFirst}");
            return;
        }

        if (!TryConfirmNames())
        {
            _logger.Log($"[BUILD - Rename] ✗ {UiTexts.LogInvalidName}");
            return;
        }

        _logger.Log($"[BUILD - Rename] ✏️ {UiTexts.LogRenaming}");
        var renamedCount = _episodeRenamer.Rename(_result.Matches);
        _logger.Log($"[BUILD - Rename] ✓ {string.Format(UiTexts.LogEpisodesRenamed, renamedCount, IncludedMatches.Count)}");
        ShowResult();
    }

    /// <summary>Valide les saisies encore ouvertes ; <c>false</c> si l'une d'elles est vide.</summary>
    private bool TryConfirmNames() => Rows.ToList().TrueForAll(row => row.TryConfirmName());

    private void Clear()
    {
        if (IsBusy)
            return;

        ClearResult();
        Rows.Clear();
        CommonDirectory = "";
        OnPropertyChanged(nameof(HasRows));
        _logger.Clear();
    }

    private void ClearResult()
    {
        _result = null;
        foreach (var row in Rows)
            row.SetMatch(null);
        ProviderBadge = "";
        SearchErrorMessage = "";
        IsCandidatesPanelOpen = false;
        ShowResult();
    }

    private void ShowResult()
    {
        foreach (var row in Rows)
            row.Refresh(hasSearchResult: _result != null);

        CandidateGroups.Clear();
        foreach (var group in _result?.Groups ?? [])
        {
            if (group.Candidates.Count > 1)
                CandidateGroups.Add(new SeriesCandidateGroupViewModel(group.SearchedName,
                    [.. group.Candidates.Select((_, index) => new SeriesCandidateViewModel(group, index))]));
        }

        OnPropertyChanged(nameof(HasResult));
        OnPropertyChanged(nameof(CanChooseAnotherSeries));
        OnPropertyChanged(nameof(FoundCountBadge));
        OnPropertyChanged(nameof(FoundCountText));
    }
}
