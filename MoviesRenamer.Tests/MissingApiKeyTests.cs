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

    private static string SearchError(IMovieApi api) =>
        Assert.ThrowsExactly<InvalidOperationException>(
            () => api.SearchMovies(new FileNameInformation { Name = "Exemple", Year = 1995 })).Message;

    [TestMethod]
    public void SearchMovies_MissingOmdbKey_ThrowsExplicitMessage()
    {
        //Arrange
        var api = new OmdbApi("");

        //Act
        var message = SearchError(api);

        //Assert
        Assert.AreEqual("Clé API OMDb manquante : à renseigner dans Paramètres", message);
    }

    [TestMethod]
    public void SearchMovies_MissingTmdbKey_ThrowsExplicitMessage()
    {
        //Arrange
        UseSettings(new AppSettingsData());
        var api = new TmdbApi(MovieTitleLanguages.Default);

        //Act
        var message = SearchError(api);

        //Assert
        Assert.AreEqual("Clé API TMDB manquante : à renseigner dans Paramètres", message);
    }

    [TestMethod]
    [DataRow("OMDB", "OMDb")]
    [DataRow("TMDB", "TMDB")]
    public void Search_MissingApiKey_ReportsItInViewModel(string provider, string expectedLabel)
    {
        //Arrange — sans clé, le constructeur arrêtait l'application au démarrage
        UseSettings(new AppSettingsData { MovieApiProvider = provider });
        var moviePath = Path.Combine(_directory.FullName, "Exemple (1995).mkv");
        File.WriteAllText(moviePath, "dummy content");
        var viewModel = new MainViewModel();
        viewModel.AddFiles([moviePath]);

        //Act
        viewModel.SearchCommand.Execute(null);
        SpinWait.SpinUntil(() => !string.IsNullOrEmpty(viewModel.SearchErrorMessage), TimeSpan.FromSeconds(10));

        //Assert
        Assert.Contains($"Clé API {expectedLabel} manquante", viewModel.SearchErrorMessage);
    }
}
