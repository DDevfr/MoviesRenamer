using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class BuildEpisodeFileNameTests
{
    private static SeriesInformation Series(int year = 2019, decimal? rating = 8.13m) =>
        new() { Id = "1", Title = "Ma Série", Year = year, Rating = rating };

    [TestMethod]
    [DataRow(SeriesFileFormat.Default, "Ma Série (2019)(8.1) - S01E05 - Le Retour")]
    [DataRow("{sn} {sa}x{ep} [{r}]", "Ma Série 01x05 [8.1]")]
    public void Build_Format_ReplacesTokens(string format, string expected)
    {
        //Act
        var name = new BuildEpisodeFileName(format).Build(Series(), 1, [new EpisodeInformation(5, "Le Retour")]);

        //Assert
        Assert.AreEqual(expected, name);
    }

    [TestMethod]
    public void Build_UnknownToken_IsKept()
    {
        //Act
        var name = new BuildEpisodeFileName("{sn} {inconnu}").Build(Series(), 1, [new EpisodeInformation(5, "Le Retour")]);

        //Assert
        Assert.AreEqual("Ma Série {inconnu}", name);
    }

    [TestMethod]
    public void Build_SeveralEpisodes_JoinsNumbersAndTitles()
    {
        //Act
        var name = new BuildEpisodeFileName(SeriesFileFormat.Default)
            .Build(Series(), 1, [new EpisodeInformation(1, "Un"), new EpisodeInformation(2, "Deux")]);

        //Assert
        Assert.AreEqual("Ma Série (2019)(8.1) - S01E01E02 - Un & Deux", name);
    }

    [TestMethod]
    public void Build_MissingYearRatingAndTitle_LeavesNoEmptyBracketsNorDash()
    {
        //Act
        var name = new BuildEpisodeFileName(SeriesFileFormat.Default).Build(Series(0, null), 1, [new EpisodeInformation(5, null)]);

        //Assert — le double espace est réduit ensuite par FileNameSanitizer
        Assert.AreEqual("Ma Série  - S01E05", name);
    }

    [TestMethod]
    public void Build_TitleContainingToken_IsNotReplaced()
    {
        //Act
        var name = new BuildEpisodeFileName("{te} {ep}").Build(Series(), 1, [new EpisodeInformation(5, "Le {ep} ()")]);

        //Assert
        Assert.AreEqual("Le {ep} () 05", name);
    }
}
