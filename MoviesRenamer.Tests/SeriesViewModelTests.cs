using Moq;
using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Avalonia.ViewModels;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Tests;

/// <summary>
/// Vérifie l'écran Séries sans fenêtre : recherche, renommage, exclusion et saisie d'un nom. Lit le fichier de
/// configuration, que d'autres tests remplacent : pas de parallélisation.
/// </summary>
[TestClass]
[DoNotParallelize]
public class SeriesViewModelTests
{
    private const string FirstFile = "Ma.Serie.S01E01.mkv";
    private const string SecondFile = "Ma.Serie.S01E02.mkv";
    private const string UnknownFile = "Bonus.mkv";
    private const string FirstNewName = "Ma Serie (2019)(8.1) - S01E01 - Un";
    private const string SecondNewName = "Ma Serie (2019)(8.1) - S01E02 - Deux";

    private static readonly SeriesInformation Series = new() { Id = "1", Title = "Ma Serie", Year = 2019, Rating = 8.1m };

    private string _directory = "";

    [TestInitialize]
    public void Setup() => _directory = Directory.CreateTempSubdirectory().FullName;

    [TestCleanup]
    public void Cleanup() => Directory.Delete(_directory, true);

    private static ISeriesSearchService SearchService()
    {
        var api = new Mock<ISeriesApi>();
        api.Setup(a => a.SearchSeriesAsync("Ma Serie", 0)).ReturnsAsync([Series]);
        api.Setup(a => a.GetEpisodesAsync(Series, 1)).ReturnsAsync([new(1, "Un"), new(2, "Deux")]);
        return new SeriesSearchService(new EpisodeFileNameParser(new FileNameCleaner()), api.Object, new BuildEpisodeFileName(SeriesFileFormat.Default));
    }

    private static SeriesViewModel EmptyViewModel(ISeriesSearchService searchService) =>
        new(new Mock<ILogger>().Object, () => searchService, new EpisodeRenamer(), new Mock<IVideoFilePicker>().Object);

    /// <summary>Chaque fichier créé contient son nom d'origine, pour le reconnaître une fois renommé.</summary>
    private SeriesViewModel ViewModelWithFiles(params string[] names)
    {
        foreach (var name in names)
            File.WriteAllText(PathOf(name), name);
        var viewModel = EmptyViewModel(SearchService());
        viewModel.AddFiles([.. names.Select(PathOf)]);
        return viewModel;
    }

    private async Task<SeriesViewModel> SearchedViewModel(params string[] names)
    {
        var viewModel = ViewModelWithFiles(names);
        await Search(viewModel);
        return viewModel;
    }

    private static async Task Search(SeriesViewModel viewModel)
    {
        viewModel.SearchCommand.Execute(null);
        while (viewModel.IsBusy)
            await Task.Delay(10);
    }

    private static void TypeName(EpisodeRowViewModel row, string name)
    {
        row.EditNameCommand.Execute(null);
        row.EditedName = name;
    }

    private string PathOf(string fileName) => Path.Combine(_directory, fileName);

    // --- Liste des fichiers ---

    [TestMethod]
    public void OnFilesDropped_Videos_AddsSortedRows()
    {
        //Arrange
        var viewModel = EmptyViewModel(SearchService());

        //Act
        viewModel.OnFilesDropped(new DroppedFilesResult([SecondFile, UnknownFile, FirstFile], 0, 0));

        //Assert
        CollectionAssert.AreEqual(new[] { FirstFile, SecondFile, UnknownFile }, viewModel.Rows.Select(row => row.File.FileName).ToArray());
    }

    [TestMethod]
    public void OnFilesDropped_NoVideo_KeepsCurrentList()
    {
        //Arrange
        var viewModel = EmptyViewModel(SearchService());
        viewModel.AddFiles([FirstFile]);

        //Act
        viewModel.OnFilesDropped(new DroppedFilesResult([], 1, 0));

        //Assert
        Assert.HasCount(1, viewModel.Rows);
    }

    // --- Recherche ---

    [TestMethod]
    public async Task Search_SeveralFiles_ShowsEachEpisodeOnItsRow()
    {
        //Arrange
        var viewModel = ViewModelWithFiles(SecondFile, UnknownFile, FirstFile);

        //Act
        await Search(viewModel);

        //Assert
        CollectionAssert.AreEqual(new[] { "S01E01 — Un", "S01E02 — Deux", "" }, viewModel.Rows.Select(row => row.EpisodeDisplay).ToArray());
    }

    [TestMethod]
    public async Task Search_SeveralFiles_CountsFoundEpisodes()
    {
        //Arrange
        var viewModel = ViewModelWithFiles(FirstFile, SecondFile, UnknownFile);

        //Act
        await Search(viewModel);

        //Assert
        Assert.AreEqual("2 épisode(s) trouvé(s) sur 3", viewModel.FoundCountText);
    }

    [TestMethod]
    public async Task Search_FileNotRecognized_ShowsNotFound()
    {
        //Arrange
        var viewModel = ViewModelWithFiles(UnknownFile);

        //Act
        await Search(viewModel);

        //Assert
        Assert.AreEqual("✗ Introuvable", viewModel.Rows[0].StatusText);
    }

    [TestMethod]
    public async Task Search_ProviderFailure_ShowsErrorWithoutResult()
    {
        //Arrange
        var searchService = new Mock<ISeriesSearchService>();
        searchService.Setup(service => service.SearchAsync(It.IsAny<IReadOnlyList<string>>())).ThrowsAsync(new InvalidOperationException("clé absente"));
        var viewModel = EmptyViewModel(searchService.Object);
        viewModel.AddFiles([FirstFile]);

        //Act
        await Search(viewModel);

        //Assert
        Assert.AreEqual("clé absente", viewModel.SearchErrorMessage);
        Assert.IsFalse(viewModel.HasResult);
        Assert.IsFalse(viewModel.Rows[0].HasMatch);
    }

    // --- Renommage ---

    [TestMethod]
    public async Task Rename_EpisodeFound_RenamesFileAndUpdatesRow()
    {
        //Arrange
        var viewModel = await SearchedViewModel(FirstFile);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(File.Exists(PathOf($"{FirstNewName}.mkv")));
        Assert.AreEqual($"{FirstNewName}.mkv", viewModel.Rows[0].File.FileName);
        Assert.AreEqual("✓ Renommé", viewModel.Rows[0].StatusText);
    }

    [TestMethod]
    public async Task Rename_FileNotRecognized_LeavesIt()
    {
        //Arrange
        var viewModel = await SearchedViewModel(FirstFile, UnknownFile);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(File.Exists(PathOf(UnknownFile)));
    }

    // --- Exclusion d'un fichier ---

    [TestMethod]
    public async Task ToggleExclusion_FoundRow_HidesAndUncountsIt()
    {
        //Arrange
        var viewModel = await SearchedViewModel(FirstFile, SecondFile);

        //Act
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);

        //Assert
        Assert.IsFalse(viewModel.Rows[0].ShowsMatch);
        Assert.AreEqual("1 / 1", viewModel.FoundCountBadge);
    }

    [TestMethod]
    public async Task ToggleExclusion_ExcludedRow_CountsItAgain()
    {
        //Arrange
        var viewModel = await SearchedViewModel(FirstFile, SecondFile);
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);

        //Act
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);

        //Assert
        Assert.AreEqual("2 / 2", viewModel.FoundCountBadge);
    }

    [TestMethod]
    public async Task Rename_RowExcluded_RenamesOnlyTheOthers()
    {
        //Arrange
        var viewModel = await SearchedViewModel(FirstFile, SecondFile);
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(File.Exists(PathOf(FirstFile)));
        Assert.IsTrue(File.Exists(PathOf($"{SecondNewName}.mkv")));
    }

    [TestMethod]
    public async Task Rename_RowRestored_RenamesItsFile()
    {
        //Arrange
        var viewModel = await SearchedViewModel(FirstFile, SecondFile);
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);
        viewModel.RenameCommand.Execute(null);
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(File.Exists(PathOf($"{FirstNewName}.mkv")));
    }

    [TestMethod]
    public async Task Search_FirstRowExcluded_KeepsEachEpisodeInFrontOfItsFile()
    {
        //Arrange
        var viewModel = ViewModelWithFiles(FirstFile, SecondFile);
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);

        //Act
        await Search(viewModel);

        //Assert
        Assert.IsFalse(viewModel.Rows[0].HasMatch);
        Assert.AreEqual("S01E02 — Deux", viewModel.Rows[1].EpisodeDisplay);
    }

    [TestMethod]
    public async Task ToggleExclusion_RowExcludedDuringSearch_AsksForNewSearch()
    {
        //Arrange
        var viewModel = ViewModelWithFiles(FirstFile, SecondFile);
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);
        await Search(viewModel);

        //Act
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);

        //Assert
        Assert.IsTrue(viewModel.Rows[0].IsSearchNeeded);
    }

    [TestMethod]
    public async Task Search_RowRestored_FindsItsEpisode()
    {
        //Arrange
        var viewModel = ViewModelWithFiles(FirstFile, SecondFile);
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);
        await Search(viewModel);
        viewModel.Rows[0].ToggleExclusionCommand.Execute(null);

        //Act
        await Search(viewModel);

        //Assert
        Assert.AreEqual("S01E01 — Un", viewModel.Rows[0].EpisodeDisplay);
        Assert.IsFalse(viewModel.Rows[0].IsSearchNeeded);
    }

    // --- Saisie d'un nom ---

    [TestMethod]
    [DataRow(FirstFile, FirstNewName, DisplayName = "Épisode trouvé : nom proposé")]
    [DataRow(UnknownFile, "Bonus", DisplayName = "Fichier non reconnu : nom actuel")]
    public async Task EditName_AfterSearch_StartsWithNameWithoutExtension(string fileName, string expected)
    {
        //Arrange
        var viewModel = await SearchedViewModel(fileName);

        //Act
        viewModel.Rows[0].EditNameCommand.Execute(null);

        //Assert
        Assert.AreEqual(expected, viewModel.Rows[0].EditedName);
    }

    [TestMethod]
    [DataRow(FirstFile, DisplayName = "Épisode trouvé")]
    [DataRow(UnknownFile, DisplayName = "Fichier non reconnu")]
    public async Task Rename_NameBeingTyped_ConfirmsAndUsesIt(string fileName)
    {
        //Arrange
        var viewModel = await SearchedViewModel(fileName);
        TypeName(viewModel.Rows[0], "Mon titre");

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(File.Exists(PathOf("Mon titre.mkv")));
        Assert.IsFalse(viewModel.Rows[0].IsEditing);
        Assert.AreEqual("✓ Renommé", viewModel.Rows[0].StatusText);
    }

    [TestMethod]
    public async Task UseAutomaticName_RenamedRow_IsPendingAgain()
    {
        //Arrange
        var viewModel = await SearchedViewModel(FirstFile);
        TypeName(viewModel.Rows[0], "Mon titre");
        viewModel.RenameCommand.Execute(null);

        //Act
        viewModel.Rows[0].UseAutomaticNameCommand.Execute(null);

        //Assert
        Assert.AreEqual("○ En attente", viewModel.Rows[0].StatusText);
    }

    [TestMethod]
    public async Task Rename_BackToAutomaticName_RenamesFileAgain()
    {
        //Arrange
        var viewModel = await SearchedViewModel(FirstFile);
        TypeName(viewModel.Rows[0], "Mon titre");
        viewModel.RenameCommand.Execute(null);
        viewModel.Rows[0].UseAutomaticNameCommand.Execute(null);

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsFalse(File.Exists(PathOf("Mon titre.mkv")));
        Assert.AreEqual(FirstFile, File.ReadAllText(PathOf($"{FirstNewName}.mkv")));
    }

    [TestMethod]
    public async Task Rename_EmptyTypedName_KeepsEditOpenAndRenamesNothing()
    {
        //Arrange
        var viewModel = await SearchedViewModel(FirstFile);
        TypeName(viewModel.Rows[0], " ");

        //Act
        viewModel.RenameCommand.Execute(null);

        //Assert
        Assert.IsTrue(viewModel.Rows[0].IsEditing);
        Assert.AreEqual("Saisissez un nom", viewModel.Rows[0].EditError);
        Assert.IsTrue(File.Exists(PathOf(FirstFile)));
    }

    [TestMethod]
    public async Task CancelName_NameTyped_KeepsAutomaticName()
    {
        //Arrange
        var viewModel = await SearchedViewModel(FirstFile);
        TypeName(viewModel.Rows[0], " ");

        //Act
        viewModel.Rows[0].CancelNameCommand.Execute(null);

        //Assert
        Assert.IsFalse(viewModel.Rows[0].IsEditing);
        Assert.IsFalse(viewModel.Rows[0].CanUseAutomaticName);
        Assert.AreEqual($"{FirstNewName}.mkv", viewModel.Rows[0].NewFileName);
    }
}
