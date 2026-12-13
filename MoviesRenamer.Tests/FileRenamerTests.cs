using Moq;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Tests
{
    [TestClass]
    public class FileRenamerTests
    {
        [TestMethod]
        public void Rename_TitleWithForbiddenWindowsCharacters_AreAllSanitized()
        {
            //Arrange
            var tempDir = Directory.CreateTempSubdirectory().FullName;
            var originalFile = Path.Combine(tempDir, "original.mkv");
            File.WriteAllText(originalFile, string.Empty);

            var fileNameInformation = new FileNameInformation
            {
                OriginalName = originalFile,
                OriginalPath = tempDir,
                Extension = ".mkv"
            };
            var movieInformation = new MovieInformation { Title = "Movie" };

            var buildFileNameMock = new Mock<IBuildFileName>();
            buildFileNameMock
                .Setup(b => b.Build(movieInformation))
                .Returns("Some\\Title <Part> With|Colon:And*Quote\"Slash/End");

            var fileRenamer = new FileRenamer(buildFileNameMock.Object);

            try
            {
                //Act
                fileRenamer.Rename(fileNameInformation, movieInformation);

                //Assert
                const string expectedName = "Some - Title (Part) With-Colon - And.Quote'Slash - End.mkv";
                Assert.IsTrue(File.Exists(Path.Combine(tempDir, expectedName)));
                Assert.IsFalse(File.Exists(originalFile));
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        }

        [TestMethod]
        public void Rename_MissingFile_ThrowsFileNotFound()
        {
            //Arrange
            var tempDir = Directory.CreateTempSubdirectory().FullName;
            var missingFile = Path.Combine(tempDir, "missing.mkv");
            var fileNameInformation = new FileNameInformation
            {
                OriginalName = missingFile,
                OriginalPath = tempDir,
                Extension = ".mkv"
            };
            var fileRenamer = new FileRenamer(new Mock<IBuildFileName>().Object);

            try
            {
                //Act
                var exception = Assert.ThrowsExactly<FileNotFoundException>(() =>
                    fileRenamer.Rename(fileNameInformation, new MovieInformation { Title = "Movie" }));

                //Assert
                Assert.AreEqual($"Fichier introuvable : {missingFile}", exception.Message);
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        }
    }
}
