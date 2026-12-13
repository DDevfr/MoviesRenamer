using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class SettingsPanelSplitStoreTests
{
    private static string CreateSettingsFile(DirectoryInfo directory, AppSettingsData data)
    {
        var path = Path.Combine(directory.FullName, "AppSettings.json");
        SettingsManager.Save(path, data);
        return path;
    }

    [TestMethod]
    public void LoadRatio_RememberDisabled_ReturnsNull()
    {
        //Arrange
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = CreateSettingsFile(directory, new AppSettingsData { RememberPanelSplit = false, MovieMatchPanelRatio = 0.3 });
            var store = new SettingsPanelSplitStore(() => path);

            //Act
            var ratio = store.LoadRatio();

            //Assert
            Assert.IsNull(ratio);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [TestMethod]
    public void SaveRatio_RememberDisabled_DoesNotWriteRatio()
    {
        //Arrange
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = CreateSettingsFile(directory, new AppSettingsData { RememberPanelSplit = false });
            var store = new SettingsPanelSplitStore(() => path);

            //Act
            store.SaveRatio(0.3);

            //Assert
            Assert.IsNull(SettingsManager.Load(path).MovieMatchPanelRatio);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [TestMethod]
    public void SaveRatio_RememberEnabled_RoundTripsAndKeepsOtherSettings()
    {
        //Arrange
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = CreateSettingsFile(directory, new AppSettingsData { RememberPanelSplit = true, Note = "à garder", Theme = "Light" });
            var store = new SettingsPanelSplitStore(() => path);

            //Act
            store.SaveRatio(0.3);
            var ratio = store.LoadRatio();

            //Assert
            Assert.AreEqual(0.3, ratio);
            var saved = SettingsManager.Load(path);
            Assert.AreEqual("à garder", saved.Note);
            Assert.AreEqual("Light", saved.Theme);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [TestMethod]
    public void LoadRatio_FileWithoutNewFields_ReturnsNull()
    {
        //Arrange
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "AppSettings.json");
            File.WriteAllText(path, """{ "AppSettings": { "Theme": "Dark" } }""");
            var store = new SettingsPanelSplitStore(() => path);

            //Act
            var ratio = store.LoadRatio();

            //Assert
            Assert.IsNull(ratio);
        }
        finally
        {
            directory.Delete(true);
        }
    }
}
