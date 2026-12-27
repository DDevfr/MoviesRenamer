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
    public void Resolve_AutoSetting_FollowsSystemLanguage(string systemCulture, string expected)
    {
        //Act
        var language = InterfaceLanguages.Resolve(InterfaceLanguages.Auto, CultureInfo.GetCultureInfo(systemCulture));

        //Assert
        Assert.AreEqual(expected, language.Code);
    }

    [TestMethod]
    [DataRow("de-DE", DisplayName = "Langue non traduite")]
    [DataRow("", DisplayName = "Culture invariante : LANG=C sous Linux")]
    public void Resolve_AutoSettingWithoutTranslation_ReturnsEnglish(string systemCulture)
    {
        //Act
        var language = InterfaceLanguages.Resolve(InterfaceLanguages.Auto, CultureInfo.GetCultureInfo(systemCulture));

        //Assert
        Assert.AreEqual("en", language.Code);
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
}
