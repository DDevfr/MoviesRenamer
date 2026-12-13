using MoviesRenamer.Avalonia.ViewModels;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Tests;

/// <summary>
/// Sans clé API, l'application doit démarrer et signaler la clé manquante à la recherche. Remplace
/// temporairement <see cref="SettingsManager.PathOverride"/> : pas de parallélisation.
/// </summary>
[TestClass]
[DoNotParallelize]
public class MissingApiKeyTests
{
    private DirectoryInfo _directory = null!;
    private string? _previousPath;

    [TestInitialize]
    public void Setup()
    {
        _directory = Directory.CreateTempSubdirectory();
        _previousPath = SettingsManager.PathOverride;
    }

    [TestCleanup]
    public void Cleanup()
    {
        SettingsManager.PathOverride = _previousPath;
        _directory.Delete(true);
    }

    private void UseSettings(AppSettingsData data)
    {
        var path = Path.Combine(_directory.FullName, "AppSettings.json");
        SettingsManager.Save(path, data);
        SettingsManager.PathOverride = path;
    }

    [TestMethod]
    [DataRow("OMDB", "OMDb")]
    [DataRow("TMDB", "TMDB")]
    public void SearchMovies_MissingApiKey_ThrowsExplicitMessage(string provider, string expectedLabel)
    {
        //Arrange
        UseSettings(new AppSettingsData());
        IMovieApi api = provider == "OMDB" ? new OmdbApi("") : new TmdbApi(MovieTitleLanguages.Default);

        //Act
        var exception = Assert.ThrowsExactly<InvalidOperationException>(
            () => api.SearchMovies(new FileNameInformation { Name = "Exemple", Year = 1995 }));

        //Assert
        Assert.AreEqual($"Clé API {expectedLabel} manquante : à renseigner dans Paramètres", exception.Message);
    }

    [TestMethod]
    [DataRow("OMDB", "OMDb")]
    [DataRow("TMDB", "TMDB")]
    public void MainViewModel_MissingApiKey_StartsAndReportsItOnSearch(string provider, string expectedLabel)
    {
        //Arrange
        UseSettings(new AppSettingsData { MovieApiProvider = provider });
        var moviePath = Path.Combine(_directory.FullName, "Exemple (1995).mkv");
        File.WriteAllText(moviePath, "dummy content");

        //Act
        var viewModel = new MainViewModel();
        viewModel.AddFiles([moviePath]);
        viewModel.SearchCommand.Execute(null);
        var hasError = SpinWait.SpinUntil(() => !string.IsNullOrEmpty(viewModel.SearchErrorMessage), TimeSpan.FromSeconds(10));

        //Assert
        Assert.IsTrue(hasError);
        Assert.Contains($"Clé API {expectedLabel} manquante", viewModel.SearchErrorMessage);
    }
}
