using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class EpisodeFileSorterTests
{
    [TestMethod]
    public void Sort_MixedFiles_OrdersBySeasonThenEpisodeAndPutsUnknownLast()
    {
        //Arrange
        string[] files = ["Bonus.mkv", "Ma.Serie.S02E01.mkv", "Ma.Serie.S01E10.mkv", "Ma.Serie.S01E2.mkv", "Ma Serie S01E3.mkv"];

        //Act
        var sorted = EpisodeFileSorter.Sort(files);

        //Assert
        CollectionAssert.AreEqual(
            new[] { "Ma.Serie.S01E2.mkv", "Ma Serie S01E3.mkv", "Ma.Serie.S01E10.mkv", "Ma.Serie.S02E01.mkv", "Bonus.mkv" }, sorted.ToArray());
    }
}
