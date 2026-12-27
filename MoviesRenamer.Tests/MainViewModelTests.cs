using Avalonia.Controls;
using Moq;
using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Avalonia.ViewModels;

namespace MoviesRenamer.Tests
{
    /// <summary>
    /// Chaque test construit un MainViewModel réel, dont le logger passe par
    /// Avalonia.Threading.Dispatcher.UIThread. Sous exécution parallèle (plusieurs threads
    /// appelant simultanément Dispatcher.UIThread.InvokeAsync(...).GetAwaiter().GetResult()
    /// dans l'environnement Avalonia "headless" de test), on observe un blocage par
    /// épuisement du thread pool. On désactive donc la parallélisation pour cette classe
    /// uniquement (les autres classes de tests ne sont pas affectées).
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class MainViewModelTests
    {
        private string _tempDir = "";

        [TestInitialize]
        public void Setup()
        {
            _tempDir = Directory.CreateTempSubdirectory().FullName;
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }

        private string CreateTempFile(string fileName)
        {
            var path = Path.Combine(_tempDir, fileName);
            File.WriteAllText(path, "dummy content");
            return path;
        }

        [TestMethod]
        public void AddFiles_WithValidPaths_PopulatesFilesCollection()
        {
            //Arrange
            var viewModel = new MainViewModel();
            var file1 = CreateTempFile("movie1.mkv");
            var file2 = CreateTempFile("movie2.mp4");

            //Act
            viewModel.AddFiles([file1, file2]);

            //Assert
            CollectionAssert.AreEquivalent(
                new[] { "movie1.mkv", "movie2.mp4" },
                viewModel.FilesCollection.Select(f => f.FileName).ToArray());
        }

        [TestMethod]
        public void AddFiles_CalledTwice_ReplacesPreviousList()
        {
            //Arrange
            var viewModel = new MainViewModel();
            var firstFile = CreateTempFile("first.mkv");
            var secondFile = CreateTempFile("second.mkv");
            viewModel.AddFiles([firstFile]);

            //Act
            viewModel.AddFiles([secondFile]);

            //Assert
            Assert.AreEqual(1, viewModel.FilesCollection.Count);
            Assert.AreEqual("second.mkv", viewModel.FilesCollection[0].FileName);
        }

        [TestMethod]
        public void AddFiles_WithFilesInSameDirectory_SetsHasCommonDirectoryTrue()
        {
            //Arrange
            var viewModel = new MainViewModel();
            var file1 = CreateTempFile("movie1.mkv");
            var file2 = CreateTempFile("movie2.mkv");

            //Act
            viewModel.AddFiles([file1, file2]);

            //Assert
            Assert.IsTrue(viewModel.HasCommonDirectory);
            Assert.AreEqual(_tempDir, viewModel.CommonDirectoryDisplay);
        }

        [TestMethod]
        public void OnFilesDropped_WithNoSupportedFiles_DoesNotModifyFilesCollection()
        {
            //Arrange
            var viewModel = new MainViewModel();
            var existingFile = CreateTempFile("existing.mkv");
            viewModel.AddFiles([existingFile]);

            var droppedResult = new DroppedFilesResult([], IgnoredFolderCount: 1, IgnoredUnsupportedFileCount: 0);

            //Act
            viewModel.OnFilesDropped(droppedResult);

            //Assert
            Assert.AreEqual(1, viewModel.FilesCollection.Count);
            Assert.AreEqual("existing.mkv", viewModel.FilesCollection[0].FileName);
        }

        [TestMethod]
        public void OnFilesDropped_WithSupportedFiles_AddsThemToFilesCollection()
        {
            //Arrange
            var viewModel = new MainViewModel();
            var droppedFile = CreateTempFile("dropped.mkv");
            var droppedResult = new DroppedFilesResult([droppedFile], IgnoredFolderCount: 0, IgnoredUnsupportedFileCount: 0);

            //Act
            viewModel.OnFilesDropped(droppedResult);

            //Assert
            Assert.AreEqual(1, viewModel.FilesCollection.Count);
            Assert.AreEqual("dropped.mkv", viewModel.FilesCollection[0].FileName);
        }

        [TestMethod]
        public void OnFilesDropped_WithIgnoredFolder_LogsIt()
        {
            //Arrange
            var viewModel = new MainViewModel();
            var droppedResult = new DroppedFilesResult([CreateTempFile("dropped.mkv")], IgnoredFolderCount: 1, IgnoredUnsupportedFileCount: 0);

            //Act
            viewModel.OnFilesDropped(droppedResult);

            //Assert
            Assert.IsTrue(viewModel.LogsCollection.Any(log => log.Contains('1') && log.Contains("dossier")));
        }

        [TestMethod]
        public void OnFilesDropped_WithUnsupportedFiles_LogsThem()
        {
            //Arrange
            var viewModel = new MainViewModel();
            var droppedResult = new DroppedFilesResult([CreateTempFile("dropped.mkv")], IgnoredFolderCount: 0, IgnoredUnsupportedFileCount: 2);

            //Act
            viewModel.OnFilesDropped(droppedResult);

            //Assert
            Assert.IsTrue(viewModel.LogsCollection.Any(log => log.Contains('2') && log.Contains("non supporté")));
        }

        private static MainViewModel CreateViewModelWithStoredRatio(double? ratio, out Mock<IPanelSplitStore> store)
        {
            store = new Mock<IPanelSplitStore>();
            store.Setup(s => s.LoadRatio()).Returns(ratio);
            var viewModel = new MainViewModel(store.Object)
            {
                IsMovieMatchPanelExpanded = true,
                IsActivityLogPanelExpanded = true
            };
            return viewModel;
        }

        [TestMethod]
        public void Constructor_NoStoredRatio_UsesDefaultRowHeights()
        {
            //Act
            var viewModel = CreateViewModelWithStoredRatio(null, out _);

            //Assert
            Assert.AreEqual(new GridLength(2, GridUnitType.Star), viewModel.MovieMatchRowHeight);
            Assert.AreEqual(new GridLength(1.3, GridUnitType.Star), viewModel.ActivityLogRowHeight);
        }

        [TestMethod]
        public void Constructor_StoredRatio_AppliesItToRowHeights()
        {
            //Act
            var viewModel = CreateViewModelWithStoredRatio(0.25, out _);

            //Assert
            Assert.AreEqual(0.25, viewModel.MovieMatchRowHeight.Value, 1e-9);
            Assert.AreEqual(0.75, viewModel.ActivityLogRowHeight.Value, 1e-9);
        }

        [TestMethod]
        public void MovieMatchRowHeight_SetStarValue_IsKept()
        {
            //Arrange
            var viewModel = CreateViewModelWithStoredRatio(null, out _);

            //Act
            viewModel.MovieMatchRowHeight = new GridLength(450, GridUnitType.Star);

            //Assert
            Assert.AreEqual(new GridLength(450, GridUnitType.Star), viewModel.MovieMatchRowHeight);
        }

        [TestMethod]
        public void ActivityLogRowHeight_SetStarValue_IsKept()
        {
            //Arrange
            var viewModel = CreateViewModelWithStoredRatio(null, out _);

            //Act
            viewModel.ActivityLogRowHeight = new GridLength(150, GridUnitType.Star);

            //Assert
            Assert.AreEqual(new GridLength(150, GridUnitType.Star), viewModel.ActivityLogRowHeight);
        }

        [TestMethod]
        public void MovieMatchRowHeight_PanelCollapsed_IsAuto()
        {
            //Arrange
            var viewModel = CreateViewModelWithStoredRatio(null, out _);

            //Act
            viewModel.IsMovieMatchPanelExpanded = false;

            //Assert
            Assert.AreEqual(GridLength.Auto, viewModel.MovieMatchRowHeight);
        }

        [TestMethod]
        public void MovieMatchRowHeight_SetWhileCollapsed_IsIgnored()
        {
            //Arrange
            var viewModel = CreateViewModelWithStoredRatio(null, out _);
            viewModel.IsMovieMatchPanelExpanded = false;
            viewModel.MovieMatchRowHeight = new GridLength(450, GridUnitType.Star);

            //Act
            viewModel.IsMovieMatchPanelExpanded = true;

            //Assert
            Assert.AreEqual(new GridLength(2, GridUnitType.Star), viewModel.MovieMatchRowHeight);
        }

        [TestMethod]
        public void CanResizePanels_BothPanelsExpanded_IsTrue()
        {
            //Act
            var viewModel = CreateViewModelWithStoredRatio(null, out _);

            //Assert
            Assert.IsTrue(viewModel.CanResizePanels);
        }

        [TestMethod]
        public void CanResizePanels_OnePanelCollapsed_IsFalse()
        {
            //Arrange
            var viewModel = CreateViewModelWithStoredRatio(null, out _);

            //Act
            viewModel.IsActivityLogPanelExpanded = false;

            //Assert
            Assert.IsFalse(viewModel.CanResizePanels);
        }

        [TestMethod]
        public void ResetPanelSplit_AfterResize_RestoresDefaultRowHeights()
        {
            //Arrange
            var viewModel = CreateViewModelWithStoredRatio(0.2, out _);
            viewModel.MovieMatchRowHeight = new GridLength(900, GridUnitType.Star);

            //Act
            viewModel.ResetPanelSplit();

            //Assert
            Assert.AreEqual(new GridLength(2, GridUnitType.Star), viewModel.MovieMatchRowHeight);
            Assert.AreEqual(new GridLength(1.3, GridUnitType.Star), viewModel.ActivityLogRowHeight);
        }

        [TestMethod]
        public void SavePanelSplit_AfterResize_SavesCurrentRatio()
        {
            //Arrange
            var viewModel = CreateViewModelWithStoredRatio(null, out var store);
            viewModel.MovieMatchRowHeight = new GridLength(300, GridUnitType.Star);
            viewModel.ActivityLogRowHeight = new GridLength(100, GridUnitType.Star);

            //Act
            viewModel.SavePanelSplit();

            //Assert
            store.Verify(s => s.SaveRatio(It.Is<double>(r => Math.Abs(r - 0.75) < 1e-9)), Times.Once);
        }
    }
}
