using Moq;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Tests;

[TestClass]
public class FileRenamerTests
{
    private static readonly MovieInformation Movie = new() { Title = "Movie" };

    private string _directory = "";

    [TestInitialize]
    public void Setup() => _directory = Directory.CreateTempSubdirectory().FullName;

    [TestCleanup]
    public void Cleanup() => Directory.Delete(_directory, true);

    private FileNameInformation FileNamed(string name) =>
        new() { OriginalName = Path.Combine(_directory, name), OriginalPath = _directory, Extension = ".mkv" };

    [TestMethod]
    public void Rename_TitleWithForbiddenWindowsCharacters_AreAllSanitized()
    {
        //Arrange
        var file = FileNamed("original.mkv");
        File.WriteAllText(file.OriginalName!, "");
        var buildFileName = new Mock<IBuildFileName>();
        buildFileName.Setup(b => b.Build(Movie)).Returns("Some\\Title <Part> With|Colon:And*Quote\"Slash/End");

        //Act
        new FileRenamer(buildFileName.Object).Rename(file, Movie);

        //Assert
        Assert.AreEqual("Some - Title (Part) With-Colon - And.Quote'Slash - End.mkv", Path.GetFileName(Directory.GetFiles(_directory).Single()));
    }

    [TestMethod]
    public void Rename_MissingFile_ThrowsFileNotFound()
    {
        //Arrange
        var file = FileNamed("missing.mkv");
        var renamer = new FileRenamer(new Mock<IBuildFileName>().Object);

        //Act
        var exception = Assert.ThrowsExactly<FileNotFoundException>(() => renamer.Rename(file, Movie));

        //Assert
        Assert.AreEqual($"Fichier introuvable : {file.OriginalName}", exception.Message);
    }
}
