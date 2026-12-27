using System.Diagnostics;
using System.Reflection;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>
/// Langue déduite des champs d'une piste (Title, Language/String et Language/String3), copiés tels que
/// MediaInfo les fournit sur des fichiers réels. Les règles isolées ont leurs propres classes de tests ; la
/// lecture de vrais fichiers est dans <see cref="AudioTrackExtractorFileTests"/>.
/// </summary>
[TestClass]
public class AudioTrackExtractorTests
{
    private static MovieInformation Movie(string? originalLanguage, string? productionCountry) =>
        new() { OriginalLanguage = originalLanguage, ProductionCountry = productionCountry };

    private static MovieInformation EnglishMovie() => Movie("en", "US");
    private static MovieInformation FrenchMovie() => Movie("fr", "FR");

    private static AudioTrackMetadata Track(int index, string title, string languageName, string isoCode) =>
        new(index, title, languageName, isoCode, index == 0);

    /// <summary>Résout une piste seule ; <paramref name="languages"/> contient les langues déjà trouvées.</summary>
    private static LanguageResolution Resolve(string? title, string? language, MovieInformation movie,
        List<string?>? languages = null, string? isoCode = null) =>
        (LanguageResolution)Invoke("ResolveTrackLanguage", title, language, isoCode, movie, languages ?? [], new Stopwatch());

    /// <summary>Résout toutes les pistes d'un fichier et retourne les langues retenues.</summary>
    private static List<string?> ResolveFile(MovieInformation movie, params AudioTrackMetadata[] tracks) =>
        (List<string?>)Invoke("ResolveTracks", tracks.ToList(), movie, new List<LanguageResolution>(), new Stopwatch(), "Track");

    private static object Invoke(string methodName, params object?[] arguments) =>
        typeof(AudioTrackExtractor)
            .GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(new AudioTrackExtractor("film.mkv"), arguments)!;

    private static void AssertLanguages(List<string?> actual, params string?[] expected) =>
        CollectionAssert.AreEqual(expected, actual, $"Résultat actuel: [{string.Join(", ", actual)}]");

    // --- Langue lue dans Title ou Language ---

    [TestMethod]
    [DataRow("VFF AC3 5.1 @448kb", "fre", "Français", DisplayName = "VFF")]
    [DataRow("QC AC3 5.1 @448kb", "fre", "Québécois", DisplayName = "QC")]
    [DataRow("ENG AC3 5.1 @448kb", "", "Anglais", DisplayName = "ENG, Language vide")]
    [DataRow("Hin AC3 5.1 @448kb", "hin", "Hindi", DisplayName = "Hin")]
    public void ResolveTrackLanguage_TagLibFields_ReturnsLanguage(string title, string language, string expected)
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, language, movie);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
    }

    [TestMethod]
    public void ResolveTrackLanguage_SlovakTrack_ReturnsSlovaque()
    {
        //Arrange — « Slovak » contient « VA », qui ne doit pas être lu comme un code
        var movie = Movie("sk", null);

        //Act
        var resolution = Resolve("Slovak", "slo", movie);

        //Assert
        Assert.AreEqual("Slovaque", resolution.Langue);
    }

    [TestMethod]
    [DataRow("FR-AC3-5.1-640Kbps  Groupe-GazetteTeam", "fre", "Français")]
    [DataRow("ENG-AC3-5.1-448Kbps  Groupe-GazetteTeam", "", "Anglais")]
    public void ResolveTrackLanguage_ReleaseGroupContainingCode_IsNotReadAsAzeri(string title, string language, string expected)
    {
        //Arrange — « GazetteTeam » contient « aze », le code de l'azéri
        var movie = Movie("fr", null);

        //Act
        var resolution = Resolve(title, language, movie);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
    }

    [TestMethod]
    [DataRow("Bulgarian", "bg", "BG", "Bulgare")]
    [DataRow("Lithuanian", "lt", "LT", "Lituanien")]
    [DataRow("Georgian", "ka", "GE", "Géorgien")]
    public void ResolveTrackLanguage_EnglishNameInLanguage_IsForte(string language, string originalLanguage, string country, string expected)
    {
        //Arrange — ces noms anglais, longtemps absents des tables, donnaient « ? »
        var movie = Movie(originalLanguage, country);
        var languages = new List<string?> { "Français" };

        //Act
        var resolution = Resolve("", language, movie, languages);

        //Assert
        AssertLanguages(languages, "Français", expected);
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    [DataRow("Français [Québécois] AAC-LC Stéréo 2 Canaux [160kbps] Synchro Studio80", "French", "fra", "Québécois", DisplayName = "Québécois entre crochets")]
    [DataRow("French 2.0 (VFQ)", "", "", "Québécois", DisplayName = "VFQ, Language vide")]
    [DataRow("E-AC-3 5.1 (VFQ)", "French_Canadian", "", "Québécois", DisplayName = "VFQ, Language French_Canadian")]
    [DataRow("AC3-5.1-VO", "Volapuk", "vol", "Anglais", DisplayName = "Code vo (volapük) sur une VO")]
    [DataRow("VOF AC3 5.1", "Multiple languages", "mul", "Français", DisplayName = "VOF, code mul")]
    public void ResolveTrackLanguage_RealTrack_ReturnsLanguage(string title, string language, string isoCode, string expected)
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, language, movie, isoCode: isoCode);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
    }

    // --- Niveau de confiance ---

    [TestMethod]
    public void ResolveTrackLanguage_ExplicitNameConfirmedByBothFields_IsCertaine()
    {
        //Arrange
        var movie = FrenchMovie();

        //Act
        var resolution = Resolve("French (France)", "French (FR)", movie);

        //Assert
        Assert.AreEqual("Français", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Certaine, resolution.Level);
        Assert.IsFalse(resolution.IsContested);
    }

    [TestMethod]
    [DataRow("Hin AC3 5.1 @448kb", DisplayName = "Code en tête du Title")]
    [DataRow("Hin version cinema", DisplayName = "Mot courant confirmé par Language")]
    public void ResolveTrackLanguage_IsoCodeConfirmedByBothFields_IsForte(string title)
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, "hin", movie);

        //Assert
        Assert.AreEqual("Hindi", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_IsoCodeInSingleField_IsMoyenne()
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve("", "eng", movie);

        //Assert
        Assert.AreEqual("Anglais", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Moyenne, resolution.Level);
    }

    [TestMethod]
    [DataRow("DE", "", DisplayName = "Dans Title")]
    [DataRow("", "DE", DisplayName = "Dans Language")]
    public void ResolveTrackLanguage_CountryCode_IsFaible(string title, string language)
    {
        //Arrange — « DE » n'existe que dans la table ISO 3166 ; sans film connu, aucun repli possible
        var movie = new MovieInformation();

        //Act
        var resolution = Resolve(title, language, movie);

        //Assert
        Assert.AreEqual("Allemand", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Faible, resolution.Level);
    }

    [TestMethod]
    [DataRow("JA", "Japonais")]
    [DataRow("KO", "Coréen")]
    [DataRow("SV", "Suédois")]
    public void ResolveTrackLanguage_TwoLetterLanguageCodeInTitle_ReturnsLanguage(string title, string expected)
    {
        //Arrange
        var movie = new MovieInformation();

        //Act
        var resolution = Resolve(title, "", movie);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
    }

    [TestMethod]
    public void ResolveTrackLanguage_TwoLetterCodeOfCountryAndLanguage_ReturnsCountryLanguage()
    {
        //Arrange — « AR » : l'Argentine passe avant l'arabe
        var movie = new MovieInformation();

        //Act
        var resolution = Resolve("AR", "", movie);

        //Assert
        Assert.AreEqual("Espagnol", resolution.Langue);
    }

    [TestMethod]
    public void ResolveTrackLanguage_NothingUsable_IsInconnue()
    {
        //Arrange
        var movie = new MovieInformation();

        //Act
        var resolution = Resolve("Piste 1", "", movie);

        //Assert
        Assert.AreEqual("?", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Inconnue, resolution.Level);
    }

    // --- Québécois ---

    [TestMethod]
    public void ResolveTrackLanguage_VfqInParentheses_ReturnsQuebecois()
    {
        //Arrange — l'espace après la parenthèse empêchait de reconnaître « French (VFQ) »
        var movie = Movie("fr", "CA");

        //Act
        var resolution = Resolve("French (VFQ) - Dolby Digital 5.1", "French", movie);

        //Assert
        Assert.AreEqual("Québécois", resolution.Langue);
    }

    [TestMethod]
    [DataRow("VFQ AC3 5.1", "Francais")]
    [DataRow("QC AC3 5.1", "French")]
    public void ResolveTrackLanguage_QuebecAcronymWithGenericFrench_ReturnsQuebecois(string title, string language)
    {
        //Arrange — le mot générique est plus long que l'acronyme, mais moins précis
        var movie = Movie("fr", "CA");

        //Act
        var resolution = Resolve(title, language, movie);

        //Assert
        Assert.AreEqual("Québécois", resolution.Langue);
    }

    [TestMethod]
    public void ResolveTrackLanguage_CorruptedTitleWithPreciseLanguage_ReturnsQuebecoisUncontested()
    {
        //Arrange — crochet au lieu d'une parenthèse dans Title ; le Québécois précise le Français sans le contredire
        var movie = Movie("fr", "CA");

        //Act
        var resolution = Resolve("French (Canada]", "French (CA)", movie);

        //Assert
        Assert.AreEqual("Québécois", resolution.Langue);
        Assert.IsFalse(resolution.IsContested);
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    [DataRow("E-AC-3 5.1 (Canadian)", DisplayName = "VFQ marquée Canadian entre parenthèses")]
    [DataRow("Canadian", DisplayName = "VFQ marquée Canadian")]
    [DataRow("Français (Québec)", DisplayName = "VFQ marquée Québec")]
    public void ResolveTrackLanguage_QuebecMentionWithGenericFrench_ReturnsQuebecois(string title)
    {
        //Arrange — VFF et VFQ codées toutes deux « fr » : seule la mention du Title les distingue
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, "French", movie);

        //Assert
        Assert.AreEqual("Québécois", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
    }

    [TestMethod]
    [DataRow("VFI (doublée au Québec sans accent) AC3 5.1 @448kbps", DisplayName = "VFI doublée au Québec")]
    [DataRow("E-AC-3 5.1 (Parisian)", DisplayName = "Piste parisienne")]
    public void ResolveTrackLanguage_FranceMarker_ReturnsFrancais(string title)
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, "French", movie);

        //Assert
        Assert.AreEqual("Français", resolution.Langue);
    }

    [TestMethod]
    public void ResolveTrackLanguage_QuebecAcronymWithFranceMarker_ReturnsQuebecois()
    {
        //Arrange — un acronyme explicite l'emporte toujours
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve("FR VFi : AC3 5.1 (VFQ)", "French", movie);

        //Assert
        Assert.AreEqual("Québécois", resolution.Langue);
    }

    // --- Conflit entre Title et Language ---

    [TestMethod]
    [DataRow("French AC3", "English", "Français", DisplayName = "VF codée English")]
    [DataRow("FR VFi : AC3", "English", "Français", DisplayName = "VFi codée English")]
    [DataRow("FR VFQ : AC3 2.0", "English", "Québécois", DisplayName = "VFQ codée English")]
    [DataRow("French [VFQ]", "English (CA)", "Québécois", DisplayName = "VFQ codée English (CA)")]
    public void ResolveTrackLanguage_LanguageIsDefaultEnglish_TitleWinsButIsContested(string title, string language, string expected)
    {
        //Arrange — l'anglais est la valeur par défaut des outils
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, language, movie);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
        Assert.IsTrue(resolution.IsContested);
    }

    [TestMethod]
    [DataRow("English DTS-HD 2.0", "French", "Français")]
    [DataRow("ENG AC3 5.1 @448kbps", "Japanese", "Japonais")]
    public void ResolveTrackLanguage_LanguageIsNotEnglish_LanguageWinsButIsContested(string title, string language, string expected)
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, language, movie);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
        Assert.IsTrue(resolution.IsContested);
    }

    [TestMethod]
    [DataRow("English", "Italian", LanguageResolutionLevel.Moyenne, DisplayName = "Noms explicites : Forte devient Moyenne")]
    [DataRow("ENG", "Ita", LanguageResolutionLevel.Faible, DisplayName = "Codes ISO : Moyenne devient Faible")]
    public void ResolveTrackLanguage_ContestedTrack_LosesOneLevel(string title, string language, LanguageResolutionLevel expected)
    {
        //Arrange
        var movie = Movie("it", "IT");

        //Act
        var resolution = Resolve(title, language, movie);

        //Assert
        Assert.AreEqual("Italien", resolution.Langue);
        Assert.IsTrue(resolution.IsContested);
        Assert.AreEqual(expected, resolution.Level);
    }

    // --- Code ISO 639-2 dans un Title : un mot courant n'est pas une langue ---

    [TestMethod]
    [DataRow("Cat Story 1982", "English", "Anglais", DisplayName = "Cat n'est pas le catalan")]
    [DataRow("Ben-Exemple 1959 BluRay", "English", "Anglais", DisplayName = "Ben n'est pas le bangali")]
    [DataRow("La.Maison.Est.Verte.1946.MULTI", "English", "Anglais", DisplayName = "Est n'est pas l'estonien")]
    [DataRow("Mon Voisin 1958", "French", "Français", DisplayName = "Mon n'est pas le mongol")]
    public void ResolveTrackLanguage_CommonWordInTitle_KeepsExplicitLanguage(string title, string language, string expected)
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, language, movie);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
        Assert.IsFalse(resolution.IsContested);
    }

    [TestMethod]
    [DataRow("HUN AC3 5.1", "Hongrois", DisplayName = "Code en majuscules")]
    [DataRow("FRA 2.0", "Français", DisplayName = "Code en majuscules, langue française")]
    [DataRow("Ita AC3 5.1", "Italien", DisplayName = "Seul mot du champ une fois nettoyé")]
    public void ResolveTrackLanguage_RealIsoCodeInTitle_WinsOverDefaultEnglish(string title, string expected)
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, "English", movie);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
    }

    // --- Code ISO 639-2 fourni par MediaInfo (Language/String3) ---

    [TestMethod]
    [DataRow("Norwegian", "Norwegian", "nor", "Norvégien", DisplayName = "Norvégien dans les deux champs")]
    [DataRow("NO VO : AC3 5.1", "Norwegian", "nor", "Norvégien", DisplayName = "Film norvégien, Title « NO VO »")]
    [DataRow("", "Hebrew", "heb", "Hébreu", DisplayName = "Hébreu, Title vide")]
    [DataRow("VO", "Serbian", "scc", "Serbe", DisplayName = "Serbe, Title « VO »")]
    [DataRow("Ukranian", "Ukrainian", "ukr", "Ukrainien", DisplayName = "Ukrainien, Title mal orthographié")]
    [DataRow("WOLOF  DDP 5.1  640 kbps", "Wolof", "wol", "Wolof", DisplayName = "Wolof")]
    [DataRow("Stereo", "Belarusian", "bel", "Biélorusse", DisplayName = "Biélorusse")]
    [DataRow("DTS 5.1", "Zulu", "zul", "Zoulou", DisplayName = "Zoulou, Title technique")]
    public void ResolveTrackLanguage_EnglishNameUnknownToTables_UsesIsoCodeAsForte(string title, string language, string isoCode, string expected)
    {
        //Arrange — sans le code ISO, le repli VO retombait sur le Français déjà présent
        var movie = FrenchMovie();
        var languages = new List<string?> { "Français" };

        //Act
        var resolution = Resolve(title, language, movie, languages, isoCode);

        //Assert
        AssertLanguages(languages, "Français", expected);
        Assert.AreEqual(LanguageResolutionLevel.Forte, resolution.Level);
        StringAssert.Contains(resolution.Reason, $"« {isoCode} » fourni par MediaInfo");
    }

    [TestMethod]
    [DataRow("qaa", "qaa", DisplayName = "Code qaa")]
    [DataRow("No linguistic content or not applicable", "zxx", DisplayName = "Film muet : zxx")]
    [DataRow("Multiple languages", "mul", DisplayName = "Code mul")]
    [DataRow("", "", DisplayName = "Code vide")]
    public void ResolveTrackLanguage_PseudoIsoCode_FallsBackOnOriginalLanguage(string language, string isoCode)
    {
        //Arrange
        var movie = Movie("en", "GB");
        var languages = new List<string?> { "Français" };

        //Act
        var resolution = Resolve("", language, movie, languages, isoCode);

        //Assert
        AssertLanguages(languages, "Français", "Anglais");
        Assert.AreEqual(LanguageResolutionLevel.Deduite, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_NameAlreadyMatches_IsoCodeDoesNotOverride()
    {
        //Arrange — le code « fra » est moins précis que « French (CA) »
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve("", "French (CA)", movie, isoCode: "fra");

        //Assert
        Assert.AreEqual("Québécois", resolution.Langue);
        StringAssert.Contains(resolution.Reason, "nom explicite");
    }

    // --- Repli sur la langue originale du film ---

    [TestMethod]
    [DataRow("en", "US", "Anglais", DisplayName = "Film anglais")]
    [DataRow("bg", "BG", "Bulgare", DisplayName = "Film bulgare")]
    [DataRow("lt", "LT", "Lituanien", DisplayName = "Film lituanien")]
    [DataRow("ka", "GE", "Géorgien", DisplayName = "Film géorgien")]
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
    public void ResolveTrackLanguage_VoTrack_FallsBackOnOriginalLanguage(string originalLanguage, string country, string expected)
    {
        //Arrange
        var movie = Movie(originalLanguage, country);
        var languages = new List<string?> { "Français" };

        //Act
        var resolution = Resolve("VO", "", movie, languages);

        //Assert
        AssertLanguages(languages, "Français", expected);
        Assert.AreEqual(LanguageResolutionLevel.Deduite, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_VoTagInLanguageField_UsesOriginalLanguage()
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve("", "VO", movie);

        //Assert
        Assert.AreEqual("Anglais", resolution.Langue);
        Assert.AreEqual(LanguageResolutionLevel.Deduite, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_SerboCroatianVoTrack_ReturnsSerboCroatian()
    {
        //Arrange — cas réel : piste VO étiquetée « sh »
        var movie = Movie("sh", "YU");

        //Act
        var resolution = Resolve("SH VO : AAC 2.0", "sh", movie);

        //Assert
        Assert.AreEqual("Serbo-croate", resolution.Langue);
    }

    [TestMethod]
    [DataRow("JP", "Japonais", DisplayName = "Japon")]
    [DataRow("BE", "Français", DisplayName = "Belgique : pas lue comme du biélorusse")]
    public void ResolveTrackLanguage_NoOriginalLanguage_FallsBackOnProductionCountry(string country, string expected)
    {
        //Arrange
        var movie = Movie(null, country);

        //Act
        var resolution = Resolve("VO", "", movie);

        //Assert
        Assert.AreEqual(expected, resolution.Langue);
    }

    [TestMethod]
    public void ResolveTrackLanguage_CountryWithoutSingleLanguage_IsInconnue()
    {
        //Arrange — « CA » ne doit pas être lu comme du catalan
        var movie = Movie(null, "CA");

        //Act
        var resolution = Resolve("VO", "", movie);

        //Assert
        Assert.AreEqual("?", resolution.Langue);
    }

    [TestMethod]
    public void ResolveTrackLanguage_VoWithoutProductionCountry_IsInconnue()
    {
        //Arrange
        var movie = Movie("en", null);

        //Act
        var resolution = Resolve("VO", "", movie);

        //Assert
        Assert.AreEqual(LanguageResolutionLevel.Inconnue, resolution.Level);
    }

    // --- Langue déjà trouvée sur une autre piste ---

    [TestMethod]
    [DataRow("VFF", "fre", null, "Français", LanguageResolutionLevel.Certaine, DisplayName = "Nom dans Title")]
    [DataRow("", "Norwegian Bokmal", "nob", "Norvégien", LanguageResolutionLevel.Forte, DisplayName = "Code ISO de MediaInfo")]
    [DataRow("DE", "", null, "Allemand", LanguageResolutionLevel.Faible, DisplayName = "Code pays")]
    [DataRow("VO", "", null, "Anglais", LanguageResolutionLevel.Deduite, DisplayName = "Repli VO, Title « VO »")]
    [DataRow("", "", null, "Anglais", LanguageResolutionLevel.Deduite, DisplayName = "Repli VO, champs vides")]
    public void ResolveTrackLanguage_LanguageAlreadyFound_IsDuplicate(string title, string language, string? isoCode,
        string found, LanguageResolutionLevel expectedLevel)
    {
        //Arrange — un doublon n'ajoute rien, et surtout pas « ? » ni la langue originale
        var movie = EnglishMovie();
        var languages = new List<string?> { found };

        //Act
        var resolution = Resolve(title, language, movie, languages, isoCode);

        //Assert
        AssertLanguages(languages, found);
        Assert.IsTrue(resolution.IsDuplicate);
        Assert.AreEqual(found, resolution.Langue);
        Assert.AreEqual(expectedLevel, resolution.Level);
    }

    [TestMethod]
    public void ResolveTrackLanguage_SecondUnknownTrack_IsDuplicate()
    {
        //Arrange
        var movie = new MovieInformation();
        var languages = new List<string?> { "?" };

        //Act
        var resolution = Resolve("Piste B", "", movie, languages);

        //Assert
        AssertLanguages(languages, "?");
        Assert.IsTrue(resolution.IsDuplicate);
    }

    // --- Pistes écartées ---

    [TestMethod]
    public void ResolveTrackLanguage_AudioDescription_IsIgnoredBeforeCleanup()
    {
        //Arrange — branchement de AudioTrackExclusionRules, sur un cas où le nettoyage retire « Audio »
        var movie = FrenchMovie();
        var languages = new List<string?>();

        //Act
        var resolution = Resolve("French [Audiodescription]", "French", movie, languages);

        //Assert
        Assert.AreEqual(LanguageResolutionLevel.Ignoree, resolution.Level);
        Assert.IsEmpty(languages);
    }

    [TestMethod]
    [DataRow("French AC3", "und", "und", DisplayName = "und dans Language")]
    [DataRow("und", "French", "", DisplayName = "und dans Title")]
    public void ResolveTrackLanguage_UndInOneField_ReadsTheOther(string title, string language, string isoCode)
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, language, movie, isoCode: isoCode);

        //Assert
        Assert.AreEqual("Français", resolution.Langue);
    }

    [TestMethod]
    [DataRow("und", "")]
    [DataRow("und", "und")]
    [DataRow("Surround", "und")]
    public void ResolveTrackLanguage_UndWithoutOtherLanguage_IsIgnoree(string title, string language)
    {
        //Arrange
        var movie = EnglishMovie();

        //Act
        var resolution = Resolve(title, language, movie);

        //Assert
        Assert.AreEqual(LanguageResolutionLevel.Ignoree, resolution.Level);
    }

    // --- Plusieurs pistes d'un même fichier ---

    [TestMethod]
    [DataRow("sr", "YU", DisplayName = "Film serbe")]
    [DataRow("en", "US", DisplayName = "Film anglais : le repli VO donnerait Anglais")]
    public void ResolveTracks_FrenchAndSerbianTracks_ReturnsBothLanguages(string originalLanguage, string country)
    {
        //Arrange — seul le code ISO désigne le serbe
        var movie = Movie(originalLanguage, country);

        //Act
        var languages = ResolveFile(movie,
            Track(0, "Français AC3 5.1 @ 448 Kbps", "French", "fra"),
            Track(1, "Serbian AC3 5.1 @ 448 Kbps", "Serbian", "scc"));

        //Assert
        AssertLanguages(languages, "Français", "Serbe");
    }

    [TestMethod]
    public void ResolveTracks_LatinAmericanAndSpainSpanish_ReturnsSingleEspagnol()
    {
        //Arrange — es-419 puis es-ES
        var movie = EnglishMovie();

        //Act
        var languages = ResolveFile(movie,
            Track(0, "", "Spanish (Latin America)", "spa"),
            Track(1, "", "Spanish (ES)", "spa"));

        //Assert
        AssertLanguages(languages, "Espagnol");
    }

    [TestMethod]
    [DataRow("English AC3 5.1")]
    [DataRow("French AC3 5.1", DisplayName = "Title qui l'emporterait sur Language = English")]
    public void ResolveTracks_TitleCopiedOnBothTracks_KeepsBothLanguages(string copiedTitle)
    {
        //Arrange — branchement de CopiedTrackTitleDetector
        var movie = EnglishMovie();

        //Act
        var languages = ResolveFile(movie,
            Track(0, copiedTitle, "French", "fra"),
            Track(1, copiedTitle, "English", "eng"));

        //Assert
        AssertLanguages(languages, "Français", "Anglais");
    }

    [TestMethod]
    public void ResolveTracks_LanguageCopiedOnAllTracks_TitlesDecide()
    {
        //Arrange — branchement de UnreliableTrackLanguageDetector
        var movie = EnglishMovie();

        //Act
        var languages = ResolveFile(movie,
            Track(0, "FR VFF : AC3 5.1", "French", "fra"),
            Track(1, "FR VFQ : AC3 5.1", "French", "fra"),
            Track(2, "ENG VO : AC3 5.1", "French", "fra"));

        //Assert
        AssertLanguages(languages, "Français", "Québécois", "Anglais");
    }
}
