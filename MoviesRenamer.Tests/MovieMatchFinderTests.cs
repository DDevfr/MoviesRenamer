using MoviesRenamer.Core;
using TMDbLib.Objects.Search;

namespace MoviesRenamer.Tests;

/// <summary>Reconnaissance d'un film par son titre et son année, sur de vrais résultats TMDB.</summary>
[TestClass]
public class MovieMatchFinderTests
{
    private static SearchMovie Movie(int id, string title, int? year) =>
        new() { Id = id, Title = title, ReleaseDate = year == null ? null : new DateTime(year.Value, 1, 1) };

    [TestMethod]
    [DataRow("Seven", DisplayName = "Même casse")]
    [DataRow("SEVEN", DisplayName = "Casse différente")]
    public void FindExactMatch_SameTitleAndYear_ReturnsMovieWhateverItsPosition(string name)
    {
        //Arrange
        var file = new FileNameInformation { Name = name, Year = 1995 };

        //Act
        var match = MovieMatchFinder.FindExactMatch(file,
            [Movie(966, "Les Sept Mercenaires", 1960), Movie(1, "Seven", 1979), Movie(807, "Seven", 1995)]);

        //Assert
        Assert.AreEqual(807, match?.Id);
    }

    [TestMethod]
    [DataRow("Seven", 1995, DisplayName = "Titre dans une autre langue (Se7en en anglais)")]
    [DataRow("Se7en", 1996, DisplayName = "Année différente")]
    [DataRow("Se7en", 0, DisplayName = "Fichier sans année")]
    public void FindExactMatch_OtherTitleOrYear_ReturnsNull(string name, int year)
    {
        //Arrange
        var file = new FileNameInformation { Name = name, Year = year };

        //Act
        var match = MovieMatchFinder.FindExactMatch(file, [Movie(966, "The Magnificent Seven", 1960), Movie(807, "Se7en", 1995)]);

        //Assert
        Assert.IsNull(match);
    }

    [TestMethod]
    public void FindExactMatch_NoResult_ReturnsNull()
    {
        //Arrange
        var file = new FileNameInformation { Name = "Le Parrain", Year = 1972 };

        //Act
        var match = MovieMatchFinder.FindExactMatch(file, []);

        //Assert
        Assert.IsNull(match);
    }

    [TestMethod]
    public void FindExactMatch_MissingReleaseDate_ReturnsNull()
    {
        //Arrange
        var file = new FileNameInformation { Name = "Le Parrain", Year = 1972 };

        //Act
        var match = MovieMatchFinder.FindExactMatch(file, [Movie(238, "Le Parrain", null)]);

        //Assert
        Assert.IsNull(match);
    }
}
