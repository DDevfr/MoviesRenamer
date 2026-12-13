using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MoviesRenamer.Avalonia.Views;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie, sur la vraie <see cref="SettingsWindow"/>, la liste « Langue des titres ». Remplace
/// temporairement <see cref="SettingsManager.PathOverride"/> : pas de parallélisation.
/// </summary>
[TestClass]
[DoNotParallelize]
public class SettingsWindowTitleLanguageTests
{
    private static void WithSettingsFile(AppSettingsData data, Action<string> test)
    {
        var directory = Directory.CreateTempSubdirectory();
        var previousPath = SettingsManager.PathOverride;
        try
        {
            var path = Path.Combine(directory.FullName, "AppSettings.json");
            SettingsManager.Save(path, data);
            SettingsManager.PathOverride = path;

            Dispatcher.UIThread.InvokeAsync(() => test(path)).GetAwaiter().GetResult();
        }
        finally
        {
            SettingsManager.PathOverride = previousPath;
            directory.Delete(true);
        }
    }

    private static ComboBox TitleLanguageComboBox(SettingsWindow window) =>
        window.FindControl<ComboBox>("TitleLanguageComboBox")!;

    [TestMethod]
    public void Open_DefaultSettings_ListsLanguagesAlphabeticallyAndSelectsFrench()
    {
        WithSettingsFile(new AppSettingsData(), _ =>
        {
            //Act
            var comboBox = TitleLanguageComboBox(new SettingsWindow());

            //Assert
            var names = comboBox.Items.Cast<MovieTitleLanguage>().Select(language => language.DisplayName).ToArray();
            CollectionAssert.AreEqual(new[] { "Allemand", "Anglais", "Espagnol", "Français", "Italien" }, names);
            Assert.AreEqual("fr", (comboBox.SelectedItem as MovieTitleLanguage)?.Code);
        });
    }

    [TestMethod]
    public void Save_OtherLanguageSelected_IsWrittenAndReadBack()
    {
        WithSettingsFile(new AppSettingsData(), path =>
        {
            //Arrange
            var window = new SettingsWindow();
            TitleLanguageComboBox(window).SelectedItem = MovieTitleLanguages.FromCode("de");
            var saveButton = window.FindControl<Button>("SaveButton")!;

            //Act
            saveButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            //Assert
            Assert.AreEqual("de", SettingsManager.Load(path).MovieTitleLanguage);
            Assert.AreEqual("de", (TitleLanguageComboBox(new SettingsWindow()).SelectedItem as MovieTitleLanguage)?.Code);
        });
    }

    [TestMethod]
    [DataRow("TMDB", true)]
    [DataRow("OMDB", false)]
    public void Open_Provider_EnablesTitleLanguageOnlyForTmdb(string provider, bool expected)
    {
        WithSettingsFile(new AppSettingsData { MovieApiProvider = provider }, _ =>
        {
            //Act
            var window = new SettingsWindow();
            window.Show();
            var isEnabled = TitleLanguageComboBox(window).IsEffectivelyEnabled;
            window.Close();

            //Assert
            Assert.AreEqual(expected, isEnabled);
        });
    }
}
