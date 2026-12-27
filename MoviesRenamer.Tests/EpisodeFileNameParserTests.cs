using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class EpisodeFileNameParserTests
{
    private static readonly string Folder = Path.Combine(Path.GetTempPath(), "Séries");

    private static EpisodeFile? Parse(string fileName) =>
        new EpisodeFileNameParser(new FileNameCleaner()).Parse(Path.Combine(Folder, fileName));

    [TestMethod]
    [DataRow("Ma.Serie.S01E05.Le.Retour.1080p.WEB-DL.mkv", "Ma Serie", 0)]
    [DataRow("Ma_Serie_(2019)_1x05.avi", "Ma Serie", 2019)]
    [DataRow("Ma.Serie.2019.S01E05.mkv", "Ma Serie", 2019)]
    [DataRow("1946.S01E05.mkv", "1946", 0)]
    [DataRow("Ma Série (2019)(8.1) - S01E05 - Le Retour.mkv", "Ma Série", 2019)]
    public void Parse_SeriesBeforeMarker_IsCleaned(string fileName, string expectedName, int expectedYear)
    {
        //Act
        var file = Parse(fileName);

        //Assert
        Assert.AreEqual(expectedName, file?.FileNameInfo.Name);
        Assert.AreEqual(expectedYear, file?.FileNameInfo.Year);
    }

    [TestMethod]
    [DataRow("Ma.Serie.S01E05.mkv", DisplayName = "S01E05")]
    [DataRow("Ma_Serie_(2019)_1x05.avi", DisplayName = "1x05")]
    public void Parse_EpisodeFile_ReadsSeasonAndEpisode(string fileName)
    {
        //Act
        var file = Parse(fileName);

        //Assert
        Assert.AreEqual(1, file?.Season);
        Assert.AreEqual(5, file?.Episodes.Single());
    }

    [TestMethod]
    [DataRow("Ma.Serie.S01E05.mkv", ".mkv")]
    [DataRow("Ma_Serie_(2019)_1x05.avi", ".avi")]
    public void Parse_EpisodeFile_KeepsPathAndExtension(string fileName, string expectedExtension)
    {
        //Act
        var file = Parse(fileName);

        //Assert
        Assert.AreEqual(Path.Combine(Folder, fileName), file?.FileNameInfo.OriginalName);
        Assert.AreEqual(Folder, file?.FileNameInfo.OriginalPath);
        Assert.AreEqual(expectedExtension, file?.FileNameInfo.Extension);
    }

    [TestMethod]
    [DataRow("Bonus.mkv")]
    [DataRow("S01E05.mkv")]
    public void Parse_SeriesOrMarkerMissing_ReturnsNull(string fileName)
    {
        //Act
        var file = Parse(fileName);

        //Assert
        Assert.IsNull(file);
    }
}
