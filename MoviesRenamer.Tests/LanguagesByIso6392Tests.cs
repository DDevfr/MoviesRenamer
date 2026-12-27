using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>Codes Language/String3 relevés sur des fichiers réels.</summary>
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
        //Act
        var langue = LanguagesByIso6392.FindByMediaInfoCode(code);

        //Assert
        Assert.AreEqual(expected, langue);
    }

    [TestMethod]
    public void FindByMediaInfoCode_Bel_ReturnsBielorusseNotFrancais()
    {
        //Act — dans un Title, « Bel » est la Belgique ; ici, c'est un code ISO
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
        //Act
        var langue = LanguagesByIso6392.FindByMediaInfoCode(code);

        //Assert
        Assert.IsNull(langue);
    }
}
