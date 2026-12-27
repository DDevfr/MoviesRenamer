using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Avalonia.ViewModels;
using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia.Views
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        private readonly AppModeViewModel _modeViewModel;
        private readonly IDroppedFilesExtractor _droppedFilesExtractor = new DroppedFilesExtractor();
        private SeriesView? _seriesView;

        public MainWindow() : this(null)
        {
        }

        public MainWindow(IInterfaceLanguageService? interfaceLanguageService)
        {
            InitializeComponent();

            _viewModel = new MainViewModel(interfaceLanguageService: interfaceLanguageService);
            _viewModel.TopLevel = this;
            _viewModel.LogTextBlock = LogSelectableText;
            DataContext = _viewModel;

            _modeViewModel = CreateModeViewModel();
            ActionBar.DataContext = _modeViewModel;
            MovieModeSelector.DataContext = _modeViewModel;
            _modeViewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(AppModeViewModel.IsSeriesMode))
                    ShowCurrentMode();
            };
            _modeViewModel.Series.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SeriesViewModel.IsBusy))
                    Cursor = _modeViewModel.Series.IsBusy ? new Cursor(StandardCursorType.Wait) : Cursor.Default;
            };
            ShowCurrentMode();

            Closing += (_, _) =>
            {
                _viewModel.SavePanelSplit();
                _viewModel.CloseChildWindows();
            };

            Title = ApplicationInfo.GetWindowTitle();

            SetWindowIcon();
        }

        private AppModeViewModel CreateModeViewModel()
        {
            var logger = new ObservableCollectionLogger(_viewModel.LogsCollection);
            var series = new SeriesViewModel(
                logger,
                () => SeriesSearchServiceFactory.Create(logger),
                new EpisodeRenamer(logger),
                new VideoFilePicker(this),
                _viewModel.IsActivityLogPanelExpanded);

            return new AppModeViewModel(_viewModel, series, new SettingsAppModeStore(() => SettingsManager.DefaultPath));
        }

        /// <summary>
        /// Affiche l'écran Films ou Séries. Celui des séries n'est créé qu'au premier passage dans ce mode.
        /// </summary>
        private void ShowCurrentMode()
        {
            var isSeriesMode = _modeViewModel.IsSeriesMode;
            if (isSeriesMode && _seriesView == null)
            {
                _seriesView = new SeriesView { DataContext = _modeViewModel };
                SeriesHost.Content = _seriesView;
            }

            MovieFilesPanel.IsVisible = !isSeriesMode;
            MovieMatchPanel.IsVisible = !isSeriesMode;
            SeriesHost.IsVisible = isSeriesMode;
            _viewModel.LogTextBlock = isSeriesMode ? _seriesView!.LogTextBlock : LogSelectableText;
        }

        /// <summary>
        /// Glisser-déposer de fichiers depuis l'explorateur de l'OS (Windows Explorer,
        /// Nautilus, etc.) sur le panneau "Original Files". Ce code-behind ne fait que de la
        /// glue UI : il traduit les événements Avalonia en appels vers l'abstraction
        /// <see cref="IDroppedFilesExtractor"/> puis délègue la logique métier à la ViewModel.
        /// </summary>
        private void OriginalFilesBorder_OnDragEnter(object? sender, DragEventArgs e)
        {
            _viewModel.IsDragOverFiles = e.DataTransfer.Contains(DataFormat.File);
        }

        private void OriginalFilesBorder_OnDragOver(object? sender, DragEventArgs e)
        {
            e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void OriginalFilesBorder_OnDragLeave(object? sender, RoutedEventArgs e)
        {
            _viewModel.IsDragOverFiles = false;
        }

        private void OriginalFilesBorder_OnDrop(object? sender, DragEventArgs e)
        {
            _viewModel.IsDragOverFiles = false;

            var result = _droppedFilesExtractor.Extract(e.DataTransfer);
            _viewModel.OnFilesDropped(result);
        }

        private void SetWindowIcon()
        {
            try
            {
                var uri = new Uri("avares://MoviesRenamer.Avalonia/Assets/MoviesRenamer.png");
                using var stream = AssetLoader.Open(uri);
                Icon = new WindowIcon(stream);
            }
            catch
            {
                // Icône par défaut si le chargement échoue
            }
        }
    }
}
