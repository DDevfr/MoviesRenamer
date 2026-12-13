using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.LogicalTree;
using MoviesRenamer.Avalonia.ViewModels;
using MoviesRenamer.Avalonia.Views;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie, sur la vraie <see cref="MainWindow"/>, que le GridSplitter placé entre Movie Match
/// et Activity Log remonte bien les nouvelles hauteurs dans la ViewModel (liaison TwoWay des
/// RowDefinition). Instancie un vrai MainViewModel : pas de parallélisation.
/// </summary>
[TestClass]
[DoNotParallelize]
public class MainWindowPanelSplitterTests
{
    [TestMethod]
    public void GridSplitter_DragDown_EnlargesMovieMatchInViewModel()
    {
        Dispatcher.UIThread.InvokeAsync(() =>
        {
            //Arrange
            var window = new MainWindow();
            var viewModel = (MainViewModel)window.DataContext!;
            viewModel.IsMovieMatchPanelExpanded = true;
            viewModel.IsActivityLogPanelExpanded = true;

            var root = (Grid)window.Content!;
            root.Measure(new Size(1400, 900));
            root.Arrange(new Rect(0, 0, 1400, 900));

            var splitter = root.GetLogicalDescendants().OfType<GridSplitter>().Single();
            var ratioBefore = Ratio(viewModel);

            //Act
            splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragStartedEvent, Vector = default });
            splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(0, 100) });
            splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragCompletedEvent, Vector = new Vector(0, 100) });

            //Assert
            Assert.IsTrue(viewModel.MovieMatchRowHeight.IsStar);
            Assert.IsTrue(viewModel.ActivityLogRowHeight.IsStar);
            Assert.IsGreaterThan(ratioBefore + 0.05, Ratio(viewModel));
        }).GetAwaiter().GetResult();
    }

    private static double Ratio(MainViewModel viewModel) =>
        viewModel.MovieMatchRowHeight.Value / (viewModel.MovieMatchRowHeight.Value + viewModel.ActivityLogRowHeight.Value);
}

