using Avalonia.Input;
using Avalonia.Platform.Storage;
using Moq;
using MoviesRenamer.Avalonia.Services;

namespace MoviesRenamer.Tests
{
    [TestClass]
    public class DroppedFilesExtractorTests
    {
        private static Uri MakeUri(string fileName) => new("file:///dropped/" + fileName);

        private static IStorageItem MockFile(string fileName)
        {
            var mock = new Mock<IStorageFile>();
            mock.Setup(f => f.Path).Returns(MakeUri(fileName));
            return mock.Object;
        }

        private static IStorageItem MockFolder(string folderName)
        {
            var mock = new Mock<IStorageFolder>();
            mock.Setup(f => f.Path).Returns(MakeUri(folderName));
            return mock.Object;
        }

        private static DataTransfer BuildDataTransfer(params IStorageItem[] items)
        {
            var transfer = new DataTransfer();
            foreach (var item in items)
                transfer.Add(DataTransferItem.CreateFile(item));
            return transfer;
        }

        [TestMethod]
        public void Extract_WithSupportedVideoFiles_ReturnsAllFilePaths()
        {
            //Arrange
            var extractor = new DroppedFilesExtractor();
            var dataTransfer = BuildDataTransfer(MockFile("movie1.mkv"), MockFile("movie2.mp4"));

            //Act
            var result = extractor.Extract(dataTransfer);

            //Assert
            Assert.AreEqual(2, result.SupportedFilePaths.Count);
            Assert.AreEqual(0, result.IgnoredFolderCount);
            Assert.AreEqual(0, result.IgnoredUnsupportedFileCount);
        }

        [TestMethod]
        public void Extract_WithUnsupportedExtension_IsIgnoredAndCounted()
        {
            //Arrange
            var extractor = new DroppedFilesExtractor();
            var dataTransfer = BuildDataTransfer(MockFile("movie.mkv"), MockFile("readme.txt"));

            //Act
            var result = extractor.Extract(dataTransfer);

            //Assert
            Assert.AreEqual(1, result.SupportedFilePaths.Count);
            Assert.IsTrue(result.SupportedFilePaths[0].EndsWith("movie.mkv"));
            Assert.AreEqual(1, result.IgnoredUnsupportedFileCount);
            Assert.AreEqual(0, result.IgnoredFolderCount);
        }

        [TestMethod]
        public void Extract_WithFolderItem_IsIgnoredAndCounted()
        {
            //Arrange
            var extractor = new DroppedFilesExtractor();
            var dataTransfer = BuildDataTransfer(MockFile("movie.mkv"), MockFolder("SomeFolder"));

            //Act
            var result = extractor.Extract(dataTransfer);

            //Assert
            Assert.AreEqual(1, result.SupportedFilePaths.Count);
            Assert.AreEqual(1, result.IgnoredFolderCount);
            Assert.AreEqual(0, result.IgnoredUnsupportedFileCount);
        }

        [TestMethod]
        public void Extract_ExtensionComparison_IsCaseInsensitive()
        {
            //Arrange
            var extractor = new DroppedFilesExtractor();
            var dataTransfer = BuildDataTransfer(MockFile("MOVIE.MKV"));

            //Act
            var result = extractor.Extract(dataTransfer);

            //Assert
            Assert.AreEqual(1, result.SupportedFilePaths.Count);
        }

        [TestMethod]
        public void Extract_WhenDataTransferHasNoFiles_ReturnsEmptyResult()
        {
            //Arrange
            var extractor = new DroppedFilesExtractor();
            var dataTransfer = new DataTransfer();

            //Act
            var result = extractor.Extract(dataTransfer);

            //Assert
            Assert.AreEqual(0, result.SupportedFilePaths.Count);
            Assert.AreEqual(0, result.IgnoredFolderCount);
            Assert.AreEqual(0, result.IgnoredUnsupportedFileCount);
        }

        [TestMethod]
        public void Extract_WithMixOfValidInvalidAndFolders_PartitionsCorrectly()
        {
            //Arrange
            var extractor = new DroppedFilesExtractor();
            var dataTransfer = BuildDataTransfer(
                MockFile("movie1.mkv"),
                MockFile("movie2.mp4"),
                MockFile("notes.txt"),
                MockFolder("Extras"));

            //Act
            var result = extractor.Extract(dataTransfer);

            //Assert
            Assert.AreEqual(2, result.SupportedFilePaths.Count);
            Assert.AreEqual(1, result.IgnoredFolderCount);
            Assert.AreEqual(1, result.IgnoredUnsupportedFileCount);
        }
    }
}
