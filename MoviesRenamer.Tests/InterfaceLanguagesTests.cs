using System.Globalization;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class InterfaceLanguagesTests
{
    [TestMethod]
    [DataRow("fr-CA", "fr")]
    [DataRow("fr-FR", "fr")]
    [DataRow("es-MX", "es")]
    [DataRow("en-GB", "en")]
    [DataRow("de-DE", "en")]
    [DataRow("", "en")] // Culture invariante : LANG=C sous Linux
    public void Resolve_AutoSetting_FollowsSystemLanguageOrEnglish(string systemCulture, string expected)
    {
        //Act
        var language = InterfaceLanguages.Resolve(InterfaceLanguages.Auto, CultureInfo.GetCultureInfo(systemCulture));

        //Assert
        Assert.AreEqual(expected, language.Code);
    }

    [TestMethod]
    public void Resolve_ExplicitSetting_OverridesSystemLanguage()
    {
        //Act
        var language = InterfaceLanguages.Resolve(" ES ", CultureInfo.GetCultureInfo("fr-CA"));

        //Assert
        Assert.AreEqual("es", language.Code);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("klingon")]
    public void Resolve_InvalidSetting_IsTreatedAsAuto(string? setting)
    {
        //Act
        var language = InterfaceLanguages.Resolve(setting, CultureInfo.GetCultureInfo("fr-CA"));

        //Assert
        Assert.AreEqual("fr", language.Code);
    }

    [TestMethod]
    public void Load_SettingsFileWithoutInterfaceLanguage_DefaultsToAuto()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            //Arrange
            var path = Path.Combine(directory.FullName, "AppSettings.json");
            File.WriteAllText(path, """{ "AppSettings": { "Theme": "Light" } }""");

            //Act
            var settings = SettingsManager.Load(path);

            //Assert
            Assert.AreEqual(InterfaceLanguages.Auto, settings.InterfaceLanguage);
        }
        finally
        {
            directory.Delete(true);
        }
    }
}
