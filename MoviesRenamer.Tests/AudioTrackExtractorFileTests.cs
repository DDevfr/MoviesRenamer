using System.Diagnostics;
using System.Reflection;
using Moq;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Tests;

/// <summary>
/// Détection des langues sur de vrais fichiers lus par MediaInfo et TagLib (voir
/// <see cref="MinimalMediaFile"/>), là où <see cref="AudioTrackExtractorTests"/> part de champs déjà lus.
/// </summary>
[TestClass]
public class AudioTrackExtractorFileTests
{
    private static MovieInformation EnglishMovie() => new() { OriginalLanguage = "en", ProductionCountry = "US" };

    private static List<string?> ExtractFromMkv(MovieInformation movie, List<string> logs, params (string?, string?)[] tracks)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "film.mkv");
            MinimalMediaFile.WriteMkv(path, tracks);
            var logger = new Mock<ILogger>();
            logger.Setup(l => l.Log(It.IsAny<string>())).Callback<string>(logs.Add);

            return new AudioTrackExtractor(path, logger.Object).Extract(movie);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    private static List<string?> ReadWithTagLib(string path, MovieInformation movie)
    {
        using var session = new MediaInfoSession(path);
        var method = typeof(AudioTrackExtractor).GetMethod("GetAudioTrackFromTagLib", BindingFlags.NonPublic | BindingFlags.Instance);

        return (List<string?>)method!.Invoke(new AudioTrackExtractor(path, new Mock<ILogger>().Object),
            [session, movie, new List<LanguageResolution>(), Stopwatch.StartNew()])!;
    }

    [TestMethod]
    public void Extract_MkvWithCommentary_ReturnsLanguagesInOrderWithoutCommentary()
    {
        //Arrange
        var logs = new List<string>();

        //Act
        var result = ExtractFromMkv(EnglishMovie(), logs, ("VFF AC3 5.1", "fre"), ("English DTS", "eng"), ("Commentaires du réalisateur", "eng"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Anglais" }, result);
        Assert.IsTrue(logs.Any(l => l.Contains("Bilan : Français") && l.Contains("fiabilité globale")));
    }

    [TestMethod]
    public void Extract_OnlyCommentaryTrack_FallsBackOnOriginalLanguage()
    {
        //Arrange
        var movie = new MovieInformation { OriginalLanguage = "ja", ProductionCountry = "JP" };

        //Act
        var result = ExtractFromMkv(movie, [], ("Commentaires du réalisateur", "eng"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Japonais" }, result);
    }

    [TestMethod]
    public void Extract_UnknownTrackFirst_PlacesSingleUnknownLast()
    {
        //Arrange — pistes « und » sans langue originale connue : aucun repli possible
        var logs = new List<string>();

        //Act
        var result = ExtractFromMkv(new MovieInformation(), logs, ("Piste A", "und"), ("VFF", "fre"), ("Piste B", "und"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "?" }, result);
        Assert.IsTrue(logs.Any(l => l.Contains("piste non identifiée")));
    }

    [TestMethod]
    public void Extract_Mp4WithDefaultSecondTrack_PutsDefaultLanguageFirst()
    {
        //Arrange
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "film.mp4");
            MinimalMediaFile.WriteMp4(path, ("eng", false), ("fra", true));

            //Act
            var result = new AudioTrackExtractor(path).Extract(EnglishMovie());

            //Assert
            CollectionAssert.AreEqual(new List<string?> { "Français", "Anglais" }, result);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [TestMethod]
    public void Extract_NonAsciiPath_ReadsFile()
    {
        //Arrange — sous Linux, MediaInfo passe par un lien symbolique temporaire
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "Été à Noël.mkv");
            MinimalMediaFile.WriteMkv(path, ("VFF", "fre"));

            //Act
            var result = new AudioTrackExtractor(path).Extract(EnglishMovie());

            //Assert
            CollectionAssert.AreEqual(new List<string?> { "Français" }, result);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [TestMethod]
    public void Extract_MissingFile_ReturnsEmptyListWithoutThrowing()
    {
        //Arrange
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.mkv");

        //Act
        var result = new AudioTrackExtractor(path, new Mock<ILogger>().Object).Extract(EnglishMovie());

        //Assert
        Assert.IsEmpty(result);
    }

    [TestMethod]
    public void GetAudioTrackFromTagLib_Matroska_ReadsNameAndLanguage()
    {
        //Arrange
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "film.mkv");
            MinimalMediaFile.WriteMkv(path, ("VFF AC3", "fre"), ("Sans nom connu", "ita"));

            //Act
            var result = ReadWithTagLib(path, EnglishMovie());

            //Assert
            CollectionAssert.AreEqual(new List<string?> { "Français", "Italien" }, result);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [TestMethod]
    public void GetAudioTrackFromTagLib_Mp4_ReturnsEmptyList()
    {
        //Arrange — TagLib n'expose pas la langue des pistes MP4
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "film.mp4");
            MinimalMediaFile.WriteMp4(path, ("eng", true));

            //Act
            var result = ReadWithTagLib(path, EnglishMovie());

            //Assert
            Assert.IsEmpty(result);
        }
        finally
        {
            directory.Delete(true);
        }
    }
}
