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
    private const string OriginalFileName = "Exemple.1995.mkv";

    private static void WithMovieFile(Action<string> test)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, OriginalFileName);
            File.WriteAllText(path, "dummy content");
            test(path);
        }
        finally
        {
            directory.Delete(true);
        }
    }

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

    private static MainViewModel ViewModelWithFirstSearchDone(string path, Task<MovieSearchResult> secondSearch)
    {
        var searchService = new Mock<IMovieSearchService>();
        searchService.SetupSequence(service => service.SearchAsync(path))
            .Returns(Task.FromResult(ResultFor(path, "Exemple")))
            .Returns(secondSearch);

        var viewModel = new MainViewModel(searchServiceFactory: () => searchService.Object);
        viewModel.AddFiles([path]);
        viewModel.SearchCommand.Execute(null);
        Assert.IsTrue(viewModel.HasSearchResult);
        return viewModel;
    }

    [TestMethod]
    public void Rename_AfterFailedSearch_DoesNotUsePreviousResult()
    {
        WithMovieFile(path =>
        {
            //Arrange
            var viewModel = ViewModelWithFirstSearchDone(path,
                Task.FromException<MovieSearchResult>(new InvalidOperationException("Clé API OMDb manquante")));
            viewModel.SearchCommand.Execute(null);

            //Act
            viewModel.RenameCommand.Execute(null);

            //Assert
            Assert.IsTrue(File.Exists(path));
            Assert.IsFalse(viewModel.IsRenamed);
            Assert.IsTrue(viewModel.HasSearchError);
            Assert.AreEqual("Clé API OMDb manquante", viewModel.SearchErrorMessage);
            Assert.AreEqual("", viewModel.ProposedFileName);
            Assert.IsEmpty(viewModel.Candidates);
        });
    }

    [TestMethod]
    public void Rename_WhileSearchIsRunning_DoesNotUsePreviousResult()
    {
        WithMovieFile(path =>
        {
            //Arrange
            var pendingSearch = new TaskCompletionSource<MovieSearchResult>();
            var viewModel = ViewModelWithFirstSearchDone(path, pendingSearch.Task);
            viewModel.SearchCommand.Execute(null);

            //Act
            viewModel.RenameCommand.Execute(null);

            //Assert
            Assert.IsTrue(File.Exists(path));
            Assert.IsFalse(viewModel.IsRenamed);
            Assert.IsFalse(viewModel.HasSearchResult);
        });
    }

    [TestMethod]
    public void Rename_AfterSuccessfulSearch_RenamesFile()
    {
        WithMovieFile(path =>
        {
            //Arrange
            var viewModel = ViewModelWithFirstSearchDone(path, Task.FromResult(ResultFor(path, "Exemple 2")));
            viewModel.SearchCommand.Execute(null);

            //Act
            viewModel.RenameCommand.Execute(null);

            //Assert
            Assert.IsTrue(viewModel.IsRenamed);
            Assert.IsFalse(File.Exists(path));
            Assert.AreEqual("Exemple 2", viewModel.ProposedFileName);
        });
    }

    [TestMethod]
    public void Rename_FileDeletedSinceSearch_IsNotMarkedAsRenamed()
    {
        WithMovieFile(path =>
        {
            //Arrange
            var viewModel = ViewModelWithFirstSearchDone(path, Task.FromResult(ResultFor(path, "Exemple 2")));
            File.Delete(path);

            //Act
            viewModel.RenameCommand.Execute(null);

            //Assert
            Assert.IsFalse(viewModel.IsRenamed);
            Assert.IsFalse(viewModel.LogsCollection.Any(line => line.Contains("Fichier renommé avec succès")));
            Assert.IsTrue(viewModel.LogsCollection.Any(line => line.Contains($"Fichier introuvable : {path}")));
        });
    }

    [TestMethod]
    public void Rename_FileDeletedAfterFirstRename_IsNoLongerMarkedAsRenamed()
    {
        WithMovieFile(path =>
        {
            //Arrange
            var viewModel = ViewModelWithFirstSearchDone(path, Task.FromResult(ResultFor(path, "Exemple 2")));
            viewModel.RenameCommand.Execute(null);
            Assert.IsTrue(viewModel.IsRenamed);
            File.Delete(Directory.GetFiles(Path.GetDirectoryName(path)!).Single());

            //Act
            viewModel.RenameCommand.Execute(null);

            //Assert
            Assert.IsFalse(viewModel.IsRenamed);
        });
    }

    [TestMethod]
    public void Search_AfterRename_UsesRenamedFile()
    {
        WithMovieFile(path =>
        {
            //Arrange
            var searchService = new Mock<IMovieSearchService>();
            searchService.Setup(service => service.SearchAsync(It.IsAny<string>()))
                .Returns((string filePath) => Task.FromResult(ResultFor(filePath, "Exemple 2")));
            var viewModel = new MainViewModel(searchServiceFactory: () => searchService.Object);
            viewModel.AddFiles([path]);
            viewModel.SearchCommand.Execute(null);
            viewModel.RenameCommand.Execute(null);
            Assert.IsTrue(viewModel.IsRenamed);
            var renamedPath = Directory.GetFiles(Path.GetDirectoryName(path)!).Single();
            Assert.AreNotEqual(path, renamedPath);

            //Act
            viewModel.SearchCommand.Execute(null);

            //Assert
            searchService.Verify(service => service.SearchAsync(renamedPath), Times.Once);
            Assert.AreEqual(renamedPath, viewModel.FilesCollection[0].FullPath);
            Assert.AreEqual(Path.GetFileName(renamedPath), viewModel.FilesCollection[0].FileName);
        });
    }
}
