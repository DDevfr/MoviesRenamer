using Moq;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Tests;

[TestClass]
public class SeriesSearchServiceTests
{
    private const string FirstNewName = "Ma Serie (2019)(8.1) - S01E01 - Un.mkv";
    private const string NotRecognized = "Série, saison ou épisode non reconnu dans le nom du fichier";

    private static readonly SeriesInformation First = new() { Id = "1", Title = "Ma Serie", Year = 2019, Rating = 8.1m };
    private static readonly SeriesInformation Second = new() { Id = "2", Title = "Ma Serie", Year = 2001, Rating = 6m };

    private static Mock<ISeriesApi> Api()
    {
        var api = new Mock<ISeriesApi>();
        api.Setup(a => a.ProviderName).Returns("TEST");
        api.Setup(a => a.SearchSeriesAsync(It.IsAny<string>(), It.IsAny<int>())).ReturnsAsync([]);
        api.Setup(a => a.SearchSeriesAsync("Ma Serie", 0)).ReturnsAsync([First, Second]);
        api.Setup(a => a.GetEpisodesAsync(It.IsAny<SeriesInformation>(), It.IsAny<int>())).ReturnsAsync([]);
        api.Setup(a => a.GetEpisodesAsync(First, 1)).ReturnsAsync([new(1, "Un"), new(2, "Deux/Trois ?")]);
        api.Setup(a => a.GetEpisodesAsync(Second, 1)).ReturnsAsync([new(1, "Autre")]);
        return api;
    }

    private static SeriesSearchService Service(Mock<ISeriesApi> api, string format = SeriesFileFormat.Default) =>
        new(new EpisodeFileNameParser(new FileNameCleaner()), api.Object, new BuildEpisodeFileName(format));

    // --- Recherche ---

    [TestMethod]
    public async Task SearchAsync_SeveralFiles_NamesEachOneInOrder()
    {
        //Arrange
        var service = Service(Api());

        //Act
        var result = await service.SearchAsync(["Ma.Serie.S01E02.mkv", "Bonus.mkv", "Ma.Serie.S01E01.avi"]);

        //Assert
        CollectionAssert.AreEqual(
            new[] { "Ma Serie (2019)(8.1) - S01E02 - Deux - Trois.mkv", null, "Ma Serie (2019)(8.1) - S01E01 - Un.avi" },
            result.Matches.Select(match => match.NewFileName).ToArray());
    }

    [TestMethod]
    [DataRow("Bonus.mkv", NotRecognized, DisplayName = "Nom non reconnu")]
    [DataRow("Ma.Serie.S01E09.mkv", "Épisode introuvable : Ma Serie S01E09", DisplayName = "Épisode absent de la saison")]
    [DataRow("Inconnue.S01E01.mkv", "Aucune série trouvée par le fournisseur TEST : Inconnue", DisplayName = "Série inconnue du fournisseur")]
    public async Task SearchAsync_EpisodeNotFound_ReportsReasonWithoutName(string fileName, string expected)
    {
        //Arrange
        var service = Service(Api());

        //Act
        var result = await service.SearchAsync([fileName]);

        //Assert
        Assert.AreEqual(expected, result.Matches[0].Error);
        Assert.IsNull(result.Matches[0].NewFileName);
    }

    [TestMethod]
    public async Task SearchAsync_SeveralFilesOfOneSeason_QueriesProviderOnce()
    {
        //Arrange
        var api = Api();

        //Act
        await Service(api).SearchAsync(["Ma.Serie.S01E01.mkv", "Ma.Serie.S01E02.mkv", "Ma.Serie.S01E09.mkv"]);

        //Assert
        api.Verify(a => a.SearchSeriesAsync("Ma Serie", 0), Times.Once);
        api.Verify(a => a.GetEpisodesAsync(First, 1), Times.Once);
    }

    [TestMethod]
    public async Task SearchAsync_SameEpisodeTwice_NamesNeither()
    {
        //Arrange
        var service = Service(Api());

        //Act
        var result = await service.SearchAsync(["Ma.Serie.S01E01.720p.mkv", "Ma.Serie.S01E01.1080p.mkv"]);

        //Assert
        Assert.IsNull(result.Matches[0].NewFileName);
        Assert.IsNull(result.Matches[1].NewFileName);
        Assert.IsNotNull(result.Matches[0].Error);
    }

    [TestMethod]
    public async Task SearchAsync_SameEpisodeTwice_StillNamesTheOthers()
    {
        //Arrange
        var service = Service(Api());

        //Act
        var result = await service.SearchAsync(["Ma.Serie.S01E01.720p.mkv", "Ma.Serie.S01E01.1080p.mkv", "Ma.Serie.S01E02.mkv"]);

        //Assert
        Assert.IsNotNull(result.Matches[2].NewFileName);
    }

    // --- Choix d'une autre série ---

    [TestMethod]
    public async Task SelectSeriesAsync_OtherCandidate_ReplacesSeries()
    {
        //Arrange
        var service = Service(Api());
        var result = await service.SearchAsync(["Ma.Serie.S01E01.mkv"]);

        //Act
        await service.SelectSeriesAsync(result, result.Groups[0], 1);

        //Assert
        Assert.AreEqual(1, result.Groups[0].SelectedIndex);
        Assert.AreEqual("Ma Serie (2001)(6.0) - S01E01 - Autre.mkv", result.Matches[0].NewFileName);
    }

    [TestMethod]
    public async Task SelectSeriesAsync_EpisodeMissingFromNewSeries_RemovesItsName()
    {
        //Arrange
        var service = Service(Api());
        var result = await service.SearchAsync(["Ma.Serie.S01E01.mkv", "Ma.Serie.S01E02.mkv"]);

        //Act
        await service.SelectSeriesAsync(result, result.Groups[0], 1);

        //Assert
        Assert.IsNull(result.Matches[1].NewFileName);
        Assert.IsNotNull(result.Matches[1].Error);
    }

    [TestMethod]
    public async Task SelectSeriesAsync_ManualName_IsKept()
    {
        //Arrange
        var service = Service(Api());
        var result = await service.SearchAsync(["Ma.Serie.S01E01.mkv", "Ma.Serie.S01E02.mkv"]);
        result.Matches[0].TryUseManualName("Mon titre");

        //Act
        await service.SelectSeriesAsync(result, result.Groups[0], 1);

        //Assert
        Assert.AreEqual("Mon titre.mkv", result.Matches[0].NewFileName);
    }

    [TestMethod]
    public async Task SelectSeriesAsync_ManualNameAlreadyRenamed_StaysRenamed()
    {
        //Arrange
        var service = Service(Api());
        var result = await service.SearchAsync(["Ma.Serie.S01E01.mkv"]);
        result.Matches[0].TryUseManualName("Mon titre");
        result.Matches[0].IsRenamed = true;

        //Act
        await service.SelectSeriesAsync(result, result.Groups[0], 1);

        //Assert
        Assert.IsTrue(result.Matches[0].IsRenamed);
    }

    // --- Nouveau format ---

    [TestMethod]
    public async Task RebuildNames_NewFormat_IsApplied()
    {
        //Arrange
        var api = Api();
        var result = await Service(api).SearchAsync(["Ma.Serie.S01E02.mkv"]);

        //Act
        Service(api, "{sn} {ep}").RebuildNames(result);

        //Assert
        Assert.AreEqual("Ma Serie 02.mkv", result.Matches[0].NewFileName);
    }

    [TestMethod]
    public async Task RebuildNames_FileAlreadyRenamed_KeepsItsName()
    {
        //Arrange
        var api = Api();
        var result = await Service(api).SearchAsync(["Ma.Serie.S01E01.mkv"]);
        result.Matches[0].IsRenamed = true;

        //Act
        Service(api, "{sn} {ep}").RebuildNames(result);

        //Assert
        Assert.AreEqual(FirstNewName, result.Matches[0].NewFileName);
    }

    [TestMethod]
    public async Task RebuildNames_NewFormat_KeepsManualName()
    {
        //Arrange
        var api = Api();
        var result = await Service(api).SearchAsync(["Ma.Serie.S01E01.mkv"]);
        result.Matches[0].TryUseManualName("Mon titre");

        //Act
        Service(api, "{sn} {ep}").RebuildNames(result);

        //Assert
        Assert.AreEqual("Mon titre.mkv", result.Matches[0].NewFileName);
    }

    // --- Exclusion d'un doublon ---

    [TestMethod]
    public async Task RebuildNames_DuplicateExcluded_FreesTheOther()
    {
        //Arrange
        var service = Service(Api());
        var result = await service.SearchAsync(["Ma.Serie.S01E01.720p.mkv", "Ma.Serie.S01E01.1080p.mkv"]);
        result.Matches[0].IsExcluded = true;

        //Act
        service.RebuildNames(result);

        //Assert
        Assert.AreEqual(FirstNewName, result.Matches[1].NewFileName);
        Assert.IsNull(result.Matches[1].Error);
    }

    [TestMethod]
    public async Task RebuildNames_DuplicateRestored_BlocksTheOtherAgain()
    {
        //Arrange
        var service = Service(Api());
        var result = await service.SearchAsync(["Ma.Serie.S01E01.720p.mkv", "Ma.Serie.S01E01.1080p.mkv"]);
        result.Matches[0].IsExcluded = true;
        service.RebuildNames(result);
        result.Matches[0].IsExcluded = false;

        //Act
        service.RebuildNames(result);

        //Assert
        Assert.IsNull(result.Matches[1].NewFileName);
        Assert.IsNotNull(result.Matches[1].Error);
    }

    // --- Nom saisi à la main ---

    [TestMethod]
    [DataRow("Mon titre", "Mon titre.mkv")]
    [DataRow("  Mon : titre ?.MKV ", "Mon - titre.mkv")]
    public async Task RebuildNames_ManualName_ReplacesAutomaticName(string typedName, string expected)
    {
        //Arrange
        var service = Service(Api());
        var result = await service.SearchAsync(["Ma.Serie.S01E01.mkv"]);
        result.Matches[0].TryUseManualName(typedName);

        //Act
        service.RebuildNames(result);

        //Assert
        Assert.AreEqual(expected, result.Matches[0].NewFileName);
    }

    [TestMethod]
    public async Task RebuildNames_ManualNameOnFileNotRecognized_RemovesError()
    {
        //Arrange
        var service = Service(Api());
        var result = await service.SearchAsync(["Bonus.mkv"]);
        result.Matches[0].TryUseManualName("Mon bonus");

        //Act
        service.RebuildNames(result);

        //Assert
        Assert.AreEqual("Mon bonus.mkv", result.Matches[0].NewFileName);
        Assert.IsNull(result.Matches[0].Error);
    }

    [TestMethod]
    [DataRow("Ma.Serie.S01E01.mkv", FirstNewName, null, DisplayName = "Épisode trouvé : nom automatique")]
    [DataRow("Bonus.mkv", null, NotRecognized, DisplayName = "Fichier non reconnu : erreur")]
    public async Task RebuildNames_BackToAutomaticName_RestoresSearchResult(string fileName, string? expectedName, string? expectedError)
    {
        //Arrange
        var service = Service(Api());
        var result = await service.SearchAsync([fileName]);
        result.Matches[0].TryUseManualName("Mon titre");
        service.RebuildNames(result);
        result.Matches[0].UseAutomaticName();

        //Act
        service.RebuildNames(result);

        //Assert
        Assert.AreEqual(expectedName, result.Matches[0].NewFileName);
        Assert.AreEqual(expectedError, result.Matches[0].Error);
    }

    [TestMethod]
    public async Task RebuildNames_ManualNameOfAnotherFile_BlocksBoth()
    {
        //Arrange
        var service = Service(Api());
        var result = await service.SearchAsync(["Ma.Serie.S01E01.mkv", "Ma.Serie.S01E02.mkv"]);
        result.Matches[1].TryUseManualName("ma serie (2019)(8.1) - s01e01 - un");

        //Act
        service.RebuildNames(result);

        //Assert
        Assert.IsNull(result.Matches[0].NewFileName);
        Assert.IsNull(result.Matches[1].NewFileName);
    }

    [TestMethod]
    public void TryUseManualName_ValidName_IsAccepted()
    {
        //Arrange
        var match = new EpisodeMatch { FilePath = "Ma.Serie.S01E01.mkv" };

        //Act
        var accepted = match.TryUseManualName("Mon titre");

        //Assert
        Assert.IsTrue(accepted);
        Assert.AreEqual("Mon titre", match.ManualName);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("???")]
    [DataRow(".mkv")]
    public void TryUseManualName_NothingLeft_IsRefused(string typedName)
    {
        //Arrange
        var match = new EpisodeMatch { FilePath = "Ma.Serie.S01E01.mkv", IsRenamed = true };

        //Act
        var accepted = match.TryUseManualName(typedName);

        //Assert
        Assert.IsFalse(accepted);
        Assert.IsNull(match.ManualName);
        Assert.IsTrue(match.IsRenamed);
    }
}
