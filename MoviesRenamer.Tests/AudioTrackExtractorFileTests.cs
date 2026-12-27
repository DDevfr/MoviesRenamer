using System.Diagnostics;
using System.Reflection;
using Moq;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Tests;

/// <summary>
/// Détection des langues sur de vrais fichiers lus par MediaInfo et TagLib (voir
/// <see cref="MinimalMediaFile"/>), là où <see cref="AudioTrackExtractorTests"/> part de champs déjà lus.
/// Pas de parallélisation : les options de MediaInfo sont globales à la bibliothèque native, qui
/// plante si une session les règle pendant qu'une autre lit un fichier.
/// </summary>
[TestClass]
[DoNotParallelize]
public class AudioTrackExtractorFileTests
{
    private readonly List<string> _logs = [];
    private string _directory = "";

    [TestInitialize]
    public void Setup() => _directory = Directory.CreateTempSubdirectory().FullName;

    [TestCleanup]
    public void Cleanup() => Directory.Delete(_directory, true);

    private static MovieInformation EnglishMovie() => new() { OriginalLanguage = "en", ProductionCountry = "US" };

    private string CreateMkv(params (string?, string?)[] tracks) => CreateMkvNamed("film.mkv", tracks);

    private string CreateMkvNamed(string fileName, params (string?, string?)[] tracks)
    {
        var path = Path.Combine(_directory, fileName);
        MinimalMediaFile.WriteMkv(path, tracks);
        return path;
    }

    private string CreateMp4(params (string, bool)[] tracks)
    {
        var path = Path.Combine(_directory, "film.mp4");
        MinimalMediaFile.WriteMp4(path, tracks);
        return path;
    }

    private List<string?> Extract(string path, MovieInformation movie)
    {
        var logger = new Mock<ILogger>();
        logger.Setup(l => l.Log(It.IsAny<string>())).Callback<string>(_logs.Add);
        return new AudioTrackExtractor(path, logger.Object).Extract(movie);
    }

    private static List<string?> ReadWithTagLib(string path)
    {
        using var session = new MediaInfoSession(path);
        var method = typeof(AudioTrackExtractor).GetMethod("GetAudioTrackFromTagLib", BindingFlags.NonPublic | BindingFlags.Instance);

        return (List<string?>)method!.Invoke(new AudioTrackExtractor(path, new Mock<ILogger>().Object),
            [session, EnglishMovie(), new List<LanguageResolution>(), Stopwatch.StartNew()])!;
    }

    [TestMethod]
    public void Extract_MkvWithCommentary_ReturnsLanguagesInOrderWithoutCommentary()
    {
        //Arrange
        var path = CreateMkv(("VFF AC3 5.1", "fre"), ("English DTS", "eng"), ("Commentaires du réalisateur", "eng"));

        //Act
        var result = Extract(path, EnglishMovie());

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Anglais" }, result);
    }

    [TestMethod]
    public void Extract_TracksFound_LogsSummary()
    {
        //Arrange
        var path = CreateMkv(("VFF AC3 5.1", "fre"), ("English DTS", "eng"));

        //Act
        Extract(path, EnglishMovie());

        //Assert
        Assert.IsTrue(_logs.Any(l => l.Contains("Bilan : Français") && l.Contains("fiabilité globale")));
    }

    [TestMethod]
    public void Extract_OnlyCommentaryTrack_FallsBackOnOriginalLanguage()
    {
        //Arrange
        var path = CreateMkv(("Commentaires du réalisateur", "eng"));
        var movie = new MovieInformation { OriginalLanguage = "ja", ProductionCountry = "JP" };

        //Act
        var result = Extract(path, movie);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Japonais" }, result);
    }

    [TestMethod]
    public void Extract_UnknownTrackFirst_PlacesSingleUnknownLast()
    {
        //Arrange — pistes « und » sans langue originale connue : aucun repli possible
        var path = CreateMkv(("Piste A", "und"), ("VFF", "fre"), ("Piste B", "und"));

        //Act
        var result = Extract(path, new MovieInformation());

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "?" }, result);
    }

    [TestMethod]
    public void Extract_UnknownTrack_IsReportedAsWeakestLink()
    {
        //Arrange
        var path = CreateMkv(("Piste A", "und"), ("VFF", "fre"));

        //Act
        Extract(path, new MovieInformation());

        //Assert
        Assert.IsTrue(_logs.Any(l => l.Contains("piste non identifiée")));
    }

    [TestMethod]
    public void Extract_Mp4WithDefaultSecondTrack_PutsDefaultLanguageFirst()
    {
        //Arrange
        var path = CreateMp4(("eng", false), ("fra", true));

        //Act
        var result = Extract(path, EnglishMovie());

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Anglais" }, result);
    }

    [TestMethod]
    public void Extract_NonAsciiPath_ReadsFile()
    {
        //Arrange — sous Linux, MediaInfo passe par un lien symbolique temporaire
        var path = CreateMkvNamed("Été à Noël.mkv", ("VFF", "fre"));

        //Act
        var result = Extract(path, EnglishMovie());

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français" }, result);
    }

    [TestMethod]
    public void Extract_WithoutLogger_ReadsFile()
    {
        //Arrange
        var path = CreateMkv(("VFF", "fre"));

        //Act
        var result = new AudioTrackExtractor(path).Extract(EnglishMovie());

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français" }, result);
    }

    [TestMethod]
    public void Extract_FileWithoutAudio_ReturnsEmptyList()
    {
        //Arrange
        var path = Path.Combine(_directory, "vide.tmp");
        File.WriteAllText(path, "");

        //Act
        var result = Extract(path, new MovieInformation { OriginalLanguage = "fr" });

        //Assert
        Assert.IsEmpty(result);
    }

    [TestMethod]
    public void Extract_MissingFile_ReturnsEmptyListWithoutThrowing()
    {
        //Arrange
        var path = Path.Combine(_directory, "absent.mkv");

        //Act
        var result = Extract(path, EnglishMovie());

        //Assert
        Assert.IsEmpty(result);
    }

    [TestMethod]
    public void GetAudioTrackFromTagLib_Matroska_ReadsNameAndLanguage()
    {
        //Arrange
        var path = CreateMkv(("VFF AC3", "fre"), ("Sans nom connu", "ita"));

        //Act
        var result = ReadWithTagLib(path);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Italien" }, result);
    }

    [TestMethod]
    public void GetAudioTrackFromTagLib_Mp4_ReturnsEmptyList()
    {
        //Arrange — TagLib n'expose pas la langue des pistes MP4
        var path = CreateMp4(("eng", true));

        //Act
        var result = ReadWithTagLib(path);

        //Assert
        Assert.IsEmpty(result);
    }
}
