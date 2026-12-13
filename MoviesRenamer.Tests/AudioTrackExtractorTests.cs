using System.Reflection;
using Moq;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Tests;

[TestClass]
public class AudioTrackExtractorTests
{
    private string _tempVideoFile = string.Empty;

    [TestInitialize]
    public void Setup()
    {
        _tempVideoFile = Path.GetTempFileName();
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (File.Exists(_tempVideoFile))
            File.Delete(_tempVideoFile);
    }

    [TestMethod]
    public void Extract_WhenFileHasNoAudioData_ReturnsEmptyList()
    {
        //Arrange
        var mockLogger = new Mock<ILogger>();
        var movieInfo = new MovieInformation { OriginalLanguage = "fr" };
        var sut = new AudioTrackExtractor(_tempVideoFile, mockLogger.Object);

        //Act
        var result = sut.Extract(movieInfo);

        //Assert
        Assert.IsNotNull(result);
        Assert.IsEmpty(result);
    }

    [TestMethod]
    public void ResolveTrackLanguage_FourTagLibTracks_ReturnsFourLanguages()
    {
        //Arrange — 4 pistes audio lues par le repli TagLib
        var expectedTracks = new List<string> { "Français", "Québécois", "Anglais", "Hindi" };
        var mockLogger = new Mock<ILogger>();
        var sut = new AudioTrackExtractor(_tempVideoFile, mockLogger.Object);
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };
        var audioTracks = new List<string?>();
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTrackLanguage", BindingFlags.NonPublic | BindingFlags.Instance);
        var sw = new System.Diagnostics.Stopwatch();

        //Act — TrackName:[VFF AC3 5.1 @448kb] | TrackLanguage:[fre]
        //      TrackName:[QC AC3 5.1 @448kb]  | TrackLanguage:[fre]
        //      TrackName:[ENG AC3 5.1 @448kb] | TrackLanguage:[]
        //      TrackName:[Hin AC3 5.1 @448kb] | TrackLanguage:[hin]
        method!.Invoke(sut, ["VFF AC3 5.1 @448kb", "fre", null, movieInfo, audioTracks, sw]);
        method.Invoke(sut,  ["QC AC3 5.1 @448kb",  "fre", null, movieInfo, audioTracks, sw]);
        method.Invoke(sut,  ["ENG AC3 5.1 @448kb", "",    null, movieInfo, audioTracks, sw]);
        method.Invoke(sut,  ["Hin AC3 5.1 @448kb", "hin", null, movieInfo, audioTracks, sw]);

        //Assert
        CollectionAssert.AreEquivalent(
            expectedTracks,
            audioTracks,
            $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
    }

    [TestMethod]
    public void ResolveTrackLanguage_SlovakTrack_ReturnsSlovaque()
    {
        //Arrange — le mot "Slovak" contient la sous-chaîne "VA",
        //          qui ne doit pas prendre le pas sur le match plus spécifique "Slovak" -> "Slovaque"
        var mockLogger = new Mock<ILogger>();
        var sut = new AudioTrackExtractor(_tempVideoFile, mockLogger.Object);
        var movieInfo = new MovieInformation { OriginalLanguage = "sk" };
        var audioTracks = new List<string?>();
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTrackLanguage", BindingFlags.NonPublic | BindingFlags.Instance);
        var sw = new System.Diagnostics.Stopwatch();

        //Act
        method!.Invoke(sut, ["Slovak", "slo", null, movieInfo, audioTracks, sw]);

        //Assert
        CollectionAssert.Contains(audioTracks, "Slovaque", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        CollectionAssert.DoesNotContain(audioTracks, "Anglais", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
    }

    [TestMethod]
    public void ResolveTrackLanguage_FrenchTrackWithReleaseGroup_ReturnsFrancaisNotAzeri()
    {
        //Arrange — le nom de groupe de release "Groupe-GazetteTeam" contient la
        //          sous-chaîne "aze", qui ne doit pas prendre le pas sur le vrai code "FR"
        var mockLogger = new Mock<ILogger>();
        var sut = new AudioTrackExtractor(_tempVideoFile, mockLogger.Object);
        var movieInfo = new MovieInformation { OriginalLanguage = "fr" };
        var audioTracks = new List<string?>();
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTrackLanguage", BindingFlags.NonPublic | BindingFlags.Instance);
        var sw = new System.Diagnostics.Stopwatch();

        //Act
        method!.Invoke(sut, ["FR-AC3-5.1-640Kbps  Groupe-GazetteTeam", "fre", null, movieInfo, audioTracks, sw]);

        //Assert
        CollectionAssert.Contains(audioTracks, "Français", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        CollectionAssert.DoesNotContain(audioTracks, "Azéri", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
    }

    [TestMethod]
    public void ResolveTrackLanguage_EnglishTrackWithReleaseGroup_ReturnsAnglaisNotAzeri()
    {
        //Arrange — même piège que ci-dessus pour la piste anglaise sans TrackLanguage
        var mockLogger = new Mock<ILogger>();
        var sut = new AudioTrackExtractor(_tempVideoFile, mockLogger.Object);
        var movieInfo = new MovieInformation { OriginalLanguage = "fr" };
        var audioTracks = new List<string?>();
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTrackLanguage", BindingFlags.NonPublic | BindingFlags.Instance);
        var sw = new System.Diagnostics.Stopwatch();

        //Act
        method!.Invoke(sut, ["ENG-AC3-5.1-448Kbps  Groupe-GazetteTeam", "", null, movieInfo, audioTracks, sw]);

        //Assert
        CollectionAssert.Contains(audioTracks, "Anglais", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        CollectionAssert.DoesNotContain(audioTracks, "Azéri", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
    }

    [TestMethod]
    public void ResolveTrackLanguage_VfqInParenthesesFollowedBySpace_ReturnsQuebecoisNotFrancais()
    {
        //Arrange — TrackName="French (VFQ) - Dolby Digital 5.1" | TrackLanguage="French"
        //          Le code "French (VFQ)" doit matcher malgré l'espace qui suit la parenthèse fermante,
        //          et l'emporter sur "French" (Français) grâce au tri par longueur de code.
        var mockLogger = new Mock<ILogger>();
        var sut = new AudioTrackExtractor(_tempVideoFile, mockLogger.Object);
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "CA" };
        var audioTracks = new List<string?>();
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTrackLanguage", BindingFlags.NonPublic | BindingFlags.Instance);
        var sw = new System.Diagnostics.Stopwatch();

        //Act
        method!.Invoke(sut, ["French (VFQ) - Dolby Digital 5.1", "French", null, movieInfo, audioTracks, sw]);

        //Assert
        CollectionAssert.Contains(audioTracks, "Québécois", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        CollectionAssert.DoesNotContain(audioTracks, "Français", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
    }

    [TestMethod]
    public void ResolveTrackLanguage_CorruptedTitle_ReturnsQuebecoisNotFrancais()
    {
        //Arrange — film canadien : le tag Title du fichier est corrompu ("French (Canada]"
        //          avec un crochet fermant au lieu d'une parenthèse), donc ne matche plus que le
        //          code générique "French" -> Français. Le champ Language/String, lui, est propre
        //          ("French (CA)") et doit l'emporter car plus spécifique.
        var mockLogger = new Mock<ILogger>();
        var sut = new AudioTrackExtractor(_tempVideoFile, mockLogger.Object);
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "CA" };
        var audioTracks = new List<string?>();
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTrackLanguage", BindingFlags.NonPublic | BindingFlags.Instance);
        var sw = new System.Diagnostics.Stopwatch();

        //Act
        method!.Invoke(sut, ["French (Canada]", "French (CA)", null, movieInfo, audioTracks, sw]);

        //Assert
        CollectionAssert.Contains(audioTracks, "Québécois", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        CollectionAssert.DoesNotContain(audioTracks, "Français", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
    }

    [TestMethod]
    public void ResolveTrackLanguage_VfqAcronymWithFrancaisTrackLanguage_ReturnsQuebecoisNotFrancais()
    {
        //Arrange — TrackName="VFQ AC3 5.1" | TrackLanguage="Francais" : "Francais" (générique) ne doit
        //          pas évincer l'acronyme "VFQ" (Québécois) malgré son Code plus long.
        var mockLogger = new Mock<ILogger>();
        var sut = new AudioTrackExtractor(_tempVideoFile, mockLogger.Object);
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "CA" };
        var audioTracks = new List<string?>();
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTrackLanguage", BindingFlags.NonPublic | BindingFlags.Instance);
        var sw = new System.Diagnostics.Stopwatch();

        //Act
        method!.Invoke(sut, ["VFQ AC3 5.1", "Francais", null, movieInfo, audioTracks, sw]);

        //Assert
        CollectionAssert.Contains(audioTracks, "Québécois", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        CollectionAssert.DoesNotContain(audioTracks, "Français", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
    }

    [TestMethod]
    public void ResolveTrackLanguage_QcAcronymWithFrenchTrackLanguage_ReturnsQuebecoisNotFrancais()
    {
        //Arrange — TrackName="QC AC3 5.1" | TrackLanguage="French" : "French" (générique) ne doit
        //          pas évincer l'acronyme "QC" (Québécois) malgré son Code plus long.
        var mockLogger = new Mock<ILogger>();
        var sut = new AudioTrackExtractor(_tempVideoFile, mockLogger.Object);
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "CA" };
        var audioTracks = new List<string?>();
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTrackLanguage", BindingFlags.NonPublic | BindingFlags.Instance);
        var sw = new System.Diagnostics.Stopwatch();

        //Act
        method!.Invoke(sut, ["QC AC3 5.1", "French", null, movieInfo, audioTracks, sw]);

        //Assert
        CollectionAssert.Contains(audioTracks, "Québécois", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        CollectionAssert.DoesNotContain(audioTracks, "Français", $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
    }

    [TestMethod]
    public void ResolveTrackLanguage_BulgarianTrack_ReturnsBulgare()
    {
        //Arrange — film bulgare : Title vide, Language/String="Bulgarian". Le code "bg" est
        //          inconnu des tables ISO 3166, donc sans l'alias "Bulgarian" la piste finissait en "?"
        var movieInfo = new MovieInformation { OriginalLanguage = "bg", ProductionCountry = "BG" };
        var audioTracks = new List<string?> { "Français" };

        //Act
        var resolution = ResolveLevel("", "Bulgarian", movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Bulgare" }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_LithuanianTrack_ReturnsLituanien()
    {
        //Arrange — film lituanien : Title vide, Language/String="Lithuanian"
        var movieInfo = new MovieInformation { OriginalLanguage = "lt", ProductionCountry = "LT" };
        var audioTracks = new List<string?> { "Français" };

        //Act
        var resolution = ResolveLevel("", "Lithuanian", movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Lituanien" }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_GeorgianTrack_ReturnsGeorgien()
    {
        //Arrange — film géorgien : piste unique, Title vide, Language/String="Georgian"
        var movieInfo = new MovieInformation { OriginalLanguage = "ka", ProductionCountry = "GE" };
        var audioTracks = new List<string?>();

        //Act
        var resolution = ResolveLevel("", "Georgian", movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Géorgien" }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    [DataRow("bg", "BG", "Bulgare", DisplayName = "Film bulgare")]
    [DataRow("lt", "LT", "Lituanien", DisplayName = "Film lituanien")]
    [DataRow("ka", "GE", "Géorgien", DisplayName = "Film géorgien")]
    public void ResolveTrackLanguage_VoTrackWithOriginalLanguage_FallsBackOnOriginalLanguage(string originalLanguage, string productionCountry, string expected)
    {
        //Arrange — piste marquée VO sans autre information : la langue vient du repli sur la
        //          langue originale du film (codes TMDB "bg", "lt", "ka" longtemps absents des tables)
        var movieInfo = new MovieInformation { OriginalLanguage = originalLanguage, ProductionCountry = productionCountry };
        var audioTracks = new List<string?> { "Français" };

        //Act
        var resolution = ResolveLevel("VO", "", movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", expected }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.AreEqual(LanguageResolutionLevel.Deduite, resolution.Level);
    }

    [TestMethod]
    [DataRow("VO", "", DisplayName = "Title=VO, Language vide")]
    [DataRow("", "", DisplayName = "Title et Language vides")]
    public void ResolveTrackLanguage_OriginalLanguageAlreadyPresent_IsDuplicateNotUnknown(string trackName, string trackLanguage)
    {
        //Arrange — film anglais dont l'Anglais est déjà trouvé sur une piste précédente : le repli VO
        //          retombe sur l'Anglais, qui doit être traité comme un doublon et non finir en "?"
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };
        var audioTracks = new List<string?> { "Anglais" };

        //Act
        var resolution = ResolveLevel(trackName, trackLanguage, movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Anglais" }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.AreEqual("Anglais", resolution.Langue);
        Assert.IsTrue(resolution.IsDuplicate);
        Assert.AreEqual(LanguageResolutionLevel.Deduite, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_Iso3166CodeAlreadyPresent_IsDuplicateNotUnknown()
    {
        //Arrange — "DE" désigne l'Allemand, déjà présent : la piste est un doublon, pas un "?"
        //          (ni une langue originale "Anglais" ajoutée à tort par le repli VO)
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };
        var audioTracks = new List<string?> { "Allemand" };

        //Act
        var resolution = ResolveLevel("DE", "", movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Allemand" }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.IsTrue(resolution.IsDuplicate);
        Assert.AreEqual(LanguageResolutionLevel.Faible, resolution.Level);
    }

    // --- Niveau de résolution de la langue ---

    /// <summary>
    /// Résout une piste via ResolveTrackLanguage (privée) et retourne la résolution obtenue.
    /// </summary>
    private LanguageResolution ResolveLevel(string trackName, string trackLanguage, MovieInformation movieInfo, List<string?>? audioTracks = null)
    {
        var sut = new AudioTrackExtractor(_tempVideoFile, new Mock<ILogger>().Object);
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTrackLanguage", BindingFlags.NonPublic | BindingFlags.Instance);

        return (LanguageResolution)method!.Invoke(sut, [trackName, trackLanguage, null, movieInfo, audioTracks ?? [], new System.Diagnostics.Stopwatch()])!;
    }

    [TestMethod]
    public void ResolveTrackLanguage_ExplicitNameConfirmedByBothFields_IsCertaine()
    {
        //Arrange — "France" (Title) et "French" (Language) désignent tous deux le Français
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "FR" };

        //Act
        var resolution = ResolveLevel("French (France)", "French (FR)", movieInfo);

        //Assert
        Assert.AreEqual("Français", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Certaine, resolution.Level);
        Assert.IsFalse(resolution.IsContested);
    }

    [TestMethod]
    public void ResolveTrackLanguage_IsoCodeConfirmedByBothFields_IsForte()
    {
        //Arrange — "Hin" dans Title et "hin" dans Language
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevel("Hin AC3 5.1 @448kb", "hin", movieInfo);

        //Assert
        Assert.AreEqual("Hindi", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_IsoCodeInSingleField_IsMoyenne()
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevel("", "eng", movieInfo);

        //Assert
        Assert.AreEqual("Anglais", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Moyenne, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_Iso3166CountryCode_IsFaible()
    {
        //Arrange — "DE" n'existe que dans la table ISO 3166 ("FR", lui, est aussi un alias texte libre)
        var movieInfo = new MovieInformation { OriginalLanguage = "de", ProductionCountry = "DE" };

        //Act
        var resolution = ResolveLevel("DE", "", movieInfo);

        //Assert
        Assert.AreEqual("Allemand", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Faible, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_VoTagWithOriginalLanguage_IsDeduite()
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevel("VO", "", movieInfo);

        //Assert
        Assert.AreEqual("Anglais", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Deduite, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_TitleAndLanguageDisagree_IsContestedAndDowngraded()
    {
        //Arrange — Title dit Anglais, Language dit Italien : Language l'emporte (ce n'est pas
        //          l'anglais mis par défaut par les outils), mais la piste est signalée contestée
        //          et perd un cran (Forte -> Moyenne)
        var movieInfo = new MovieInformation { OriginalLanguage = "it", ProductionCountry = "IT" };

        //Act
        var resolution = ResolveLevel("English", "Italian", movieInfo);

        //Assert
        Assert.AreEqual("Italien", resolution.Langue);
        Assert.IsTrue(resolution.IsContested);
        Assert.AreEqual(LanguageResolutionLevel.Moyenne, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_QuebecoisRefiningFrench_IsNotContested()
    {
        //Arrange — film canadien : Title corrompu = Français, Language = Québécois.
        //          Le Québécois précise le Français sans le contredire.
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "CA" };

        //Act
        var resolution = ResolveLevel("French (Canada]", "French (CA)", movieInfo);

        //Assert
        Assert.AreEqual("Québécois", resolution.Langue);
        Assert.IsFalse(resolution.IsContested);
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_CommentaryTrack_IsIgnoree()
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "FR" };
        var audioTracks = new List<string?>();

        //Act
        var resolution = ResolveLevel("Commentaires du réalisateur", "fre", movieInfo, audioTracks);

        //Assert
        Assert.AreEqual(LanguageResolutionLevel.Ignoree, resolution.Level);
        Assert.IsEmpty(audioTracks);
    }

    [TestMethod]
    public void ResolveTrackLanguage_SecondTrackSameLanguage_IsDuplicate()
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "FR" };
        var audioTracks = new List<string?> { "Français" };

        //Act
        var resolution = ResolveLevel("VFF", "fre", movieInfo, audioTracks);

        //Assert
        Assert.IsTrue(resolution.IsDuplicate);
        Assert.HasCount(1, audioTracks);
    }

    [TestMethod]
    public void ResolveTrackLanguage_NothingUsable_IsInconnue()
    {
        //Arrange — pas de langue originale : aucun repli VO possible
        var movieInfo = new MovieInformation();

        //Act
        var resolution = ResolveLevel("Piste 1", "", movieInfo);

        //Assert
        Assert.AreEqual("?", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Inconnue, resolution.Level);
    }

    [TestMethod]
    public void LanguageResolution_ToString_FormatsLangueDashNiveauWithGauge()
    {
        //Arrange
        var resolution = new LanguageResolution("Anglais", LanguageResolutionLevel.Forte, "nom explicite « English » dans Title", IsContested: true);

        //Act
        var text = resolution.ToString();

        //Assert
        Assert.AreEqual("Anglais - Forte ●●●●○ ⚠ contestée (nom explicite « English » dans Title)", text);
    }

    // --- Code ISO 639-2 fourni par MediaInfo (Language/String3) ---
    // Valeurs Title / Language/String / Language/String3 copiées telles que MediaInfo les fournit
    // sur des fichiers réels.

    /// <summary>
    /// Résout une piste via ResolveTrackLanguage (privée), avec le code ISO 639-2.
    /// </summary>
    private LanguageResolution ResolveLevelWithIso(string? trackName, string? trackLanguage, string? trackIsoCode, MovieInformation movieInfo, List<string?>? audioTracks = null)
    {
        var sut = new AudioTrackExtractor(_tempVideoFile, new Mock<ILogger>().Object);
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTrackLanguage", BindingFlags.NonPublic | BindingFlags.Instance);

        return (LanguageResolution)method!.Invoke(sut, [trackName, trackLanguage, trackIsoCode, movieInfo, audioTracks ?? [], new System.Diagnostics.Stopwatch()])!;
    }

    /// <summary>
    /// Résout toutes les pistes d'un fichier via ResolveTracks (privée), dans l'ordre fourni, et
    /// retourne les langues retenues ainsi que la résolution de chaque piste.
    /// </summary>
    private (List<string?> Languages, List<LanguageResolution> Resolutions) ResolveFile(MovieInformation movieInfo, params AudioTrackMetadata[] tracks)
    {
        var sut = new AudioTrackExtractor(_tempVideoFile, new Mock<ILogger>().Object);
        var method = typeof(AudioTrackExtractor)
            .GetMethod("ResolveTracks", BindingFlags.NonPublic | BindingFlags.Instance);
        var resolutions = new List<LanguageResolution>();

        var languages = (List<string?>)method!.Invoke(sut, [tracks.ToList(), movieInfo, resolutions, new System.Diagnostics.Stopwatch(), "Track"])!;
        return (languages, resolutions);
    }

    private static AudioTrackMetadata Track(int index, string title, string languageName, string isoCode) =>
        new(index, title, languageName, isoCode, index == 0);

    [TestMethod]
    [DataRow("Norwegian", "Norwegian", "nor", "Norvégien", DisplayName = "Norvégien dans les deux champs")]
    [DataRow("NO VO : AC3 5.1", "Norwegian", "nor", "Norvégien", DisplayName = "Film norvégien, Title « NO VO »")]
    [DataRow("", "Hebrew", "heb", "Hébreu", DisplayName = "Hébreu, Title vide")]
    [DataRow("VO", "Serbian", "scc", "Serbe", DisplayName = "Serbe, Title « VO »")]
    [DataRow("Ukranian", "Ukrainian", "ukr", "Ukrainien", DisplayName = "Ukrainien, Title mal orthographié")]
    [DataRow("WOLOF  DDP 5.1  640 kbps", "Wolof", "wol", "Wolof", DisplayName = "Wolof")]
    [DataRow("Stereo", "Belarusian", "bel", "Biélorusse", DisplayName = "Biélorusse")]
    [DataRow("DTS 5.1", "Zulu", "zul", "Zoulou", DisplayName = "Zoulou, Title technique")]
    public void ResolveTrackLanguage_EnglishNameUnknownToTables_UsesIsoCodeAsForte(string trackName, string trackLanguage, string trackIsoCode, string expected)
    {
        //Arrange — le nom anglais est absent des tables : sans le code ISO, le repli VO retombait
        //          sur le Français déjà présent et la langue de la piste disparaissait du nom
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "FR" };
        var audioTracks = new List<string?> { "Français" };

        //Act
        var resolution = ResolveLevelWithIso(trackName, trackLanguage, trackIsoCode, movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", expected }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
        StringAssert.Contains(resolution.Reason, $"« {trackIsoCode} » fourni par MediaInfo");
    }

    [TestMethod]
    [DataRow("qaa", "qaa", DisplayName = "Code qaa")]
    [DataRow("No linguistic content or not applicable", "zxx", DisplayName = "Film muet : zxx")]
    [DataRow("Multiple languages", "mul", DisplayName = "Code mul")]
    [DataRow("", "", DisplayName = "Code vide")]
    public void ResolveTrackLanguage_PseudoIsoCode_FallsBackOnOriginalLanguage(string trackLanguage, string trackIsoCode)
    {
        //Arrange — ces codes ne désignent aucune langue : comportement inchangé (repli VO)
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "GB" };
        var audioTracks = new List<string?> { "Français" };

        //Act
        var resolution = ResolveLevelWithIso("", trackLanguage, trackIsoCode, movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Anglais" }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.AreEqual(LanguageResolutionLevel.Deduite, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_IsoCodeLanguageAlreadyPresent_IsDuplicate()
    {
        //Arrange — "Norwegian Bokmal" / "nob", Norvégien déjà trouvé
        var movieInfo = new MovieInformation { OriginalLanguage = "no", ProductionCountry = "NO" };
        var audioTracks = new List<string?> { "Norvégien" };

        //Act
        var resolution = ResolveLevelWithIso("", "Norwegian Bokmal", "nob", movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Norvégien" }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.IsTrue(resolution.IsDuplicate);
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_NameAlreadyMatches_IsoCodeDoesNotOverride()
    {
        //Arrange — "French (CA)" donne Québécois ; le code "fra" (Français) ne
        //          doit pas prendre le dessus sur ce nom plus précis
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };
        var audioTracks = new List<string?>();

        //Act
        var resolution = ResolveLevelWithIso("", "French (CA)", "fra", movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Québécois" }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        StringAssert.Contains(resolution.Reason, "nom explicite");
    }

    [TestMethod]
    [DataRow("Français [Québécois] AAC-LC Stéréo 2 Canaux [160kbps] Synchro Studio80", "French", "fra", "Québécois", DisplayName = "Québécois entre crochets")]
    [DataRow("French 2.0 (VFQ)", "", "", "Québécois", DisplayName = "VFQ, Language vide")]
    [DataRow("E-AC-3 5.1 (VFQ)", "French_Canadian", "", "Québécois", DisplayName = "VFQ, Language French_Canadian")]
    [DataRow("VFI (doublée au Québec sans accent) AC3 5.1 @448kbps", "French", "fra", "Français", DisplayName = "VFI doublée au Québec")]
    [DataRow("AC3-5.1-VO", "Volapuk", "vol", "Anglais", DisplayName = "Code vo (volapük) sur une VO")]
    [DataRow("VOF AC3 5.1", "Multiple languages", "mul", "Français", DisplayName = "VOF, code mul")]
    public void ResolveTrackLanguage_FormsAlreadyHandled_KeepTheirResult(string trackName, string trackLanguage, string trackIsoCode, string expected)
    {
        //Arrange — non-régression : cas réels déjà bien détectés avant l'ajout du code ISO
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };
        var audioTracks = new List<string?>();

        //Act
        ResolveLevelWithIso(trackName, trackLanguage, trackIsoCode, movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { expected }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
    }

    [TestMethod]
    public void ResolveTracks_FrenchAndSerbianTracks_ReturnsBothLanguages()
    {
        //Arrange — la piste serbe finissait en "?"
        var movieInfo = new MovieInformation { OriginalLanguage = "sr", ProductionCountry = "YU" };

        //Act
        var (languages, resolutions) = ResolveFile(movieInfo,
            Track(0, "Français AC3 5.1 @ 448 Kbps", "French", "fra"),
            Track(1, "Serbian AC3 5.1 @ 448 Kbps", "Serbian", "scc"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Serbe" }, languages, $"Résultat actuel: [{string.Join(", ", languages)}]");
        Assert.HasCount(2, resolutions);
    }

    // --- Exclusion des pistes d'audiodescription et de commentaire ---

    [TestMethod]
    public void ResolveTracks_AudioDescriptionTrack_IsIgnoredAndAddsNoLanguage()
    {
        //Arrange — film canadien : la piste AD codée fr-CA ajoutait un « Québécois » à tort
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "CA" };

        //Act
        var (languages, resolutions) = ResolveFile(movieInfo,
            Track(0, "FR VFi : AC3 5.1", "French", "fra"),
            Track(1, "FR AD : AAC 2.0", "French (CA)", "fra"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français" }, languages, $"Résultat actuel: [{string.Join(", ", languages)}]");
        Assert.AreEqual(LanguageResolutionLevel.Ignoree, resolutions[1].Level);
    }

    [TestMethod]
    [DataRow("French [Audiodescription]", "French", DisplayName = "Audiodescription")]
    [DataRow("Commentaire audio par Jean Dupont", "French (FR)", DisplayName = "Commentaire")]
    public void ResolveTrackLanguage_ExclusionAfterCleanup_IsIgnoree(string trackName, string trackLanguage)
    {
        //Arrange — « Audiodescription » perdait « Audio » au nettoyage avant le test d'exclusion,
        //          et « Commentaire » (singulier) n'était pas dans la liste
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "FR" };
        var audioTracks = new List<string?>();

        //Act
        var resolution = ResolveLevel(trackName, trackLanguage, movieInfo, audioTracks);

        //Assert
        Assert.AreEqual(LanguageResolutionLevel.Ignoree, resolution.Level);
        Assert.IsEmpty(audioTracks);
    }

    // --- Conflit entre Title et Language ---

    [TestMethod]
    [DataRow("French AC3", "English", "Français", DisplayName = "VF codée English")]
    [DataRow("FR VFi : AC3", "English", "Français", DisplayName = "VFi codée English")]
    [DataRow("FR VFQ : AC3 2.0", "English", "Québécois", DisplayName = "VFQ codée English")]
    [DataRow("French [VFQ]", "English (CA)", "Québécois", DisplayName = "VFQ codée English (CA)")]
    [DataRow("English DTS-HD 2.0", "French", "Français", DisplayName = "Title anglais, Language français")]
    [DataRow("ENG AC3 5.1 @448kbps", "Japanese", "Japonais", DisplayName = "Title anglais, Language japonais")]
    public void ResolveTrackLanguage_TitleAndLanguageConflict_FollowsConflictRule(string trackName, string trackLanguage, string expected)
    {
        //Arrange — Language anglais (valeur par défaut des outils) : Title gagne ; sinon Language
        //          gagne. Avant, le mot le plus long l'emportait (« English » battait « French »)
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };
        var audioTracks = new List<string?>();

        //Act
        var resolution = ResolveLevel(trackName, trackLanguage, movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { expected }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.IsTrue(resolution.IsContested);
    }

    [TestMethod]
    public void ResolveTracks_TitleCopiedOnBothTracks_KeepsBothLanguages()
    {
        //Arrange — « English AC3 5.1 » sur la piste française et l'anglaise
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var (languages, _) = ResolveFile(movieInfo,
            Track(0, "English AC3 5.1", "French", "fra"),
            Track(1, "English AC3 5.1", "English", "eng"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Anglais" }, languages, $"Résultat actuel: [{string.Join(", ", languages)}]");
    }

    [TestMethod]
    public void ResolveTracks_LanguageCopiedOnAllTracks_TitlesDecide()
    {
        //Arrange — Language « French » sur les trois pistes, dont la VO anglaise
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var (languages, _) = ResolveFile(movieInfo,
            Track(0, "FR VFF : AC3 5.1", "French", "fra"),
            Track(1, "FR VFQ : AC3 5.1", "French", "fra"),
            Track(2, "ENG VO : AC3 5.1", "French", "fra"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Québécois", "Anglais" }, languages, $"Résultat actuel: [{string.Join(", ", languages)}]");
    }

    [TestMethod]
    public void ResolveTracks_CrossedTags_KeepsBothLanguages()
    {
        //Arrange — Title et Language inversés entre les deux pistes
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var (languages, _) = ResolveFile(movieInfo,
            Track(0, "FR VFi : AC3 2.0", "English", "eng"),
            Track(1, "ENG VO : AC3 2.0", "French", "fra"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français", "Anglais" }, languages, $"Résultat actuel: [{string.Join(", ", languages)}]");
    }

    [TestMethod]
    public void ResolveTracks_SameTitleLanguageOnTwoFrenchTracks_KeepsFrancaisOnly()
    {
        //Arrange — deux pistes françaises (stéréo et mono), la mono codée « English »
        var movieInfo = new MovieInformation { OriginalLanguage = "fr", ProductionCountry = "FR" };

        //Act
        var (languages, _) = ResolveFile(movieInfo,
            Track(0, "French Stereo", "French", "fra"),
            Track(1, "French Mono", "English", "eng"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Français" }, languages, $"Résultat actuel: [{string.Join(", ", languages)}]");
    }

    // --- Mentions indirectes du doublage québécois ---

    [TestMethod]
    [DataRow("E-AC-3 5.1 (Canadian)", "French", DisplayName = "VFQ marquée Canadian entre parenthèses (E-AC-3)")]
    [DataRow("AC-3 5.1 (Canadian)", "French", DisplayName = "VFQ marquée Canadian entre parenthèses (AC-3)")]
    [DataRow("Canadian", "French", DisplayName = "VFQ marquée Canadian")]
    [DataRow("Français (Québec)", "French", DisplayName = "VFQ marquée Québec")]
    public void ResolveTrackLanguage_QuebecMentionWithGenericFrench_ReturnsQuebecois(string trackName, string trackLanguage)
    {
        //Arrange — VFF et VFQ codées toutes deux « fr » : seule la mention du Title les distingue
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };
        var audioTracks = new List<string?>();

        //Act
        var resolution = ResolveLevel(trackName, trackLanguage, movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Québécois" }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    [DataRow("VFI (doublée au Québec sans accent) AC3 5.1 @448kbps", "French", "Français", DisplayName = "Mention Québec et VFI")]
    [DataRow("FR VFi : AC3 5.1 (VFQ)", "French", "Québécois", DisplayName = "Acronyme VFQ explicite")]
    [DataRow("E-AC-3 5.1 (Parisian)", "French", "Français", DisplayName = "Piste parisienne")]
    public void ResolveTrackLanguage_QuebecMentionWithFranceMarker_KeepsExpectedLanguage(string trackName, string trackLanguage, string expected)
    {
        //Arrange — une mention indirecte (Québec) cède devant un marqueur France (VFI) ; un acronyme
        //          explicite (VFQ) l'emporte toujours
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };
        var audioTracks = new List<string?>();

        //Act
        ResolveLevel(trackName, trackLanguage, movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { expected }, audioTracks, $"Résultat actuel: [{string.Join(", ", audioTracks)}]");
    }

    [TestMethod]
    public void ResolveTracks_CanadianAndParisianTracks_ReturnsBothFrenchVersions()
    {
        //Arrange — VFQ, VO puis VFF, toutes deux codées « French »
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var (languages, _) = ResolveFile(movieInfo,
            Track(0, "E-AC-3 5.1 (Canadian)", "French", "fra"),
            Track(1, "E-AC-3 5.1", "English", "eng"),
            Track(2, "E-AC-3 5.1 (Parisian)", "French", "fra"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Québécois", "Anglais", "Français" }, languages, $"Résultat actuel: [{string.Join(", ", languages)}]");
    }

    [TestMethod]
    public void ResolveTracks_LatinAmericanAndSpainSpanish_ReturnsSingleEspagnol()
    {
        //Arrange — es-419 puis es-ES
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var (languages, resolutions) = ResolveFile(movieInfo,
            Track(0, "", "Spanish (Latin America)", "spa"),
            Track(1, "", "Spanish (ES)", "spa"));

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "Espagnol" }, languages, $"Résultat actuel: [{string.Join(", ", languages)}]");
        Assert.IsTrue(resolutions[1].IsDuplicate);
    }

    // --- Langue originale : codes de langue ISO 639-1 fournis par TMDB ---

    [TestMethod]
    [DataRow("ja", "JP", "Japonais", DisplayName = "Film japonais")]
    [DataRow("ko", "KR", "Coréen", DisplayName = "Film coréen")]
    [DataRow("sv", "SE", "Suédois", DisplayName = "Film suédois")]
    [DataRow("da", "DK", "Danois", DisplayName = "Film danois")]
    [DataRow("cs", "CZ", "Tchèque", DisplayName = "Film tchèque")]
    [DataRow("fa", "IR", "Persan", DisplayName = "Film iranien")]
    [DataRow("vi", "VN", "Vietnamien", DisplayName = "Film vietnamien")]
    [DataRow("ar", "DK", "Arabe", DisplayName = "ar n'est pas l'Argentine")]
    [DataRow("be", "BY", "Biélorusse", DisplayName = "be n'est pas la Belgique")]
    [DataRow("CN", "HK", "Chinois", DisplayName = "Code TMDB du cantonais, en majuscules")]
    [DataRow("dz", "BT", "Dzongkha", DisplayName = "Film bhoutanais")]
    [DataRow("fj", "FR", "Fidjien", DisplayName = "Code fj")]
    [DataRow("os", "RU", "Ossète", DisplayName = "Film ossète")]
    [DataRow("se", "NO", "Same du Nord", DisplayName = "se n'est pas la Suède")]
    [DataRow("sh", "YU", "Serbo-croate", DisplayName = "Film serbo-croate")]
    [DataRow("tn", "ZA", "Tswana", DisplayName = "Film en tswana")]
    public void ResolveTrackLanguage_VoWithIso6391OriginalLanguage_ReturnsLanguage(string originalLanguage, string productionCountry, string expected)
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = originalLanguage, ProductionCountry = productionCountry };

        //Act
        var resolution = ResolveLevelWithIso("VO", "", "", movieInfo);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Deduite, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_SerboCroatianVoTrack_ReturnsSerboCroatian()
    {
        //Arrange — cas réel : piste VO étiquetée « sh »
        var movieInfo = new MovieInformation { OriginalLanguage = "sh", ProductionCountry = "YU" };

        //Act
        var resolution = ResolveLevelWithIso("SH VO : AAC 2.0", "sh", "", movieInfo);

        //Assert
        Assert.AreEqual("Serbo-croate", resolution.Langue);
    }

    [TestMethod]
    [DataRow("JP", "Japonais", DisplayName = "Pays connu")]
    [DataRow("BE", "Français", DisplayName = "Belgique : pas lue comme du biélorusse")]
    [DataRow("CA", "?", DisplayName = "Canada : pas lu comme du catalan")]
    public void ResolveTrackLanguage_NoOriginalLanguage_FallsBackOnProductionCountry(string productionCountry, string expected)
    {
        //Arrange — TMDB n'indique aucune langue : seul le pays de production est connu
        var movieInfo = new MovieInformation { ProductionCountry = productionCountry };

        //Act
        var resolution = ResolveLevelWithIso("VO", "", "", movieInfo);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
    }

    [TestMethod]
    public void ResolveTrackLanguage_VoWithoutProductionCountry_IsInconnue()
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = "en" };

        //Act
        var resolution = ResolveLevelWithIso("VO", "", "", movieInfo);

        //Assert
        Assert.AreEqual(LanguageResolutionLevel.Inconnue, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_VoTagInLanguageField_UsesOriginalLanguage()
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevelWithIso("", "VO", "", movieInfo);

        //Assert
        Assert.AreEqual("Anglais", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Deduite, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_TwoLetterCodeInLanguageField_IsFaible()
    {
        //Arrange
        var movieInfo = new MovieInformation();

        //Act
        var resolution = ResolveLevelWithIso("", "DE", "", movieInfo);

        //Assert
        Assert.AreEqual("Allemand", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Faible, resolution.Level);
    }

    [TestMethod]
    [DataRow("JA", "Japonais")]
    [DataRow("KO", "Coréen")]
    [DataRow("SV", "Suédois")]
    [DataRow("AR", "Espagnol", DisplayName = "Dans un Title, un code pays connu garde la priorité")]
    public void ResolveTrackLanguage_TwoLetterTitle_ChecksCountryThenLanguageCode(string trackName, string expected)
    {
        //Arrange
        var movieInfo = new MovieInformation();

        //Act
        var resolution = ResolveLevelWithIso(trackName, "", "", movieInfo);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
    }

    // --- Code ISO 639-2 dans un Title : un mot courant n'est pas une langue ---

    [TestMethod]
    [DataRow("Cat Story 1982", "English", "Anglais", DisplayName = "Cat n'est pas le catalan")]
    [DataRow("Ben-Exemple 1959 BluRay", "English", "Anglais", DisplayName = "Ben n'est pas le bangali")]
    [DataRow("La.Maison.Est.Verte.1946.MULTI", "English", "Anglais", DisplayName = "Est n'est pas l'estonien")]
    [DataRow("Mon Voisin 1958", "French", "Français", DisplayName = "Mon n'est pas le mongol")]
    public void ResolveTrackLanguage_CommonWordInTitle_KeepsExplicitLanguage(string trackName, string trackLanguage, string expected)
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevelWithIso(trackName, trackLanguage, "", movieInfo);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
        Assert.IsFalse(resolution.IsContested);
    }

    [TestMethod]
    [DataRow("HUN AC3 5.1", "English", "Hongrois", DisplayName = "Code en majuscules")]
    [DataRow("FRA 2.0", "English", "Français", DisplayName = "Code en majuscules, langue française")]
    [DataRow("Ita AC3 5.1", "English", "Italien", DisplayName = "Seul mot du champ une fois nettoyé")]
    public void ResolveTrackLanguage_RealIsoCodeInTitle_StillWinsOverDefaultEnglish(string trackName, string trackLanguage, string expected)
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevelWithIso(trackName, trackLanguage, "", movieInfo);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
    }

    [TestMethod]
    public void ResolveTrackLanguage_CommonWordConfirmedByLanguage_IsKept()
    {
        //Arrange — « Hin » au milieu d'une phrase, mais confirmé par Language
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevelWithIso("Hin version cinema", "hin", "", movieInfo);

        //Assert
        Assert.AreEqual("Hindi", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    // --- « und » : langue indéterminée ---

    [TestMethod]
    public void ResolveTrackLanguage_TitleFrenchLanguageUnd_ReturnsFrancais()
    {
        //Arrange — le repli TagLib fournit le code brut « und » du conteneur
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevelWithIso("French AC3", "und", "und", movieInfo);

        //Assert
        Assert.AreEqual("Français", resolution.Langue);
    }

    [TestMethod]
    [DataRow("und", "French", "Français")]
    public void ResolveTrackLanguage_TitleUndLanguageReadable_ReturnsLanguage(string trackName, string trackLanguage, string expected)
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevelWithIso(trackName, trackLanguage, "", movieInfo);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
    }

    [TestMethod]
    [DataRow("und", "")]
    [DataRow("und", "und")]
    [DataRow("Surround", "und")]
    public void ResolveTrackLanguage_UndWithoutOtherLanguage_IsIgnoree(string trackName, string trackLanguage)
    {
        //Arrange
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevelWithIso(trackName, trackLanguage, "", movieInfo);

        //Assert
        Assert.AreEqual(LanguageResolutionLevel.Ignoree, resolution.Level);
    }

    // --- Pistes inconnues et niveaux ---

    [TestMethod]
    public void ResolveTrackLanguage_SecondUnknownTrack_IsDuplicate()
    {
        //Arrange
        var movieInfo = new MovieInformation();
        var audioTracks = new List<string?> { "?" };

        //Act
        var resolution = ResolveLevelWithIso("Piste B", "", "", movieInfo, audioTracks);

        //Assert
        CollectionAssert.AreEqual(new List<string?> { "?" }, audioTracks);
        Assert.IsTrue(resolution.IsDuplicate);
    }

    [TestMethod]
    public void ResolveTrackLanguage_ContestedIsoCodes_IsFaible()
    {
        //Arrange — deux codes ISO crédibles en désaccord : Moyenne perd un cran
        var movieInfo = new MovieInformation { OriginalLanguage = "en", ProductionCountry = "US" };

        //Act
        var resolution = ResolveLevelWithIso("ENG", "Ita", "ita", movieInfo);

        //Assert
        Assert.AreEqual("Italien", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Faible, resolution.Level);
        Assert.IsTrue(resolution.IsContested);
    }

    [TestMethod]
    [DataRow(LanguageResolutionLevel.Certaine, "Certaine", "●●●●●")]
    [DataRow(LanguageResolutionLevel.Forte, "Forte", "●●●●○")]
    [DataRow(LanguageResolutionLevel.Moyenne, "Moyenne", "●●●○○")]
    [DataRow(LanguageResolutionLevel.Faible, "Faible", "●●○○○")]
    [DataRow(LanguageResolutionLevel.Deduite, "Déduite", "●○○○○")]
    [DataRow(LanguageResolutionLevel.Inconnue, "Inconnue", "○○○○○")]
    [DataRow(LanguageResolutionLevel.Ignoree, "Ignorée", "○○○○○")]
    public void LanguageResolution_EachLevel_HasLabelAndGauge(LanguageResolutionLevel level, string expectedLabel, string expectedGauge)
    {
        //Arrange
        var resolution = new LanguageResolution("Langue", level, "raison");

        //Act
        var label = resolution.Label;
        var gauge = resolution.Gauge;

        //Assert
        Assert.AreEqual(expectedLabel, label);
        Assert.AreEqual(expectedGauge, gauge);
    }

    [TestMethod]
    public void LanguageResolution_DowngradeAtDeduite_StaysDeduite()
    {
        //Arrange
        var resolution = new LanguageResolution("Langue", LanguageResolutionLevel.Deduite, "raison");

        //Act
        var downgraded = resolution.Downgrade();

        //Assert
        Assert.AreEqual(LanguageResolutionLevel.Deduite, downgraded.Level);
    }
}
