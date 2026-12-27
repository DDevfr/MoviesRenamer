using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class TrackLanguageConflictResolverTests
{
    private static VideoLanguage Language(string code, string langue) => new() { Code = code, Langue = langue };

    [TestMethod]
    public void ResolveConflict_LanguageIsEnglishTitleIsOther_ReturnsTitleMatch()
    {
        //Arrange — Title « French AC3 », Language « English »
        var nameMatch = Language("French", "Français");
        var languageMatch = Language("English", "Anglais");

        //Act
        var winner = TrackLanguageConflictResolver.ResolveConflict(nameMatch, languageMatch);

        //Assert
        Assert.AreSame(nameMatch, winner);
    }

    [TestMethod]
    [DataRow("English", "Anglais", "French", "Français", DisplayName = "Title anglais, Language français")]
    [DataRow("Eng", "Anglais", "Japanese", "Japonais", DisplayName = "Title anglais, Language japonais")]
    [DataRow("English", "Anglais", "Italian", "Italien", DisplayName = "Title anglais, Language italien")]
    public void ResolveConflict_LanguageIsNotEnglish_ReturnsLanguageMatch(string nameCode, string nameLangue, string languageCode, string languageLangue)
    {
        //Arrange
        var nameMatch = Language(nameCode, nameLangue);
        var languageMatch = Language(languageCode, languageLangue);

        //Act
        var winner = TrackLanguageConflictResolver.ResolveConflict(nameMatch, languageMatch);

        //Assert
        Assert.AreSame(languageMatch, winner);
    }

    [TestMethod]
    public void ResolveConflict_SameLanguageFamily_ReturnsNull()
    {
        //Arrange — Québécois et Français ne se contredisent pas : la règle de spécificité s'applique
        var nameMatch = Language("VFQ", "Québécois");
        var languageMatch = Language("French", "Français");

        //Act
        var winner = TrackLanguageConflictResolver.ResolveConflict(nameMatch, languageMatch);

        //Assert
        Assert.IsNull(winner);
    }

    [TestMethod]
    public void ResolveConflict_OneFieldWithoutMatch_ReturnsNull()
    {
        //Arrange
        var languageMatch = Language("English", "Anglais");

        //Act
        var winner = TrackLanguageConflictResolver.ResolveConflict(null, languageMatch);

        //Assert
        Assert.IsNull(winner);
    }

    [TestMethod]
    [DataRow("Français", "Québécois")]
    [DataRow("Québécois", "Français")]
    [DataRow("Anglais", "Anglais")]
    public void AreSameLanguageFamily_SameLanguageOrFrenchVariants_ReturnsTrue(string first, string second)
    {
        //Act
        var sameFamily = TrackLanguageConflictResolver.AreSameLanguageFamily(first, second);

        //Assert
        Assert.IsTrue(sameFamily);
    }

    [TestMethod]
    public void AreSameLanguageFamily_DifferentLanguages_ReturnsFalse()
    {
        //Act
        var sameFamily = TrackLanguageConflictResolver.AreSameLanguageFamily("Français", "Anglais");

        //Assert
        Assert.IsFalse(sameFamily);
    }
}
