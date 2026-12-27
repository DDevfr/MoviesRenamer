using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class EpisodeRenamerTests
{
    private string _directory = "";

    [TestInitialize]
    public void Setup() => _directory = Directory.CreateTempSubdirectory().FullName;

    [TestCleanup]
    public void Cleanup() => Directory.Delete(_directory, true);

    private string PathOf(string name) => Path.Combine(_directory, name);

    /// <summary>Le fichier contient son nom d'origine, pour le reconnaître une fois renommé.</summary>
    private EpisodeMatch CreateFile(string name, string? newName)
    {
        File.WriteAllText(PathOf(name), name);
        return new EpisodeMatch { FilePath = PathOf(name), NewFileName = newName };
    }

    [TestMethod]
    public void Rename_NewName_MovesFile()
    {
        //Arrange
        var match = CreateFile("a.mkv", "Nouveau.mkv");

        //Act
        new EpisodeRenamer().Rename([match]);

        //Assert
        Assert.AreEqual("a.mkv", File.ReadAllText(PathOf("Nouveau.mkv")));
        Assert.AreEqual(PathOf("Nouveau.mkv"), match.FilePath);
        Assert.IsTrue(match.IsRenamed);
    }

    [TestMethod]
    public void Rename_SameName_IsMarkedAsRenamed()
    {
        //Arrange
        var match = CreateFile("a.mkv", "a.mkv");

        //Act
        new EpisodeRenamer().Rename([match]);

        //Assert
        Assert.IsTrue(match.IsRenamed);
    }

    [TestMethod]
    public void Rename_NameAlreadyTaken_ReportsErrorAndOverwritesNothing()
    {
        //Arrange
        var match = CreateFile("a.mkv", "Pris.mkv");
        CreateFile("Pris.mkv", null);

        //Act
        new EpisodeRenamer().Rename([match]);

        //Assert
        Assert.AreEqual("Un fichier porte déjà ce nom : Pris.mkv", match.Error);
        Assert.AreEqual("Pris.mkv", File.ReadAllText(PathOf("Pris.mkv")));
        Assert.AreEqual("a.mkv", File.ReadAllText(PathOf("a.mkv")));
    }

    [TestMethod]
    public void Rename_MissingFile_ReportsError()
    {
        //Arrange
        var match = new EpisodeMatch { FilePath = PathOf("absent.mkv"), NewFileName = "Absent.mkv" };

        //Act
        new EpisodeRenamer().Rename([match]);

        //Assert
        Assert.AreEqual($"Fichier introuvable : {PathOf("absent.mkv")}", match.Error);
    }

    [TestMethod]
    public void Rename_NoNewName_KeepsPreviousError()
    {
        //Arrange
        var match = CreateFile("a.mkv", null);
        match.Error = "non reconnu";

        //Act
        new EpisodeRenamer().Rename([match]);

        //Assert
        Assert.AreEqual("non reconnu", match.Error);
    }

    [TestMethod]
    public void Rename_OneFailure_RenamesTheOthers()
    {
        //Arrange
        EpisodeMatch[] matches =
        [
            new() { FilePath = PathOf("absent.mkv"), NewFileName = "Absent.mkv" },
            CreateFile("a.mkv", "Nouveau 1.mkv"),
            CreateFile("b.mkv", "Nouveau 2.mkv")
        ];

        //Act
        var renamedCount = new EpisodeRenamer().Rename(matches);

        //Assert
        Assert.AreEqual(2, renamedCount);
        Assert.IsTrue(matches[1].IsRenamed);
        Assert.IsTrue(matches[2].IsRenamed);
    }
}
