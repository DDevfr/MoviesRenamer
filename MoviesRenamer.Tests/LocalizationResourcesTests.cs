using System.Collections;
using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie que les fichiers de textes sont complets dans chaque langue : sans cela, un oubli afficherait
/// de l'anglais au milieu d'une autre langue, ou rien du tout dans une vue.
/// </summary>
[TestClass]
public class LocalizationResourcesTests
{
    private static Dictionary<string, string> Texts(ResourceManager resources, CultureInfo culture) =>
        resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);

    private static ResourceManager Resources(string name) =>
        name == nameof(CoreTexts) ? CoreTexts.ResourceManager : UiTexts.ResourceManager;

    private static string[] Placeholders(string text) =>
        Regex.Matches(text, @"\{\d+[^}]*\}").Select(match => match.Value).Distinct().Order().ToArray();

    public static IEnumerable<object[]> Translations =>
        from name in new[] { nameof(CoreTexts), nameof(UiTexts) }
        from language in InterfaceLanguages.All
        where language != InterfaceLanguages.English
        select new object[] { name, language.Code };

    [TestMethod]
    [DynamicData(nameof(Translations))]
    public void Translation_ComparedToEnglish_HasSameKeysAndPlaceholders(string name, string languageCode)
    {
        //Arrange
        var english = Texts(Resources(name), CultureInfo.InvariantCulture);

        //Act
        var translated = Texts(Resources(name), CultureInfo.GetCultureInfo(languageCode));

        //Assert
        CollectionAssert.AreEquivalent(english.Keys, translated.Keys);
        foreach (var (key, text) in translated)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(text), key);
            CollectionAssert.AreEqual(Placeholders(english[key]), Placeholders(text), key);
        }
    }

    [TestMethod]
    public void Views_TextReferences_ExistInResources()
    {
        //Arrange
        var keys = Texts(UiTexts.ResourceManager, CultureInfo.InvariantCulture).Keys;
        var viewFiles = Directory.GetFiles(ViewsDirectory(), "*.axaml");

        //Act
        var references = viewFiles
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"DynamicResource Txt\.(\w+)"))
            .Select(match => match.Groups[1].Value)
            .Distinct()
            .ToList();

        //Assert
        Assert.IsNotEmpty(references);
        Assert.IsEmpty(references.Except(keys));
    }

    private static string ViewsDirectory([CallerFilePath] string testFile = "") =>
        Path.Combine(Path.GetDirectoryName(testFile)!, "..", "MoviesRenamer.Avalonia", "Views");

    [TestMethod]
    [DataRow("fr", "Anglais - Certaine ●●●●● (piste)")]
    [DataRow("en", "Anglais - Certain ●●●●● (piste)")]
    [DataRow("es", "Anglais - Segura ●●●●● (piste)")]
    public void LanguageResolution_InterfaceLanguage_TranslatesLevelButNotAudioLanguage(string languageCode, string expected)
    {
        //Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(languageCode);

        //Act
        var text = new LanguageResolution("Anglais", LanguageResolutionLevel.Certaine, "piste").ToString();

        //Assert
        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    [DataRow("fr")]
    [DataRow("en")]
    [DataRow("es")]
    public void Extract_InterfaceLanguage_DoesNotChangeAudioLanguagesInFileName(string languageCode)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            //Arrange
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(languageCode);
            var path = Path.Combine(directory.FullName, "Exemple (1995).mkv");
            MinimalMediaFile.WriteMkv(path, ("VFF", "fre"), (null, "eng"));
            var movie = new MovieInformation { Title = "Exemple", ProductionCountry = "US", OriginalLanguage = "EN" };

            //Act
            movie.AudioTracks = new AudioTrackExtractor(path).Extract(movie);
            var newName = new BuildFileName("{t} ({l[3]}){s', '}").Build(movie);

            //Assert
            Assert.AreEqual("Exemple (Français, Anglais)", newName);
        }
        finally
        {
            directory.Delete(true);
        }
    }
}
