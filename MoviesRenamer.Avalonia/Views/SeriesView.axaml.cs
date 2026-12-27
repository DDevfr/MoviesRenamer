using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Avalonia.ViewModels;

namespace MoviesRenamer.Avalonia.Views;

/// <summary>Écran Séries. Ce code-behind transmet le glisser-déposer à la ViewModel et place le curseur dans la saisie d'un nom.</summary>
public partial class SeriesView : UserControl
{
    private readonly IDroppedFilesExtractor _droppedFilesExtractor = new DroppedFilesExtractor();

    public SeriesView() => InitializeComponent();

    /// <summary>Texte du journal, dont le bouton Copier reprend la sélection.</summary>
    public SelectableTextBlock LogTextBlock => LogSelectableText;

    private SeriesViewModel? Series => (DataContext as AppModeViewModel)?.Series;

    private void Episodes_OnDragEnter(object? sender, DragEventArgs e) =>
        SetDragOver(e.DataTransfer.Contains(DataFormat.File));

    private void Episodes_OnDragOver(object? sender, DragEventArgs e) =>
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;

    private void Episodes_OnDragLeave(object? sender, RoutedEventArgs e) => SetDragOver(false);

    private void Episodes_OnDrop(object? sender, DragEventArgs e)
    {
        SetDragOver(false);
        Series?.OnFilesDropped(_droppedFilesExtractor.Extract(e.DataTransfer));
    }

    /// <summary>Le clic précède la commande qui ouvre la saisie : le curseur y est placé juste après.</summary>
    private void EditName_OnClick(object? sender, RoutedEventArgs e)
    {
        var row = (sender as Control)?.FindLogicalAncestorOfType<Border>();
        Dispatcher.UIThread.Post(() =>
        {
            var editor = row?.GetLogicalDescendants().OfType<TextBox>().FirstOrDefault();
            if (editor is not { IsEffectivelyVisible: true })
                return;

            editor.Focus();
            editor.CaretIndex = editor.Text?.Length ?? 0;
        });
    }

    private void SetDragOver(bool isDragOver)
    {
        if (Series != null)
            Series.IsDragOver = isDragOver;
    }
}
