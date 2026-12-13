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
        private readonly IDroppedFilesExtractor _droppedFilesExtractor = new DroppedFilesExtractor();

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

            Closing += (_, _) =>
            {
                _viewModel.SavePanelSplit();
                _viewModel.CloseChildWindows();
            };

            Title = ApplicationInfo.GetWindowTitle();

            SetWindowIcon();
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
