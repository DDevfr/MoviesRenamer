using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class LanguagesByIso6392Tests
{
    [TestMethod]
    [DataRow("nor", "Norvégien")]
    [DataRow("nob", "Norvégien")]
    [DataRow("heb", "Hébreu")]
    [DataRow("scc", "Serbe")]
    [DataRow("ukr", "Ukrainien")]
    [DataRow("wol", "Wolof")]
    [DataRow("yue", "Chinois")]
    [DataRow("cmn", "Chinois")]
    [DataRow("gre", "Grec")]
    [DataRow("ell", "Grec")]
    [DataRow("NOR", "Norvégien")]
    [DataRow(" fin ", "Finnois")]
    public void FindByMediaInfoCode_KnownCode_ReturnsLanguage(string code, string expected)
    {
        //Arrange — codes Language/String3 relevés sur des fichiers réels

        //Act
        var langue = LanguagesByIso6392.FindByMediaInfoCode(code);

        //Assert
        Assert.AreEqual(expected, langue);
    }

    [TestMethod]
    public void FindByMediaInfoCode_Bel_ReturnsBielorusseNotFrancais()
    {
        //Arrange — "bel" est le biélorusse. Le "Bel" → Français
        //          (code pays de la Belgique dans les Title) ne doit pas s'appliquer au code MediaInfo

        //Act
        var langue = LanguagesByIso6392.FindByMediaInfoCode("bel");

        //Assert
        Assert.AreEqual("Biélorusse", langue);
    }

    [TestMethod]
    [DataRow("qaa")]
    [DataRow("qad")]
    [DataRow("mul")]
    [DataRow("mis")]
    [DataRow("und")]
    [DataRow("zxx")]
    [DataRow("")]
    [DataRow(null)]
    public void FindByMediaInfoCode_PseudoOrEmptyCode_ReturnsNull(string? code)
    {
        //Arrange — codes qui ne désignent aucune langue

        //Act
        var langue = LanguagesByIso6392.FindByMediaInfoCode(code);

        //Assert
        Assert.IsNull(langue);
    }
}
