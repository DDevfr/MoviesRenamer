using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class MovieTitleLanguagesTests
{
    [TestMethod]
    [DataRow("en", "Anglais")]
    [DataRow("es", "Espagnol")]
    [DataRow("it", "Italien")]
    [DataRow("de", "Allemand")]
    [DataRow("fr", "Français")]
    [DataRow(" EN ", "Anglais")]
    public void FromCode_KnownCode_ReturnsLanguage(string code, string expectedName)
    {
        //Act
        var language = MovieTitleLanguages.FromCode(code);

        //Assert
        Assert.AreEqual(expectedName, language.DisplayName);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("xx")]
    public void FromCode_MissingOrUnknownCode_ReturnsFrench(string? code)
    {
        //Act
        var language = MovieTitleLanguages.FromCode(code);

        //Assert
        Assert.AreEqual("fr", language.Code);
    }
}
