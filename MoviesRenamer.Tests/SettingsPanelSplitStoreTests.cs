using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

[TestClass]
public class SettingsPanelSplitStoreTests
{
    private string _path = "";

    [TestInitialize]
    public void Setup() => _path = Path.Combine(Directory.CreateTempSubdirectory().FullName, "AppSettings.json");

    [TestCleanup]
    public void Cleanup() => Directory.Delete(Path.GetDirectoryName(_path)!, true);

    private SettingsPanelSplitStore StoreWith(AppSettingsData data)
    {
        SettingsManager.Save(_path, data);
        return new SettingsPanelSplitStore(() => _path);
    }

    [TestMethod]
    public void LoadRatio_RememberEnabled_ReturnsSavedRatio()
    {
        //Arrange
        var store = StoreWith(new AppSettingsData { RememberPanelSplit = true, MovieMatchPanelRatio = 0.3 });

        //Act
        var ratio = store.LoadRatio();

        //Assert
        Assert.AreEqual(0.3, ratio);
    }

    [TestMethod]
    public void LoadRatio_RememberDisabled_ReturnsNull()
    {
        //Arrange
        var store = StoreWith(new AppSettingsData { RememberPanelSplit = false, MovieMatchPanelRatio = 0.3 });

        //Act
        var ratio = store.LoadRatio();

        //Assert
        Assert.IsNull(ratio);
    }

    [TestMethod]
    public void SaveRatio_RememberEnabled_WritesRatio()
    {
        //Arrange
        var store = StoreWith(new AppSettingsData { RememberPanelSplit = true });

        //Act
        store.SaveRatio(0.3);

        //Assert
        Assert.AreEqual(0.3, SettingsManager.Load(_path).MovieMatchPanelRatio);
    }

    [TestMethod]
    public void SaveRatio_RememberDisabled_DoesNotWriteRatio()
    {
        //Arrange
        var store = StoreWith(new AppSettingsData { RememberPanelSplit = false });

        //Act
        store.SaveRatio(0.3);

        //Assert
        Assert.IsNull(SettingsManager.Load(_path).MovieMatchPanelRatio);
    }

    [TestMethod]
    public void SaveRatio_RememberEnabled_KeepsOtherSettings()
    {
        //Arrange
        var store = StoreWith(new AppSettingsData { RememberPanelSplit = true, Note = "à garder", Theme = "Light" });

        //Act
        store.SaveRatio(0.3);

        //Assert
        var saved = SettingsManager.Load(_path);
        Assert.AreEqual("à garder", saved.Note);
        Assert.AreEqual("Light", saved.Theme);
    }
}
