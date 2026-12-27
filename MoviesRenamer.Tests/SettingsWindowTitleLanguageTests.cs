using Avalonia.Controls;
using Avalonia.Interactivity;
using MoviesRenamer.Avalonia.Views;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie, sur la vraie <see cref="SettingsWindow"/>, la liste « Langue des titres ». Remplace le fichier de
/// configuration (voir <see cref="TestSettingsFile"/>) : pas de parallélisation.
/// </summary>
[TestClass]
[DoNotParallelize]
public class SettingsWindowTitleLanguageTests
{
    private static ComboBox TitleLanguageComboBox(SettingsWindow window) =>
        window.FindControl<ComboBox>("TitleLanguageComboBox")!;

    private static bool IsListEnabledInOpenWindow()
    {
        var window = new SettingsWindow();
        window.Show();
        var isEnabled = TitleLanguageComboBox(window).IsEffectivelyEnabled;
        window.Close();
        return isEnabled;
    }

    [TestMethod]
    public void Open_DefaultSettings_ListsLanguagesAlphabetically()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Act
            var comboBox = TitleLanguageComboBox(new SettingsWindow());

            //Assert
            var names = comboBox.Items.Cast<MovieTitleLanguage>().Select(language => language.DisplayName).ToArray();
            CollectionAssert.AreEqual(new[] { "Allemand", "Anglais", "Espagnol", "Français", "Italien" }, names);
        });
    }

    [TestMethod]
    public void Open_DefaultSettings_SelectsFrench()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Act
            var comboBox = TitleLanguageComboBox(new SettingsWindow());

            //Assert
            Assert.AreEqual("fr", (comboBox.SelectedItem as MovieTitleLanguage)?.Code);
        });
    }

    [TestMethod]
    public void Open_SavedLanguage_IsSelected()
    {
        TestSettingsFile.Run(new AppSettingsData { MovieTitleLanguage = "de" }, _ =>
        {
            //Act
            var comboBox = TitleLanguageComboBox(new SettingsWindow());

            //Assert
            Assert.AreEqual("de", (comboBox.SelectedItem as MovieTitleLanguage)?.Code);
        });
    }

    [TestMethod]
    public void Save_OtherLanguageSelected_IsWritten()
    {
        TestSettingsFile.Run(new AppSettingsData(), path =>
        {
            //Arrange
            var window = new SettingsWindow();
            TitleLanguageComboBox(window).SelectedItem = MovieTitleLanguages.FromCode("de");

            //Act
            window.FindControl<Button>("SaveButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            //Assert
            Assert.AreEqual("de", SettingsManager.Load(path).MovieTitleLanguage);
        });
    }

    [TestMethod]
    public void Open_TmdbProvider_EnablesTitleLanguage()
    {
        TestSettingsFile.Run(new AppSettingsData { MovieApiProvider = "TMDB" }, _ =>
        {
            //Act
            var isEnabled = IsListEnabledInOpenWindow();

            //Assert
            Assert.IsTrue(isEnabled);
        });
    }

    [TestMethod]
    public void Open_OmdbProvider_DisablesTitleLanguage()
    {
        TestSettingsFile.Run(new AppSettingsData { MovieApiProvider = "OMDB" }, _ =>
        {
            //Act
            var isEnabled = IsListEnabledInOpenWindow();

            //Assert
            Assert.IsFalse(isEnabled);
        });
    }
}
