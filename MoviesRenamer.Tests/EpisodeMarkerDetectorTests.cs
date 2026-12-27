using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class EpisodeMarkerDetectorTests
{
    [TestMethod]
    [DataRow("Ma.Serie.S01E05.1080p.WEB", 1, 5)]
    [DataRow("ma serie s1e5", 1, 5)]
    [DataRow("Ma Série - S02 E10 - Titre", 2, 10)]
    [DataRow("Ma.Serie.S00E01", 0, 1)]
    [DataRow("Ma.Serie.S01E100", 1, 100)]
    [DataRow("Ma.Serie.1x05.HDTV", 1, 5)]
    [DataRow("Ma Série Saison 1 Épisode 5", 1, 5)]
    [DataRow("My Series Season 3 - Episode 12", 3, 12)]
    [DataRow("Mi serie Temporada 2 Episodio 4", 2, 4)]
    public void Detect_OneEpisode_ReturnsSeasonAndEpisode(string name, int expectedSeason, int expectedEpisode)
    {
        //Act
        var marker = EpisodeMarkerDetector.Detect(name);

        //Assert
        Assert.AreEqual(expectedSeason, marker?.Season);
        Assert.AreEqual(expectedEpisode, marker?.Episodes.Single());
    }

    [TestMethod]
    [DataRow("Ma.Serie.S01E01E02", new[] { 1, 2 })]
    [DataRow("Ma.Serie.S01E01-E03", new[] { 1, 2, 3 })]
    [DataRow("Ma.Serie.S01E01-02", new[] { 1, 2 })]
    public void Detect_SeveralEpisodes_ReturnsThemAll(string name, int[] expected)
    {
        //Act
        var marker = EpisodeMarkerDetector.Detect(name);

        //Assert
        Assert.AreEqual(1, marker?.Season);
        CollectionAssert.AreEqual(expected, marker?.Episodes.ToArray());
    }

    [TestMethod]
    [DataRow("Ma.Serie.S01E05-720p")]
    [DataRow("Ma.Serie.S01E05-1080p")]
    [DataRow("Ma.Serie.S01E05-24")]
    public void Detect_NumberThatIsNotAnEpisode_IsIgnored(string name)
    {
        //Act
        var marker = EpisodeMarkerDetector.Detect(name);

        //Assert
        Assert.AreEqual(1, marker?.Season);
        Assert.AreEqual(5, marker?.Episodes.Single());
    }

    [TestMethod]
    [DataRow("Mon Film (2010) 1920x1080")]
    [DataRow("Mon.Film.2010.1080p.x264")]
    [DataRow("Bonus")]
    public void Detect_NoMarker_ReturnsNull(string name)
    {
        //Act
        var marker = EpisodeMarkerDetector.Detect(name);

        //Assert
        Assert.IsNull(marker);
    }
}
