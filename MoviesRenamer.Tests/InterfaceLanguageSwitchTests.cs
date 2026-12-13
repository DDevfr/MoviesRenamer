using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Moq;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Avalonia.ViewModels;
using MoviesRenamer.Avalonia.Views;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie, sur les vraies fenêtres, le choix de la langue de l'interface et son application sans redémarrage.
/// Modifie la langue de toute l'application et <see cref="SettingsManager.PathOverride"/>, rétablies à la fin :
/// pas de parallélisation.
/// </summary>
[TestClass]
[DoNotParallelize]
public class InterfaceLanguageSwitchTests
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
            CoreTexts.Culture = null;
            UiTexts.Culture = null;
            directory.Delete(true);
        }
    }

    private static InterfaceLanguageService ServiceForFrenchSystem() =>
        new(Application.Current!.Resources, CultureInfo.GetCultureInfo("fr-CA"));

    private static ComboBox LanguageComboBox(SettingsWindow window) =>
        window.FindControl<ComboBox>("InterfaceLanguageComboBox")!;

    [TestMethod]
    [DataRow("Auto", "Auto")]
    [DataRow("es", "es")]
    [DataRow("klingon", "Auto")]
    public void Open_InterfaceLanguageSetting_IsSelected(string setting, string expected)
    {
        WithSettingsFile(new AppSettingsData { InterfaceLanguage = setting }, _ =>
        {
            //Act
            var comboBox = LanguageComboBox(new SettingsWindow());

            //Assert
            var codes = comboBox.Items.Cast<InterfaceLanguage>().Select(language => language.Code).ToArray();
            CollectionAssert.AreEqual(new[] { "Auto", "en", "es", "fr" }, codes);
            Assert.AreEqual(expected, (comboBox.SelectedItem as InterfaceLanguage)?.Code);
        });
    }

    [TestMethod]
    public void Save_OtherLanguage_IsWrittenThenSignalled()
    {
        WithSettingsFile(new AppSettingsData(), path =>
        {
            //Arrange
            var window = new SettingsWindow();
            string? languageWhenSignalled = null;
            window.InterfaceLanguageSaved += (_, _) => languageWhenSignalled = SettingsManager.Load(path).InterfaceLanguage;
            LanguageComboBox(window).SelectedItem = InterfaceLanguages.FromCode("es");

            //Act
            window.FindControl<Button>("SaveButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            //Assert
            Assert.AreEqual("es", languageWhenSignalled);
        });
    }

    [TestMethod]
    public void ApplyInterfaceLanguage_WindowOpen_UpdatesViewsAndComputedTexts()
    {
        WithSettingsFile(new AppSettingsData(), path =>
        {
            //Arrange
            var service = ServiceForFrenchSystem();
            service.Apply(InterfaceLanguages.Auto);
            var window = new MainWindow(service);
            window.Show();
            var viewModel = (MainViewModel)window.DataContext!;
            var openButton = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Command == viewModel.OpenCommand);
            var changedProperties = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);
            Assert.AreEqual("OUVRIR", openButton.Content);
            Assert.AreEqual("○ En attente", viewModel.StatusBadgeText);

            //Act
            SettingsManager.Save(path, new AppSettingsData { InterfaceLanguage = "es" });
            viewModel.ApplyInterfaceLanguage();
            var (button, badge) = (openButton.Content, viewModel.StatusBadgeText);
            window.Close();

            //Assert
            Assert.AreEqual("ABRIR", button);
            Assert.AreEqual("○ Pendiente", badge);
            Assert.Contains(nameof(MainViewModel.StatusBadgeText), changedProperties);
            Assert.Contains(nameof(MainViewModel.ProposedFileNameLabel), changedProperties);
        });
    }

    [TestMethod]
    public void ApplyInterfaceLanguage_SearchResultShown_TranslatesMovieCount()
    {
        WithSettingsFile(new AppSettingsData { InterfaceLanguage = "en" }, path =>
        {
            //Arrange
            var movie = new MovieInformation { Title = "Exemple", Year = 1995 };
            var searchService = new Mock<IMovieSearchService>();
            searchService.Setup(service => service.SearchAsync(It.IsAny<string>())).ReturnsAsync(new MovieSearchResult
            {
                FileNameInfo = new FileNameInformation(), Candidates = [movie, movie], MovieInfo = movie
            });
            var viewModel = new MainViewModel(searchServiceFactory: () => searchService.Object,
                interfaceLanguageService: ServiceForFrenchSystem());
            viewModel.ApplyInterfaceLanguage();
            viewModel.AddFiles([path]);
            viewModel.SearchCommand.Execute(null);
            Assert.AreEqual("2 movies found", viewModel.CandidatesCountText);

            //Act
            SettingsManager.Save(path, new AppSettingsData { InterfaceLanguage = "fr" });
            viewModel.ApplyInterfaceLanguage();

            //Assert
            Assert.AreEqual("2 films trouvés", viewModel.CandidatesCountText);
            Assert.EndsWith(" Go", viewModel.FilesCollection[0].SizeDisplay);
        });
    }

    [TestMethod]
    public void Apply_CalledTwice_ReplacesTextsInsteadOfStackingThem()
    {
        WithSettingsFile(new AppSettingsData(), _ =>
        {
            //Arrange
            var resources = new ResourceDictionary();
            var service = new InterfaceLanguageService(resources, CultureInfo.GetCultureInfo("de-DE"));

            //Act
            service.Apply("fr");
            service.Apply(InterfaceLanguages.Auto);

            //Assert
            Assert.HasCount(1, resources.MergedDictionaries);
            Assert.IsTrue(resources.TryGetResource(InterfaceLanguageService.ResourcePrefix + nameof(UiTexts.OpenButton), null, out var text));
            Assert.AreEqual("OPEN", text);
            Assert.IsTrue(resources.TryGetResource("StringTextFlyoutCopyText", null, out var copy));
            Assert.AreEqual("Copy", copy);
        });
    }
}
