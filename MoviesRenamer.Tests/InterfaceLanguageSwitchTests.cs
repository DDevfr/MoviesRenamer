using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Moq;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Avalonia.ViewModels;
using MoviesRenamer.Avalonia.Views;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie, sur les vraies fenêtres, le choix de la langue de l'interface et son application sans redémarrage.
/// Modifie la langue de toute l'application (voir <see cref="TestSettingsFile"/>) : pas de parallélisation.
/// </summary>
[TestClass]
[DoNotParallelize]
public class InterfaceLanguageSwitchTests
{
    private static InterfaceLanguageService ServiceForFrenchSystem() =>
        new(Application.Current!.Resources, CultureInfo.GetCultureInfo("fr-CA"));

    private static ComboBox LanguageComboBox(SettingsWindow window) =>
        window.FindControl<ComboBox>("InterfaceLanguageComboBox")!;

    private static MainWindow WindowOnFrenchSystem()
    {
        var service = ServiceForFrenchSystem();
        service.Apply(InterfaceLanguages.Auto);
        return new MainWindow(service);
    }

    private static MainViewModel ViewModel(MainWindow window) => (MainViewModel)window.DataContext!;

    private static object? OpenButtonText(MainWindow window) =>
        window.GetLogicalDescendants().OfType<Button>().Single(button => button.Command == ViewModel(window).OpenCommand).Content;

    private static void SaveLanguage(string path, string language) =>
        SettingsManager.Save(path, new AppSettingsData { InterfaceLanguage = language });

    // --- Choix dans les Paramètres ---

    [TestMethod]
    public void Open_SettingsWindow_ListsLanguages()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Act
            var comboBox = LanguageComboBox(new SettingsWindow());

            //Assert
            var codes = comboBox.Items.Cast<InterfaceLanguage>().Select(language => language.Code).ToArray();
            CollectionAssert.AreEqual(new[] { "Auto", "en", "es", "fr" }, codes);
        });
    }

    [TestMethod]
    [DataRow("Auto", "Auto")]
    [DataRow("es", "es")]
    [DataRow("klingon", "Auto")]
    public void Open_InterfaceLanguageSetting_IsSelected(string setting, string expected)
    {
        TestSettingsFile.Run(new AppSettingsData { InterfaceLanguage = setting }, _ =>
        {
            //Act
            var comboBox = LanguageComboBox(new SettingsWindow());

            //Assert
            Assert.AreEqual(expected, (comboBox.SelectedItem as InterfaceLanguage)?.Code);
        });
    }

    [TestMethod]
    public void Save_OtherLanguage_IsWrittenThenSignalled()
    {
        TestSettingsFile.Run(new AppSettingsData(), path =>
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

    // --- Application sans redémarrage ---

    [TestMethod]
    public void Open_MainWindowOnFrenchSystem_IsInFrench()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Act
            var window = WindowOnFrenchSystem();

            //Assert
            Assert.AreEqual("OUVRIR", OpenButtonText(window));
            Assert.AreEqual("○ En attente", ViewModel(window).StatusBadgeText);
        });
    }

    [TestMethod]
    public void ApplyInterfaceLanguage_WindowOpen_TranslatesButtons()
    {
        TestSettingsFile.Run(new AppSettingsData(), path =>
        {
            //Arrange
            var window = WindowOnFrenchSystem();
            window.Show();
            SaveLanguage(path, "es");

            //Act
            ViewModel(window).ApplyInterfaceLanguage();
            var text = OpenButtonText(window);
            window.Close();

            //Assert
            Assert.AreEqual("ABRIR", text);
        });
    }

    [TestMethod]
    public void ApplyInterfaceLanguage_OtherLanguage_TranslatesStatusBadge()
    {
        TestSettingsFile.Run(new AppSettingsData { InterfaceLanguage = "es" }, _ =>
        {
            //Arrange
            var viewModel = new MainViewModel(interfaceLanguageService: ServiceForFrenchSystem());

            //Act
            viewModel.ApplyInterfaceLanguage();

            //Assert
            Assert.AreEqual("○ Pendiente", viewModel.StatusBadgeText);
        });
    }

    [TestMethod]
    [DataRow(nameof(MainViewModel.StatusBadgeText))]
    [DataRow(nameof(MainViewModel.ProposedFileNameLabel))]
    public void ApplyInterfaceLanguage_ComputedText_IsSignalledToView(string propertyName)
    {
        TestSettingsFile.Run(new AppSettingsData { InterfaceLanguage = "es" }, _ =>
        {
            //Arrange
            var viewModel = new MainViewModel(interfaceLanguageService: ServiceForFrenchSystem());
            var changedProperties = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

            //Act
            viewModel.ApplyInterfaceLanguage();

            //Assert
            Assert.Contains(propertyName, changedProperties);
        });
    }

    [TestMethod]
    [DataRow("en", "fr", "2 films trouvés")]
    [DataRow("fr", "en", "2 movies found")]
    public void ApplyInterfaceLanguage_SearchResultShown_TranslatesMovieCount(string before, string after, string expected)
    {
        TestSettingsFile.Run(new AppSettingsData { InterfaceLanguage = before }, path =>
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
            SaveLanguage(path, after);

            //Act
            viewModel.ApplyInterfaceLanguage();

            //Assert
            Assert.AreEqual(expected, viewModel.CandidatesCountText);
        });
    }

    [TestMethod]
    public void ApplyInterfaceLanguage_FileListed_TranslatesItsSize()
    {
        TestSettingsFile.Run(new AppSettingsData { InterfaceLanguage = "en" }, path =>
        {
            //Arrange
            var viewModel = new MainViewModel(interfaceLanguageService: ServiceForFrenchSystem());
            viewModel.ApplyInterfaceLanguage();
            viewModel.AddFiles([path]);
            SaveLanguage(path, "fr");

            //Act
            viewModel.ApplyInterfaceLanguage();

            //Assert
            Assert.EndsWith(" Go", viewModel.FilesCollection[0].SizeDisplay);
        });
    }

    [TestMethod]
    public void Apply_SecondLanguage_ReplacesTextsInsteadOfStackingThem()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Arrange
            var resources = new ResourceDictionary();
            var service = new InterfaceLanguageService(resources, CultureInfo.GetCultureInfo("de-DE"));
            service.Apply("fr");

            //Act
            service.Apply(InterfaceLanguages.Auto);

            //Assert
            resources.TryGetResource(InterfaceLanguageService.ResourcePrefix + nameof(UiTexts.OpenButton), null, out var text);
            Assert.AreEqual("OPEN", text);
            Assert.HasCount(1, resources.MergedDictionaries);
        });
    }

    [TestMethod]
    public void Apply_SecondLanguage_TranslatesTextContextMenu()
    {
        TestSettingsFile.Run(new AppSettingsData(), _ =>
        {
            //Arrange
            var resources = new ResourceDictionary();
            var service = new InterfaceLanguageService(resources, CultureInfo.GetCultureInfo("de-DE"));
            service.Apply("fr");

            //Act
            service.Apply(InterfaceLanguages.Auto);

            //Assert
            resources.TryGetResource("StringTextFlyoutCopyText", null, out var text);
            Assert.AreEqual("Copy", text);
        });
    }
}
