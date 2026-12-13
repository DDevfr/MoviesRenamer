using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class MovieTitleSelectorTests
{
    [TestMethod]
    [DataRow("少林三十六房", "The 36th Chamber of Shaolin")]
    [DataRow("도가니", "Silenced")]
    [DataRow("Операция «Ы»", "Operation Y")]
    [DataRow("", "Silenced")]
    [DataRow(null, "Silenced")]
    public void Select_UnreadableOrMissingTitle_ReturnsEnglishTitle(string? localizedTitle, string englishTitle)
    {
        //Act
        var result = MovieTitleSelector.Select(localizedTitle, englishTitle);

        //Assert
        Assert.AreEqual(englishTitle, result);
    }

    [TestMethod]
    [DataRow("Der weiße Hai", "Jaws")]
    [DataRow("WALL·E: Batallón de limpieza", "WALL·E")]
    [DataRow("Alien³", "Alien 3")]
    [DataRow("¿Qué he hecho yo para merecer esto?", "What Have I Done to Deserve This?")]
    [DataRow("Testről és lélekről", "On Body and Soul")]
    [DataRow("1917", "1917 (English)")]
    public void Select_LatinTitle_KeepsLocalizedTitle(string localizedTitle, string englishTitle)
    {
        //Act
        var result = MovieTitleSelector.Select(localizedTitle, englishTitle);

        //Assert
        Assert.AreEqual(localizedTitle, result);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("도가니")]
    public void Select_NoReadableEnglishTitle_KeepsLocalizedTitle(string? englishTitle)
    {
        //Act
        var result = MovieTitleSelector.Select("도가니", englishTitle);

        //Assert
        Assert.AreEqual("도가니", result);
    }
}
