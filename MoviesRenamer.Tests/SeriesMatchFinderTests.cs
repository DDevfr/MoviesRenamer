using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class SeriesMatchFinderTests
{
    private static readonly SeriesInformation[] Candidates =
    [
        new() { Id = "0", Title = "Ma Serie, le film", Year = 2019 },
        new() { Id = "1", Title = "Ma Serie", Year = 2001 },
        new() { Id = "2", Title = "Ma : Serie", Year = 2019 },
        new() { Id = "3", Title = "Une série", OtherTitles = ["My Series", null] }
    ];

    [TestMethod]
    public void FindBestIndex_SameTitleAndYear_IsPreferred()
    {
        //Act
        var index = SeriesMatchFinder.FindBestIndex("Ma Serie", 2019, Candidates);

        //Assert
        Assert.AreEqual(2, index);
    }

    [TestMethod]
    [DataRow("ma serie", 0, DisplayName = "Fichier sans année")]
    [DataRow("Ma Serie", 1990, DisplayName = "Année inconnue des candidats")]
    public void FindBestIndex_NoCandidateOfThatYear_ReturnsFirstSameTitle(string name, int year)
    {
        //Act
        var index = SeriesMatchFinder.FindBestIndex(name, year, Candidates);

        //Assert
        Assert.AreEqual(1, index);
    }

    [TestMethod]
    public void FindBestIndex_OtherTitle_IsRecognized()
    {
        //Act
        var index = SeriesMatchFinder.FindBestIndex("My Series", 0, Candidates);

        //Assert
        Assert.AreEqual(3, index);
    }

    [TestMethod]
    public void FindBestIndex_NoSameTitle_ReturnsFirstCandidate()
    {
        //Act
        var index = SeriesMatchFinder.FindBestIndex("Autre chose", 2019, Candidates);

        //Assert
        Assert.AreEqual(0, index);
    }
}
