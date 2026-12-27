using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>
/// Choix entre le nom dans la langue des titres et le nom anglais, sur des valeurs réelles renvoyées par
/// TMDB (name dans la langue des titres, name en en, original_name, langue originale du film).
/// </summary>
[TestClass]
public class PersonNameSelectorTests
{
    [TestMethod]
    [DataRow("Enyedi Ildikó", "Ildikó Enyedi", "hu", DisplayName = "Film hongrois")]
    [DataRow("Timkó János", "János Timkó", "en", DisplayName = "Acteur hongrois d'un film en anglais")]
    [DataRow("Ji Liu", "Liu Ji", "zh", DisplayName = "Film chinois")]
    public void Select_UntranslatedNameWithSameWordsInAnotherOrder_ReturnsEnglishName(
        string frenchName, string englishName, string movieLanguage)
    {
        //Act
        var result = PersonNameSelector.Select(frenchName, englishName, frenchName, movieLanguage, "fr");

        //Assert
        Assert.AreEqual(englishName, result);
    }

    [TestMethod]
    [DataRow("László Szabó", "Szabó László", "fr", "fr", DisplayName = "Film français, titres en français")]
    [DataRow("László Szabó", "Szabó László", "FR", "fr", DisplayName = "Code de langue en majuscules")]
    [DataRow("Antonio 'Morris' Durán", "Antonio Durán 'Morris'", "es", "es", DisplayName = "Film espagnol, titres en espagnol")]
    public void Select_MovieInTitleLanguage_KeepsLocalizedName(
        string localizedName, string englishName, string movieLanguage, string titleLanguage)
    {
        //Act (c'est alors la fiche anglaise qui est inversée)
        var result = PersonNameSelector.Select(localizedName, englishName, localizedName, movieLanguage, titleLanguage);

        //Assert
        Assert.AreEqual(localizedName, result);
    }

    [TestMethod]
    [DataRow("Andreï Tarkovski", "Andrei Tarkovsky", "Андрей Тарковский", "ru", DisplayName = "Autre orthographe")]
    [DataRow("Sun-kyun Lee", "Lee Sun-kyun", "이선균", "ko", DisplayName = "Mêmes mots, autre ordre")]
    public void Select_NameTranslatedInFrench_KeepsFrenchName(
        string frenchName, string englishName, string originalName, string movieLanguage)
    {
        //Act
        var result = PersonNameSelector.Select(frenchName, englishName, originalName, movieLanguage, "fr");

        //Assert
        Assert.AreEqual(frenchName, result);
    }

    [TestMethod]
    [DataRow("Faime Jürno", "Faime Jurno", "ru", DisplayName = "Accent perdu en anglais")]
    [DataRow("Morcsányi Géza", "Morcsányi Géza", "hu", DisplayName = "Fiche anglaise non inversée")]
    public void Select_UntranslatedNameWithoutReorderedWords_KeepsFrenchName(
        string frenchName, string englishName, string movieLanguage)
    {
        //Act
        var result = PersonNameSelector.Select(frenchName, englishName, frenchName, movieLanguage, "fr");

        //Assert
        Assert.AreEqual(frenchName, result);
    }

    [TestMethod]
    [DataRow("zh")]
    [DataRow("fr")]
    [DataRow(null)]
    public void Select_NonLatinName_ReturnsEnglishNameWhateverTheMovieLanguage(string? movieLanguage)
    {
        //Act
        var result = PersonNameSelector.Select("張震", "Chang Chen", "張震", movieLanguage, "fr");

        //Assert
        Assert.AreEqual("Chang Chen", result);
    }

    [TestMethod]
    [DataRow("張震", null)]
    [DataRow("張震", "")]
    [DataRow("Enyedi Ildikó", null)]
    [DataRow("Enyedi Ildikó", "")]
    public void Select_MissingEnglishName_KeepsFrenchName(string frenchName, string? englishName)
    {
        //Act
        var result = PersonNameSelector.Select(frenchName, englishName, frenchName, "hu", "fr");

        //Assert
        Assert.AreEqual(frenchName, result);
    }

    [TestMethod]
    [DataRow("Enyedi Ildikó", "Ildikó Enyedi", "hu", "es", DisplayName = "Film hongrois, titres en espagnol")]
    [DataRow("Enyedi Ildikó", "Ildikó Enyedi", "hu", "it", DisplayName = "Film hongrois, titres en italien")]
    [DataRow("Enyedi Ildikó", "Ildikó Enyedi", "hu", "de", DisplayName = "Film hongrois, titres en allemand")]
    [DataRow("Antonio 'Morris' Durán", "Antonio Durán 'Morris'", "es", "fr", DisplayName = "Film espagnol, titres en français")]
    [DataRow("László Szabó", "Szabó László", "fr", "es", DisplayName = "Film français, titres en espagnol")]
    public void Select_MovieInAnotherLanguageThanTitles_ReturnsEnglishName(
        string localizedName, string englishName, string movieLanguage, string titleLanguage)
    {
        //Act
        var result = PersonNameSelector.Select(localizedName, englishName, localizedName, movieLanguage, titleLanguage);

        //Assert
        Assert.AreEqual(englishName, result);
    }

    [TestMethod]
    [DataRow("Andrei Tarkovsky", "Андрей Тарковский", "ru")]
    [DataRow("Ildikó Enyedi", "Enyedi Ildikó", "hu")]
    public void Select_EnglishTitles_ReturnsEnglishName(string englishName, string originalName, string movieLanguage)
    {
        //Act (titres en anglais : TmdbApi transmet deux fois le nom de la même fiche)
        var result = PersonNameSelector.Select(englishName, englishName, originalName, movieLanguage, "en");

        //Assert
        Assert.AreEqual(englishName, result);
    }
}
