using Avalonia.Controls;
using Avalonia.LogicalTree;
using MoviesRenamer.Avalonia.ViewModels;
using MoviesRenamer.Avalonia.Views;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie le passage du mode Films au mode Séries sur la vraie fenêtre. Instancie un vrai MainViewModel :
/// pas de parallélisation.
/// </summary>
[TestClass]
[DoNotParallelize]
public class SeriesModeTests
{
    private static AppModeViewModel Modes(MainWindow window) =>
        (AppModeViewModel)window.FindControl<StackPanel>("ActionBar")!.DataContext!;

    private static MainWindow WindowInSeriesMode()
    {
        var window = new MainWindow();
        Modes(window).IsSeriesMode = true;
        return window;
    }

    private static bool ShowsMovieFiles(MainWindow window) => window.FindControl<Border>("MovieFilesPanel")!.IsVisible;
    private static bool ShowsMovieMatch(MainWindow window) => window.FindControl<Grid>("MovieMatchPanel")!.IsVisible;
    private static int SeriesViewCount(MainWindow window) => window.GetLogicalDescendants().OfType<SeriesView>().Count();

    [TestMethod]
    public void Open_DefaultSettings_ShowsMovieScreen()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Act
            var window = new MainWindow();

            //Assert
            Assert.IsTrue(ShowsMovieFiles(window));
            Assert.AreEqual(0, SeriesViewCount(window));
        });
    }

    [TestMethod]
    public void IsSeriesMode_Enabled_ShowsSeriesScreen()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Arrange
            var window = new MainWindow();

            //Act
            Modes(window).IsSeriesMode = true;

            //Assert
            Assert.IsFalse(ShowsMovieFiles(window));
            Assert.IsFalse(ShowsMovieMatch(window));
            Assert.AreEqual(1, SeriesViewCount(window));
        });
    }

    [TestMethod]
    public void IsSeriesMode_Enabled_UsesSeriesCommands()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Arrange
            var modes = Modes(new MainWindow());

            //Act
            modes.IsSeriesMode = true;

            //Assert
            Assert.AreSame(modes.Series.OpenCommand, modes.OpenCommand);
        });
    }

    [TestMethod]
    public void IsSeriesMode_Enabled_NotifiesMovieMode()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Arrange
            var modes = Modes(new MainWindow());
            var notified = new List<string?>();
            modes.PropertyChanged += (_, e) => notified.Add(e.PropertyName);

            //Act
            modes.IsSeriesMode = true;

            //Assert
            Assert.Contains(nameof(AppModeViewModel.IsMovieMode), notified);
        });
    }

    [TestMethod]
    public void IsSeriesMode_Enabled_IsSaved()
    {
        TestSettingsFile.Run(new AppSettingsData(), path =>
        {
            //Arrange
            var modes = Modes(new MainWindow());

            //Act
            modes.IsSeriesMode = true;

            //Assert
            Assert.IsTrue(SettingsManager.Load(path).SeriesMode);
        });
    }

    [TestMethod]
    public void IsMovieMode_BackFromSeries_ShowsMovieScreen()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Arrange
            var window = WindowInSeriesMode();

            //Act
            Modes(window).IsMovieMode = true;

            //Assert
            Assert.IsTrue(ShowsMovieFiles(window));
        });
    }

    [TestMethod]
    public void IsMovieMode_BackFromSeries_UsesMovieCommands()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Arrange
            var modes = Modes(WindowInSeriesMode());

            //Act
            modes.IsMovieMode = true;

            //Assert
            Assert.AreSame(modes.Movies.OpenCommand, modes.OpenCommand);
        });
    }

    [TestMethod]
    public void IsMovieMode_BackFromSeries_IsSaved()
    {
        TestSettingsFile.Run(new AppSettingsData(), path =>
        {
            //Arrange
            var modes = Modes(WindowInSeriesMode());

            //Act
            modes.IsMovieMode = true;

            //Assert
            Assert.IsFalse(SettingsManager.Load(path).SeriesMode);
        });
    }

    [TestMethod]
    public void IsMovieMode_BackFromSeries_KeepsMovieFiles()
    {
        TestSettingsFile.Run(new AppSettingsData(), path =>
        {
            //Arrange
            var modes = Modes(new MainWindow());
            modes.Movies.AddFiles([path]);
            modes.IsSeriesMode = true;

            //Act
            modes.IsMovieMode = true;

            //Assert
            Assert.HasCount(1, modes.Movies.FilesCollection);
        });
    }
}
