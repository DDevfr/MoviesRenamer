using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Avalonia.Views;
using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia.ViewModels
{
    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        // private readonly Func<object?, Task> _executeAsync;
        private readonly Func<object?, bool>? _canExecute;
        private bool _isExecuting;

        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        // public RelayCommand(Func<object?, Task> executeAsync, Func<object?, bool>? canExecute = null)
        // {
        //     _execute = null!;
        //     _executeAsync = executeAsync;
        //     _canExecute = canExecute;
        // }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => !_isExecuting && (_canExecute?.Invoke(parameter) ?? true);

        public void Execute(object? parameter)
        {
            if (!CanExecute(parameter))
                return;

            _isExecuting = true;
            RaiseCanExecuteChanged();

            try
            {
                _execute(parameter);
            }
            finally
            {
                _isExecuting = false;
                RaiseCanExecuteChanged();
            }
        }

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    public class MovieCandidateItemViewModel
    {
        public string Title { get; init; } = "";
        public int Year { get; init; }
        public string? DirectorsDisplay { get; init; }
        public bool IsSelected { get; init; }

        public string DisplayText => DirectorsDisplay != null
            ? $"{Title} ({Year}) — {DirectorsDisplay}"
            : $"{Title} ({Year})";
    }

    public class FileEntryViewModel : INotifyPropertyChanged
    {
        public string FileName { get; init; } = "";
        public string FullPath { get; init; } = "";
        public long SizeInBytes { get; init; }

        public string SizeDisplay => SizeInBytes >= 0
            ? string.Format(UiTexts.FileSize, (SizeInBytes / (1024.0 * 1024.0 * 1024.0)).ToString("0.00", CultureInfo.InvariantCulture))
            : "—";

        public string DirectoryPath => Path.GetDirectoryName(FullPath) ?? "";

        private bool _showDirectorySubtitle;
        public bool ShowDirectorySubtitle
        {
            get => _showDirectorySubtitle;
            set
            {
                if (_showDirectorySubtitle != value)
                {
                    _showDirectorySubtitle = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>Relit les textes traduits, après un changement de langue.</summary>
        public void RefreshTexts() => OnPropertyChanged(nameof(SizeDisplay));

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class MainViewModel : INotifyPropertyChanged
    {
        private IMovieSearchService _searchService;
        private readonly Func<IMovieSearchService> _searchServiceFactory;
        private FileRenamer _fileRenamer;
        private readonly ObservableCollectionLogger _logger;

        private List<string> _selectedFilePaths = [];
        private string _frozenDirectory = "";
        private MovieSearchResult? _searchResult;

        private string _logsText = "";

        private bool _hasSearchResult;
        private bool _hasSearchError;
        private string _searchErrorMessage = "";
        private bool _isCandidatesPanelOpen;
        private bool _isMovieMatchPanelExpanded = true;
        private bool _isActivityLogPanelExpanded;
        private bool _canChooseAnotherMovie;
        private bool _isRenamed;
        private string _matchedMovieDisplay = "";
        private string _proposedFileName = "";
        private string _providerBadge = "";
        private string _candidatesCountText = "";
        private string _commonDirectoryDisplay = "";
        private bool _hasCommonDirectory;
        private bool _keepDirectoryTemporarily;
        private bool _isDragOverFiles;

        private readonly IPanelSplitStore _panelSplitStore;
        private readonly PanelSplitLayout _panelSplit = new();
        private readonly IInterfaceLanguageService? _interfaceLanguageService;

        private SettingsWindow? _settingsWindow;
        private VersionWindow? _versionWindow;

        public ObservableCollection<FileEntryViewModel> FilesCollection { get; } = [];
        public ObservableCollection<string> LogsCollection { get; } = [];
        public ObservableCollection<MovieCandidateItemViewModel> Candidates { get; } = [];

        public string LogsText
        {
            get => _logsText;
            set
            {
                if (_logsText != value)
                {
                    _logsText = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool HasSearchResult
        {
            get => _hasSearchResult;
            set
            {
                if (_hasSearchResult != value)
                {
                    _hasSearchResult = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(ShowMatchBadges));
                }
            }
        }

        public bool HasSearchError
        {
            get => _hasSearchError;
            set
            {
                if (_hasSearchError != value)
                {
                    _hasSearchError = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(ShowMatchBadges));
                    OnPropertyChanged(nameof(IsStatusPending));
                    OnPropertyChanged(nameof(StatusBadgeText));
                }
            }
        }

        public bool ShowMatchBadges => HasSearchResult || HasSearchError;
        public bool IsStatusPending => !IsRenamed && !HasSearchError;

        public string SearchErrorMessage
        {
            get => _searchErrorMessage;
            set
            {
                if (_searchErrorMessage != value)
                {
                    _searchErrorMessage = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsCandidatesPanelOpen
        {
            get => _isCandidatesPanelOpen;
            set
            {
                if (_isCandidatesPanelOpen != value)
                {
                    _isCandidatesPanelOpen = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsMovieMatchPanelExpanded
        {
            get => _isMovieMatchPanelExpanded;
            set
            {
                if (_isMovieMatchPanelExpanded != value)
                {
                    _isMovieMatchPanelExpanded = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(MovieMatchToggleIcon));
                    OnPropertyChanged(nameof(MovieMatchRowHeight));
                    OnPropertyChanged(nameof(CanResizePanels));
                }
            }
        }

        public bool IsActivityLogPanelExpanded
        {
            get => _isActivityLogPanelExpanded;
            set
            {
                if (_isActivityLogPanelExpanded != value)
                {
                    _isActivityLogPanelExpanded = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(ActivityLogToggleIcon));
                    OnPropertyChanged(nameof(ActivityLogRowHeight));
                    OnPropertyChanged(nameof(CanResizePanels));
                }
            }
        }

        public string MovieMatchToggleIcon => IsMovieMatchPanelExpanded ? "▾" : "▸";
        public string ActivityLogToggleIcon => IsActivityLogPanelExpanded ? "▾" : "▸";

        /// <summary>
        /// Hauteur de la ligne Movie Match : poids <c>Star</c> de <see cref="PanelSplitLayout"/>
        /// si dépliée, <c>Auto</c> si repliée. Le setter reçoit les nouvelles hauteurs écrites par
        /// le <c>GridSplitter</c> (liaison TwoWay) ; il ignore tout ce qui n'est pas <c>Star</c>.
        /// </summary>
        public GridLength MovieMatchRowHeight
        {
            get => IsMovieMatchPanelExpanded
                ? new GridLength(_panelSplit.MovieMatchWeight, GridUnitType.Star)
                : GridLength.Auto;
            set
            {
                if (IsMovieMatchPanelExpanded && value.IsStar)
                    _panelSplit.SetMovieMatchWeight(value.Value);
            }
        }

        public GridLength ActivityLogRowHeight
        {
            get => IsActivityLogPanelExpanded
                ? new GridLength(_panelSplit.ActivityLogWeight, GridUnitType.Star)
                : GridLength.Auto;
            set
            {
                if (IsActivityLogPanelExpanded && value.IsStar)
                    _panelSplit.SetActivityLogWeight(value.Value);
            }
        }

        /// <summary>La barre de redimensionnement n'est active que si les deux cartes sont dépliées.</summary>
        public bool CanResizePanels => IsMovieMatchPanelExpanded && IsActivityLogPanelExpanded;

        /// <summary>Revient à la taille par défaut (2* / 1.3*), demandé depuis les Settings.</summary>
        public void ResetPanelSplit()
        {
            _panelSplit.Reset();
            OnPropertyChanged(nameof(MovieMatchRowHeight));
            OnPropertyChanged(nameof(ActivityLogRowHeight));
            _logger.Log($"[INFO] ↕ {UiTexts.LogPanelSizeReset}");
        }

        /// <summary>Enregistre la proportion courante (sans effet si l'option n'est pas cochée).</summary>
        public void SavePanelSplit() => _panelSplitStore.SaveRatio(_panelSplit.Ratio);

        public bool CanChooseAnotherMovie
        {
            get => _canChooseAnotherMovie;
            set
            {
                if (_canChooseAnotherMovie != value)
                {
                    _canChooseAnotherMovie = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsRenamed
        {
            get => _isRenamed;
            set
            {
                if (_isRenamed != value)
                {
                    _isRenamed = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(StatusBadgeText));
                    OnPropertyChanged(nameof(ProposedFileNameLabel));
                    OnPropertyChanged(nameof(IsStatusPending));
                }
            }
        }

        public string StatusBadgeText => HasSearchError ? UiTexts.StatusNotFound : IsRenamed ? UiTexts.StatusRenamed : UiTexts.StatusPending;
        public string ProposedFileNameLabel => IsRenamed ? UiTexts.CurrentNameLabel : UiTexts.ProposedNameLabel;

        public string MatchedMovieDisplay
        {
            get => _matchedMovieDisplay;
            set
            {
                if (_matchedMovieDisplay != value)
                {
                    _matchedMovieDisplay = value;
                    OnPropertyChanged();
                }
            }
        }

        public string ProposedFileName
        {
            get => _proposedFileName;
            set
            {
                if (_proposedFileName != value)
                {
                    _proposedFileName = value;
                    OnPropertyChanged();
                }
            }
        }

        public string ProviderBadge
        {
            get => _providerBadge;
            set
            {
                if (_providerBadge != value)
                {
                    _providerBadge = value;
                    OnPropertyChanged();
                }
            }
        }

        public string CandidatesCountText
        {
            get => _candidatesCountText;
            set
            {
                if (_candidatesCountText != value)
                {
                    _candidatesCountText = value;
                    OnPropertyChanged();
                }
            }
        }

        public string CommonDirectoryDisplay
        {
            get => _commonDirectoryDisplay;
            set
            {
                if (_commonDirectoryDisplay != value)
                {
                    _commonDirectoryDisplay = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool HasCommonDirectory
        {
            get => _hasCommonDirectory;
            set
            {
                if (_hasCommonDirectory != value)
                {
                    _hasCommonDirectory = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool KeepDirectoryTemporarily
        {
            get => _keepDirectoryTemporarily;
            set
            {
                if (_keepDirectoryTemporarily != value)
                {
                    _keepDirectoryTemporarily = value;
                    _frozenDirectory = value ? CommonDirectoryDisplay : "";
                    OnPropertyChanged();
                    RefreshCommonDirectory();
                }
            }
        }

        /// <summary>
        /// Piloté par la vue pendant un glisser-déposer au-dessus du panneau "Original Files",
        /// pour afficher un feedback visuel de survol (voir MainWindow.axaml.cs).
        /// </summary>
        public bool IsDragOverFiles
        {
            get => _isDragOverFiles;
            set
            {
                if (_isDragOverFiles != value)
                {
                    _isDragOverFiles = value;
                    OnPropertyChanged();
                }
            }
        }

        public ICommand OpenCommand { get; }
        public ICommand SearchCommand { get; }
        public ICommand RenameCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand SettingsCommand { get; }
        public ICommand VersionCommand { get; }
        public ICommand ToggleCandidatesCommand { get; }
        public ICommand ToggleMovieMatchPanelCommand { get; }
        public ICommand ToggleActivityLogPanelCommand { get; }
        public ICommand SelectCandidateCommand { get; }
        public ICommand CopyLogsCommand { get; }

        public TopLevel? TopLevel { get; set; }
        public SelectableTextBlock? LogTextBlock { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Signale que les settings enregistrés viennent d'être appliqués, pour l'écran Séries.</summary>
        public event EventHandler? SettingsApplied;

        private void SetBusy(bool busy)
        {
            if (TopLevel != null)
                TopLevel.Cursor = busy ? new Cursor(StandardCursorType.Wait) : Cursor.Default;
        }

        public MainViewModel(IPanelSplitStore? panelSplitStore = null,
            Func<IMovieSearchService>? searchServiceFactory = null,
            IInterfaceLanguageService? interfaceLanguageService = null)
        {
            _interfaceLanguageService = interfaceLanguageService;
            _searchServiceFactory = searchServiceFactory ?? BuildSearchService;
            _logger = new ObservableCollectionLogger(LogsCollection);

            var settings = SettingsManager.Load(SettingsManager.DefaultPath);
            _isActivityLogPanelExpanded = settings.OpenActivityLogPanelByDefault;
            _panelSplitStore = panelSplitStore ?? new SettingsPanelSplitStore(() => SettingsManager.DefaultPath);
            _panelSplit.ApplyRatio(_panelSplitStore.LoadRatio());
            var fileNameCleaner = new FileNameCleaner(_logger);
            IMovieApi movieApi = settings.MovieApiProvider == "OMDB"
                ? new OmdbApi(settings.OmdbApiKey, _logger)
                : new TmdbApi(MovieTitleLanguages.FromCode(settings.MovieTitleLanguage), _logger);
            var buildFileName = new BuildFileName();
            _fileRenamer = new FileRenamer(buildFileName, _logger);
            _searchService = new MovieSearchService(fileNameCleaner, movieApi, buildFileName, _logger);

            OpenCommand = new RelayCommand(async void (_) => await OnOpenAsync());
            SearchCommand = new RelayCommand(async void (_) => await OnSearchAsync());
            RenameCommand = new RelayCommand(_ => OnRename());
            ClearCommand = new RelayCommand(_ => OnClear());
            SettingsCommand = new RelayCommand(_ => OnSettings());
            VersionCommand = new RelayCommand(_ => OnVersion());
            ToggleCandidatesCommand = new RelayCommand(_ => IsCandidatesPanelOpen = !IsCandidatesPanelOpen);
            ToggleMovieMatchPanelCommand = new RelayCommand(_ => IsMovieMatchPanelExpanded = !IsMovieMatchPanelExpanded);
            ToggleActivityLogPanelCommand = new RelayCommand(_ => IsActivityLogPanelExpanded = !IsActivityLogPanelExpanded);
            SelectCandidateCommand = new RelayCommand(param => OnSelectCandidate(param as MovieCandidateItemViewModel));
            CopyLogsCommand = new RelayCommand(async void (_) => await OnCopyLogsAsync());

            LogsCollection.CollectionChanged += (_, _) => UpdateLogsText();
            FilesCollection.CollectionChanged += (_, _) => RefreshCommonDirectory();

            _logger.Log($"[INFO] ✓ {UiTexts.LogApplicationStarted}");
        }

        private void UpdateLogsText() => LogsText = string.Join("\n", LogsCollection);

        private async Task OnCopyLogsAsync()
        {
            if (TopLevel?.Clipboard == null)
                return;

            if (LogTextBlock?.CanCopy == true)
            {
                LogTextBlock.Copy();
                return;
            }

            if (!string.IsNullOrEmpty(LogsText))
                await TopLevel.Clipboard.SetTextAsync(LogsText);
        }

        private async Task OnOpenAsync()
        {
            try
            {
                if (TopLevel == null)
                {
                    _logger.Log($"[INFO] ✗ {UiTexts.LogTopLevelMissing}");
                    return;
                }

                _logger.Log($"[INFO] 📂 {UiTexts.LogOpeningFilePicker}");

                var settings = SettingsManager.Load(SettingsManager.DefaultPath);
                IStorageFolder? startFolder = null;
                var initialDir = !string.IsNullOrWhiteSpace(_frozenDirectory)
                    ? _frozenDirectory
                    : settings.InitialDirectory;
                if (!string.IsNullOrWhiteSpace(initialDir))
                    startFolder = await TopLevel.StorageProvider.TryGetFolderFromPathAsync(initialDir);

                var files = await TopLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = UiTexts.SelectVideoFiles,
                    AllowMultiple = true,
                    SuggestedStartLocation = startFolder,
                    FileTypeFilter =
                    [
                        new FilePickerFileType(UiTexts.VideoFiles)
                        {
                            Patterns = SupportedVideoFileTypes.Extensions.Select(ext => "*" + ext).ToArray()
                        },
                        new FilePickerFileType(UiTexts.AllFiles)
                        {
                            Patterns = ["*"]
                        }
                    ]
                });

                if (files.Count == 0)
                {
                    _logger.Log($"[INFO] ⊘ {UiTexts.LogSelectionCancelled}");
                    return;
                }

                AddFiles(files.Select(f => f.Path.LocalPath));
            }
            catch (Exception ex)
            {
                _logger.Log($"[INFO] ✗ {string.Format(UiTexts.LogOpenError, ex.Message)}");
            }
        }

        /// <summary>
        /// Remplace le contenu du panneau "Original Files" par les fichiers dont les chemins
        /// sont fournis. Méthode unique utilisée à la fois par le sélecteur de fichiers (OPEN)
        /// et par le glisser-déposer (<see cref="OnFilesDropped"/>), pour éviter toute
        /// duplication de la logique d'ajout.
        /// </summary>
        public void AddFiles(IEnumerable<string> filePaths)
        {
            var paths = filePaths as IReadOnlyCollection<string> ?? filePaths.ToList();
            if (paths.Count == 0)
                return;

            OnClear();

            foreach (var fullPath in paths)
            {
                _selectedFilePaths.Add(fullPath);

                long size;
                try { size = new FileInfo(fullPath).Length; }
                catch (IOException) { size = -1; }
                catch (UnauthorizedAccessException) { size = -1; }

                FilesCollection.Add(new FileEntryViewModel
                {
                    FileName = Path.GetFileName(fullPath),
                    FullPath = fullPath,
                    SizeInBytes = size
                });
            }

            _logger.Log($"[INFO] ✓ {string.Format(UiTexts.LogFilesLoaded, paths.Count)}");
        }

        /// <summary>
        /// Traite le résultat d'un glisser-déposer sur le panneau "Original Files"
        /// (voir MainWindow.axaml.cs / <see cref="DroppedFilesExtractor"/>). Remplace la liste
        /// existante uniquement si au moins un fichier valide a été déposé ; sinon la laisse
        /// intacte pour éviter qu'un drop invalide (dossier seul, extension non supportée)
        /// n'efface accidentellement la sélection en cours.
        /// </summary>
        public void OnFilesDropped(DroppedFilesResult result)
        {
            if (result.SupportedFilePaths.Count == 0)
            {
                _logger.Log($"[INFO] ⊘ {UiTexts.LogNoValidDroppedFile}");
            }
            else
            {
                _logger.Log($"[INFO] 📂 {UiTexts.LogFilesDropped}");
                AddFiles(result.SupportedFilePaths);
            }

            if (result.IgnoredFolderCount > 0)
                _logger.Log($"[INFO] ⊘ {string.Format(UiTexts.LogFoldersIgnored, result.IgnoredFolderCount)}");
            if (result.IgnoredUnsupportedFileCount > 0)
                _logger.Log($"[INFO] ⊘ {string.Format(UiTexts.LogUnsupportedFilesIgnored, result.IgnoredUnsupportedFileCount)}");
        }

        private IMovieSearchService BuildSearchService()
        {
            var settings = SettingsManager.Load(SettingsManager.DefaultPath);
            IMovieApi movieApi = settings.MovieApiProvider == "OMDB"
                ? new OmdbApi(settings.OmdbApiKey, _logger)
                : new TmdbApi(MovieTitleLanguages.FromCode(settings.MovieTitleLanguage), _logger);
            return new MovieSearchService(new FileNameCleaner(_logger), movieApi, new BuildFileName(), _logger);
        }

        private async Task OnSearchAsync()
        {
            if (_selectedFilePaths.Count == 0)
            {
                _logger.Log($"[INFO] ⊘ {UiTexts.LogNoFileInList}");
                return;
            }

            // Dès le début, et pas seulement en cas d'échec : RENAME ne doit jamais utiliser le film d'une
            // recherche précédente, qui n'est plus affiché
            ClearSearchResult();

            SetBusy(true);
            try
            {
                var settings = SettingsManager.Load(SettingsManager.DefaultPath);
                ProviderBadge = settings.MovieApiProvider == "OMDB" ? "OMDB" : "TMDB";

                _searchService = _searchServiceFactory();
                _searchResult = await _searchService.SearchAsync(_selectedFilePaths[0]);
                IsRenamed = false;
                IsCandidatesPanelOpen = false;
                HasSearchResult = true;
                HasSearchError = false;
                RefreshMatchDisplay();
            }
            catch (Exception ex)
            {
                _logger.Log($"[INFO] ✗ {string.Format(UiTexts.LogSearchError, ex.Message)}");
                HasSearchResult = false;
                HasSearchError = true;
                SearchErrorMessage = ex.Message;
                IsRenamed = false;
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void OnSelectCandidate(MovieCandidateItemViewModel? item)
        {
            if (item == null || _searchResult == null) return;

            var index = Candidates.IndexOf(item);
            if (index < 0 || index == _searchResult.SelectedIndex) return;

            _searchResult = _searchService.SelectCandidate(_searchResult, index);
            IsRenamed = false;
            IsCandidatesPanelOpen = false;
            RefreshMatchDisplay();
        }

        private void RefreshCommonDirectory()
        {
            if (FilesCollection.Count == 0)
            {
                HasCommonDirectory = !string.IsNullOrWhiteSpace(_frozenDirectory);
                CommonDirectoryDisplay = _frozenDirectory;
                return;
            }

            var firstDir = FilesCollection[0].DirectoryPath;
            var allSame = FilesCollection.All(f => string.Equals(f.DirectoryPath, firstDir, StringComparison.Ordinal));

            HasCommonDirectory = allSame;
            CommonDirectoryDisplay = allSame ? firstDir : "";
            if (!allSame)
                KeepDirectoryTemporarily = false;
            else if (KeepDirectoryTemporarily)
                _frozenDirectory = firstDir;

            foreach (var f in FilesCollection)
                f.ShowDirectorySubtitle = !allSame;
        }

        private void RefreshMatchDisplay()
        {
            if (_searchResult == null) return;

            var movie = _searchResult.MovieInfo;
            var directors = movie.Directors is { Count: > 0 } ? string.Join(", ", movie.Directors) : null;
            MatchedMovieDisplay = directors != null
                ? $"{movie.Title} ({movie.Year}) — {directors}"
                : $"{movie.Title} ({movie.Year})";
            ProposedFileName = _searchResult.NewFileName ?? "";
            CanChooseAnotherMovie = _searchResult.Candidates.Count > 1;
            RefreshCandidatesCountText();

            Candidates.Clear();
            for (var i = 0; i < _searchResult.Candidates.Count; i++)
            {
                var candidate = _searchResult.Candidates[i];
                var candidateDirectors = candidate.Directors is { Count: > 0 } ? string.Join(", ", candidate.Directors) : null;
                Candidates.Add(new MovieCandidateItemViewModel
                {
                    Title = candidate.Title ?? "",
                    Year = candidate.Year,
                    DirectorsDisplay = candidateDirectors,
                    IsSelected = i == _searchResult.SelectedIndex
                });
            }
        }

        private void RefreshCandidatesCountText() =>
            CandidatesCountText = CanChooseAnotherMovie && _searchResult != null
                ? string.Format(UiTexts.MoviesFoundCount, _searchResult.Candidates.Count)
                : "";

        private void OnRename()
        {
            if (_searchResult == null)
            {
                _logger.Log($"[INFO] ⊘ {UiTexts.LogSearchFirst}");
                return;
            }

            SetBusy(true);
            // Un nouvel essai qui échoue ne doit pas garder le badge du renommage précédent
            IsRenamed = false;
            try
            {
                _fileRenamer = new FileRenamer(new BuildFileName(), _logger);
                _logger.Log($"[BUILD - Rename] ✏️ {UiTexts.LogRenaming}");
                var newPath = _fileRenamer.Rename(_searchResult.FileNameInfo, _searchResult.MovieInfo);
                _searchResult.FileNameInfo.OriginalName = newPath;
                _searchResult.FileNameInfo.OriginalPath = Path.GetDirectoryName(newPath);
                UseRenamedFile(newPath);
                IsRenamed = true;
                _logger.Log($"[BUILD - Rename] ✓ {UiTexts.LogRenamed}");
            }
            catch (Exception ex)
            {
                _logger.Log($"[BUILD - Rename] ✗ {string.Format(UiTexts.LogRenameError, ex.Message)}");
            }
            finally
            {
                SetBusy(false);
            }
        }

        /// <summary>
        /// Après un renommage, la liste "Fichiers d'origine" et la prochaine recherche doivent
        /// porter sur le nouveau nom : l'ancien n'existe plus dans le répertoire.
        /// </summary>
        private void UseRenamedFile(string newPath)
        {
            if (_selectedFilePaths.Count == 0 || FilesCollection.Count == 0)
                return;

            _selectedFilePaths[0] = newPath;
            FilesCollection[0] = new FileEntryViewModel
            {
                FileName = Path.GetFileName(newPath),
                FullPath = newPath,
                SizeInBytes = FilesCollection[0].SizeInBytes
            };
        }

        private void ClearSearchResult()
        {
            _searchResult = null;
            HasSearchResult = false;
            HasSearchError = false;
            SearchErrorMessage = "";
            IsCandidatesPanelOpen = false;
            IsRenamed = false;
            MatchedMovieDisplay = "";
            ProposedFileName = "";
            ProviderBadge = "";
            CanChooseAnotherMovie = false;
            CandidatesCountText = "";
            Candidates.Clear();
        }

        private void OnClear()
        {
            ClearSearchResult();

            _selectedFilePaths.Clear();
            FilesCollection.Clear();

            LogsCollection.Clear();
        }

        public void OnSettings()
        {
            try
            {
                if (_settingsWindow != null)
                {
                    _settingsWindow.Activate();
                    return;
                }
                _logger.Log($"[INFO] ⚙️ {UiTexts.LogShowingSettings}");
                _settingsWindow = new SettingsWindow();
                _settingsWindow.Closed += (_, _) => _settingsWindow = null;
                _settingsWindow.PanelSplitResetRequested += (_, _) => ResetPanelSplit();
                _settingsWindow.InterfaceLanguageSaved += (_, _) => ApplyInterfaceLanguage();
                _settingsWindow.Show();
            }
            catch (Exception ex)
            {
                _logger.Log($"[INFO] ✗ {string.Format(UiTexts.LogSettingsError, ex.Message)}");
            }
        }

        /// <summary>
        /// Applique la langue enregistrée dans les settings. Les vues suivent d'elles-mêmes ; seuls les textes
        /// calculés ici sont à relire. Les lignes déjà écrites dans le journal restent dans leur langue.
        /// </summary>
        public void ApplyInterfaceLanguage()
        {
            _interfaceLanguageService?.Apply(SettingsManager.Load(SettingsManager.DefaultPath).InterfaceLanguage);

            OnPropertyChanged(nameof(StatusBadgeText));
            OnPropertyChanged(nameof(ProposedFileNameLabel));
            RefreshCandidatesCountText();
            foreach (var file in FilesCollection)
                file.RefreshTexts();
            SettingsApplied?.Invoke(this, EventArgs.Empty);
        }

        public void CloseChildWindows()
        {
            _settingsWindow?.Close();
            _versionWindow?.Close();
        }

        public void OnVersion()
        {
            try
            {
                if (_versionWindow != null)
                {
                    _versionWindow.Activate();
                    return;
                }
                _logger.Log($"[INFO] ℹ️ {UiTexts.LogShowingVersion}");
                _versionWindow = new VersionWindow();
                _versionWindow.Closed += (_, _) => _versionWindow = null;
                _versionWindow.Show();
            }
            catch (Exception ex)
            {
                _logger.Log($"[INFO] ✗ {string.Format(UiTexts.LogVersionError, ex.Message)}");
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
