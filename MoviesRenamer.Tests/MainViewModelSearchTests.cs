using Moq;
using MoviesRenamer.Avalonia.ViewModels;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie qu'une nouvelle recherche oublie le film de la précédente : RENAME ne doit jamais utiliser
/// un résultat qui n'est plus affiché. Instancie un vrai MainViewModel : pas de parallélisation.
/// </summary>
[TestClass]
[DoNotParallelize]
public class MainViewModelSearchTests
{
    private string _directory = "";
    private string _path = "";

    [TestInitialize]
    public void Setup()
    {
        _directory = Directory.CreateTempSubdirectory().FullName;
        _path = Path.Combine(_directory, "Exemple.1995.mkv");
        File.WriteAllText(_path, "dummy content");
    }

    [TestCleanup]
    public void Cleanup() => Directory.Delete(_directory, true);

    /// <summary>Seul fichier du dossier, quel que soit son nom après un renommage.</summary>
    private string CurrentPath => Directory.GetFiles(_directory).Single();

    private static MovieSearchResult ResultFor(string path, string title)
    {
        var movie = new MovieInformation { Title = title, Year = 1995 };
        return new MovieSearchResult
        {
            FileNameInfo = new FileNameInformation
            {
                OriginalName = path, OriginalPath = Path.GetDirectoryName(path), Name = title, Year = 1995, Extension = ".mkv"
            },
            Candidates = [movie, new MovieInformation { Title = "Autre film", Year = 1995 }],
            MovieInfo = movie,
            NewFileName = title
        };
    }

    private static Mock<IMovieSearchService> SearchServiceFinding(string title)
    {
        var searchService = new Mock<IMovieSearchService>();
        searchService.Setup(service => service.SearchAsync(It.IsAny<string>()))
            .Returns((string filePath) => Task.FromResult(ResultFor(filePath, title)));
        return searchService;
    }

    private MainViewModel ViewModel(IMovieSearchService searchService)
    {
        var viewModel = new MainViewModel(searchServiceFactory: () => searchService);
        viewModel.AddFiles([_path]);
        return viewModel;
    }

    private MainViewModel ViewModelAfterSearch(IMovieSearchService searchService)
    {
        var viewModel = ViewModel(searchService);
        viewModel.SearchCommand.Execute(null);
        return viewModel;
    }

    /// <summary>Première recherche réussie ; la suivante donnera <paramref name="secondSearch"/>.</summary>
    private MainViewModel ViewModelAfterFirstSearch(Task<MovieSearchResult> secondSearch)
    {
        var searchService = new Mock<IMovieSearchService>();
        searchService.SetupSequence(service => service.SearchAsync(_path))
            .Returns(Task.FromResult(ResultFor(_path, "Exemple")))
            .Returns(secondSearch);
        return ViewModelAfterSearch(searchService.Object);
    }

    private static Task<MovieSearchResult> FailedSearch() =>
        Task.FromException<MovieSearchResult>(new InvalidOperationException("Clé API OMDb manquante"));

    private static Task<MovieSearchResult> PendingSearch() => new TaskCompletionSource<MovieSearchResult>().Task;

    [TestMethod]
    public void Search_MovieFound_ShowsResult()
    {
        //Arrange
        var viewModel = ViewModel(SearchServiceFinding("Exemple").Object);

        //Act
        viewModel.SearchCommand.Execute(null);

        //Assert
        Assert.IsTrue(viewModel.HasSearchResult);
        Assert.AreEqual("Exemple", viewModel.ProposedFileName);
    }

    [TestMethod]
    public void Search_FailureAfterSuccess_ShowsErrorInsteadOfPreviousMovie()
    {
        //Arrange
        var viewModel = ViewModelAfterFirstSearch(FailedSearch());

        //Act
        viewModel.SearchCommand.Execute(null);

        //Assert
        Assert.IsTrue(viewModel.HasSearchError);
        Assert.AreEqual("Clé API OMDb manquante", viewModel.SearchErrorMessage);
        Assert.AreEqual("", viewModel.ProposedFileName);
        Assert.IsEmpty(viewModel.Candidates);
    }

    [TestMethod]
    public void Search_StillRunning_HidesPreviousMovie()
    {
        //Arrange
        var viewModel = ViewModelAfterFirstSearch(PendingSearch());

        //Act
        viewModel.SearchCommand.Execute(null);

        //Assert
        Assert.IsFalse(viewModel.HasSearchResult);
    }

    [TestMethod]
    public void Rename_AfterFailedSearch_LeavesFile()
    {
        //Arrange
        var viewModel = ViewModelAfterFirstSearch(FailedSearch());
        viewModel.SearchCommand.Execute(null);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(File.Exists(_path));
        Assert.IsFalse(viewModel.IsRenamed);
    }

    [TestMethod]
    public void Rename_WhileSearchIsRunning_LeavesFile()
    {
        //Arrange
        var viewModel = ViewModelAfterFirstSearch(PendingSearch());
        viewModel.SearchCommand.Execute(null);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(File.Exists(_path));
        Assert.IsFalse(viewModel.IsRenamed);
    }

    [TestMethod]
    public void Rename_AfterSecondSearch_UsesItsMovie()
    {
        //Arrange
        var viewModel = ViewModelAfterFirstSearch(Task.FromResult(ResultFor(_path, "Exemple 2")));
        viewModel.SearchCommand.Execute(null);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(viewModel.IsRenamed);
        Assert.IsFalse(File.Exists(_path));
        Assert.AreEqual("Exemple 2", viewModel.ProposedFileName);
    }

    [TestMethod]
    public void Rename_Success_UpdatesFileList()
    {
        //Arrange
        var viewModel = ViewModelAfterSearch(SearchServiceFinding("Exemple 2").Object);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.AreNotEqual(_path, CurrentPath);
        Assert.AreEqual(CurrentPath, viewModel.FilesCollection[0].FullPath);
        Assert.AreEqual(Path.GetFileName(CurrentPath), viewModel.FilesCollection[0].FileName);
    }

    [TestMethod]
    public void Search_AfterRename_UsesRenamedFile()
    {
        //Arrange
        var searchService = SearchServiceFinding("Exemple 2");
        var viewModel = ViewModelAfterSearch(searchService.Object);
        viewModel.RenameCommand.Execute(null);

        //Act
        viewModel.SearchCommand.Execute(null);

        //Assert
        searchService.Verify(service => service.SearchAsync(CurrentPath), Times.Once);
    }

    [TestMethod]
    public void Rename_FileDeletedSinceSearch_IsNotMarkedAsRenamed()
    {
        //Arrange
        var viewModel = ViewModelAfterSearch(SearchServiceFinding("Exemple").Object);
        File.Delete(_path);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsFalse(viewModel.IsRenamed);
        Assert.IsFalse(viewModel.LogsCollection.Any(line => line.Contains("Fichier renommé avec succès")));
    }

    [TestMethod]
    public void Rename_FileDeletedSinceSearch_LogsMissingFile()
    {
        //Arrange
        var viewModel = ViewModelAfterSearch(SearchServiceFinding("Exemple").Object);
        File.Delete(_path);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(viewModel.LogsCollection.Any(line => line.Contains($"Fichier introuvable : {_path}")));
    }

    [TestMethod]
    public void Rename_FileDeletedAfterFirstRename_IsNoLongerMarkedAsRenamed()
    {
        //Arrange
        var viewModel = ViewModelAfterSearch(SearchServiceFinding("Exemple").Object);
        viewModel.RenameCommand.Execute(null);
        File.Delete(CurrentPath);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsFalse(viewModel.IsRenamed);
    }

    [TestMethod]
    public void Rename_Success_LogsIt()
    {
        //Arrange
        var viewModel = ViewModelAfterSearch(SearchServiceFinding("Exemple").Object);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(viewModel.LogsCollection.Any(line => line.Contains("Fichier renommé avec succès")));
    }
}
