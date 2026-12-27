using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>
/// Un fichier de configuration écrit par une version antérieure reste lisible : chaque réglage ajouté depuis
/// prend sa valeur par défaut.
/// </summary>
[TestClass]
public class SettingsManagerTests
{
    private string _path = "";

    [TestInitialize]
    public void Setup()
    {
        _path = Path.Combine(Directory.CreateTempSubdirectory().FullName, "AppSettings.json");
        File.WriteAllText(_path, """{ "AppSettings": { "MovieApiProvider": "OMDB", "Theme": "Dark", "DefaultMovieFileFormat": "{t}" } }""");
    }

    [TestCleanup]
    public void Cleanup() => Directory.Delete(Path.GetDirectoryName(_path)!, true);

    [TestMethod]
    public void Load_OldFile_KeepsItsSettings()
    {
        //Act
        var settings = SettingsManager.Load(_path);

        //Assert
        Assert.AreEqual("OMDB", settings.MovieApiProvider);
        Assert.AreEqual("Dark", settings.Theme);
        Assert.AreEqual("{t}", settings.DefaultMovieFileFormat);
    }

    [TestMethod]
    public void Load_FileWithoutTitleLanguage_DefaultsToFrench()
    {
        //Act
        var settings = SettingsManager.Load(_path);

        //Assert
        Assert.AreEqual("fr", settings.MovieTitleLanguage);
    }

    [TestMethod]
    public void Load_FileWithoutInterfaceLanguage_DefaultsToAuto()
    {
        //Act
        var settings = SettingsManager.Load(_path);

        //Assert
        Assert.AreEqual(InterfaceLanguages.Auto, settings.InterfaceLanguage);
    }

    [TestMethod]
    public void Load_FileWithoutSeriesMode_StartsInMovieMode()
    {
        //Act
        var settings = SettingsManager.Load(_path);

        //Assert
        Assert.IsFalse(settings.SeriesMode);
    }

    [TestMethod]
    public void Load_FileWithoutSeriesFormat_UsesDefaultFormat()
    {
        //Act
        var settings = SettingsManager.Load(_path);

        //Assert
        Assert.AreEqual(SeriesFileFormat.Default, settings.DefaultSeriesFileFormat);
    }

    [TestMethod]
    public void Load_FileWithoutPanelSplit_DoesNotRememberIt()
    {
        //Act
        var settings = SettingsManager.Load(_path);

        //Assert
        Assert.IsFalse(settings.RememberPanelSplit);
        Assert.IsNull(settings.MovieMatchPanelRatio);
    }
}
