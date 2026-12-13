using System.Diagnostics;
using System.Reflection;
using MediaInfo;
using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

public class AudioTrackExtractor(string fullFileName, ILogger? logger = null) : IAudioTrackExtractor
{
    private const string Vo = "VO";
    private static readonly List<string> QuebecoisAcronyms = ["VFQ", "VOQ", "VQ", "QC"];

    // Mentions indirectes du doublage québécois ("E-AC-3 5.1 (Canadian)", "Français (Québec)") :
    // ignorées si le champ porte aussi un marqueur de version française de France ou
    // internationale ("VFI (doublée au Québec sans accent)" reste Français).
    private static readonly List<string> QuebecMentions = ["Canada", "Canadian", "Quebec", "Québec"];
    private static readonly List<string> FranceVersionMarkers = ["France", "Parisian", "TrueFrench", "VFB", "VFF", "VFI"];
    private static readonly List<string> GenericFrenchCodes = ["French", "Français", "Francais"];

    // Listes cherchées en mot entier dans Title et Language/String : les listes spécifiques (noms
    // de pays, texte libre, acronymes) passent avant les codes ISO 639-2 génériques.
    private static readonly List<VideoLanguage> SpecificLanguages =
        [.. LanguagesByCountry.ByEnglishCountryNames, .. LanguagesByCountry.FreeTextLanguages];
    private static readonly List<VideoLanguage> GenericIsoLanguages =
        [.. LanguagesByIso6392.Iso6392, .. LanguagesByIso6392.CodesPaysNonConformes];

    /// <param name="movieInformation"></param>
    /// <param name="session">
    /// Session partagée : quand elle est fournie, le fichier n'est pas réouvert. Sinon une session
    /// dédiée est créée le temps de l'extraction.
    /// </param>
    public List<string?> Extract(MovieInformation movieInformation, MediaInfoSession? session = null)
    {
        List<string?> audioTracks;
        var resolutions = new List<LanguageResolution>();
        var sw = Stopwatch.StartNew();
        using var ownedSession = session is null ? new MediaInfoSession(fullFileName, logger) : null;
        var mediaInfo = session ?? ownedSession!;

        LogMovieContext(movieInformation);

        try
        {
            if (!mediaInfo.IsOpen)
            {
                logger?.Log($"[META - Audio (MediaInfo)] ⚠ {string.Format(CoreTexts.MediaInfoOpenFailed, fullFileName)}");
                audioTracks = GetAudioTrackFromTagLib(mediaInfo, movieInformation, resolutions, sw);
                return LogSummaryAndSort(audioTracks, resolutions);
            }

            if (mediaInfo.NativeLibraryMissing)
            {
                logger?.Log($"[META - Audio (MediaInfo)] ⚠ {CoreTexts.MediaInfoLibraryMissing}");
                audioTracks = GetAudioTrackFromTagLib(mediaInfo, movieInformation, resolutions, sw);
                return LogSummaryAndSort(audioTracks, resolutions);
            }

            // Le format du conteneur (lu une seule fois à l'ouverture de la session) détermine le type
            var format = mediaInfo.GeneralFormat;

            var audioCount = mediaInfo.CountGet(StreamKind.Audio);

            if (audioCount == 0)
            {
                // Fallback sur TagLib si MediaInfo ne trouve rien
                audioTracks = GetAudioTrackFromTagLib(mediaInfo, movieInformation, resolutions, sw);
                return LogSummaryAndSort(audioTracks, resolutions);
            }

            var isMp4Format = format.Contains("MPEG-4", StringComparison.OrdinalIgnoreCase) ||
                              format.Contains("QuickTime", StringComparison.OrdinalIgnoreCase);

            audioTracks = ExtractAudioTracksFromMediaInfo(mediaInfo, movieInformation, audioCount, isMp4Format, resolutions, sw);

            // Si aucune langue trouvée, chercher la langue originale
            if (audioTracks.Count == 0)
            {
                ApplyVersionOriginalFallback(movieInformation, audioTracks, resolutions);
            }
        }
        catch (Exception ex)
        {
            logger?.Log($"[META - Audio (MediaInfo)] {string.Format(CoreTexts.AudioMediaInfoError, ex.Message)}");
            // Fallback sur TagLib en cas d'erreur (les résolutions partielles de MediaInfo sont écartées)
            resolutions.Clear();
            audioTracks = GetAudioTrackFromTagLib(mediaInfo, movieInformation, resolutions, sw);
        }

        return LogSummaryAndSort(audioTracks, resolutions);
    }

    /// <summary>
    /// Contexte du film utilisé par les replis "VO" : pays de production, langue originale et la
    /// langue qu'en déduira <see cref="CheckVersionOriginal"/> (ou son absence, qui mène à "?").
    /// </summary>
    private void LogMovieContext(MovieInformation movieInformation)
    {
        var fallbackLanguage = string.IsNullOrWhiteSpace(movieInformation.ProductionCountry)
            ? CoreTexts.AudioNoFallbackCountryMissing
            : FindOriginalLanguage(movieInformation) ?? CoreTexts.AudioNoFallbackUnknownCode;

        logger?.Log($"[META - Audio] {string.Format(CoreTexts.AudioMovieContext, movieInformation.ProductionCountry, movieInformation.OriginalLanguage, fallbackLanguage)}");
    }

    /// <summary>
    /// Journalise le bilan des langues retenues puis trie la liste en mettant les "?" à la fin.
    /// </summary>
    private List<string?> LogSummaryAndSort(List<string?> audioTracks, List<LanguageResolution> resolutions)
    {
        LogSummary(resolutions);
        return SortAudioTracksWithUnknownAtEnd(audioTracks);
    }

    /// <summary>
    /// Bilan du fichier : chaque langue retenue avec sa jauge, et la fiabilité globale qui est
    /// celle du maillon le plus faible (les pistes ignorées et les doublons n'en font pas partie).
    /// </summary>
    private void LogSummary(List<LanguageResolution> resolutions)
    {
        if (logger == null)
            return;

        var retained = resolutions
            .Where(r => r.Level != LanguageResolutionLevel.Ignoree && !r.IsDuplicate)
            .ToList();

        if (retained.Count == 0)
        {
            logger.Log($"[META - Audio] {CoreTexts.AudioSummaryNone}");
            return;
        }

        var weakest = retained.MinBy(r => r.Level)!;
        var details = string.Join(" · ", retained.Select(r => $"{r.Langue} {r.Gauge}"));
        var weakestNote = retained.All(r => r.Level == weakest.Level)
            ? string.Empty
            : $" {string.Format(CoreTexts.AudioWeakestLink, weakest.Level == LanguageResolutionLevel.Inconnue ? CoreTexts.AudioUnidentifiedTrack : weakest.Langue)}";

        logger.Log($"[META - Audio] {string.Format(CoreTexts.AudioSummary, details, weakest.Label)}{weakestNote}");
    }

    /// <summary>
    /// Dernier recours quand aucune piste n'a donné de langue : langue originale du film.
    /// </summary>
    private static void ApplyVersionOriginalFallback(MovieInformation movieInformation, List<string?> audioTracks, List<LanguageResolution> resolutions)
    {
        var langue = CheckVersionOriginal(movieInformation, Vo, audioTracks, out var isDuplicate);
        if (langue != null)
        {
            resolutions.Add(Deduced(langue, isDuplicate, string.Format(CoreTexts.ReasonNoUsableTrack, OriginalLanguageCode(movieInformation))));
        }
    }

    /// <summary>
    /// Trie la liste des pistes audio en mettant les "?" à la fin
    /// </summary>
    private static List<string?> SortAudioTracksWithUnknownAtEnd(List<string?> audioTracks)
    {
        return [.. audioTracks.OrderBy(track => track == "?"
            ? 1
            : 0
        )];
    }

    /// <summary>
    /// Lit les pistes audio dans la session MediaInfo partagée puis résout leur langue. En MP4, les
    /// pistes marquées Default=Yes passent en premier, puis l'ordre d'apparition.
    /// </summary>
    private List<string?> ExtractAudioTracksFromMediaInfo(MediaInfoSession mediaInfo, MovieInformation movieInformation, int audioCount, bool isMp4, List<LanguageResolution> resolutions, Stopwatch sw)
    {
        var trackLabel = isMp4 ? "MP4 - Track" : "Track";
        var tracks = new List<AudioTrackMetadata>();

        for (var i = 0; i < audioCount; i++)
        {
            var track = ReadAudioTrackMetadata(mediaInfo, i);
            tracks.Add(track);

            var defaultFlag = isMp4 ? $" | Default=[{(track.IsDefault ? "Yes" : "No")}]" : string.Empty;
            logger?.Log($"[META - Audio (MediaInfo)] {trackLabel} {i}: Name=[{track.Title}] | Language=[{track.LanguageName}] | ISO=[{track.IsoCode}]{defaultFlag}   | {sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms");
        }

        if (isMp4)
            tracks = [.. tracks.OrderByDescending(t => t.IsDefault).ThenBy(t => t.Index)];

        return ResolveTracks(tracks, movieInformation, resolutions, sw, trackLabel);
    }

    /// <summary>
    /// Lit dans la session MediaInfo partagée les champs d'une piste audio utiles à la détection.
    /// </summary>
    private static AudioTrackMetadata ReadAudioTrackMetadata(MediaInfoSession mediaInfo, int index) =>
        new(index,
            mediaInfo.Get(StreamKind.Audio, index, "Title"),
            mediaInfo.Get(StreamKind.Audio, index, "Language/String"),
            mediaInfo.Get(StreamKind.Audio, index, "Language/String3"),
            mediaInfo.Get(StreamKind.Audio, index, "Default").Equals("Yes", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Résout la langue de chaque piste, dans l'ordre fourni, et retourne les langues retenues
    /// (sans doublon). Les lignes Track de toutes les pistes sont journalisées avant la résolution :
    /// chaque ligne ↳ rappelle donc <paramref name="trackLabel"/> et l'index de sa piste.
    /// </summary>
    private List<string?> ResolveTracks(IReadOnlyList<AudioTrackMetadata> tracks, MovieInformation movieInformation, List<LanguageResolution> resolutions, Stopwatch sw, string trackLabel)
    {
        var audioTracks = new List<string?>();

        foreach (var track in DropUnreliableFields(tracks))
        {
            var resolution = ResolveTrackLanguage(track.Title, track.LanguageName, track.IsoCode, movieInformation, audioTracks, sw);
            resolutions.Add(resolution);
            logger?.Log($"[META - Audio (MediaInfo)]   ↳ {trackLabel} {track.Index} : {resolution}");
        }

        return audioTracks;
    }

    /// <summary>
    /// Analyse les pistes du fichier ensemble et efface les champs qui ne décrivent pas la langue
    /// de leur piste : Title recopié sur des pistes de langues différentes
    /// (<see cref="CopiedTrackTitleDetector"/>), puis Language/String recopié ou croisé avec le
    /// Title d'une autre piste (<see cref="UnreliableTrackLanguageDetector"/>, le code ISO 639-2
    /// qui en dérive est effacé avec lui).
    /// </summary>
    private List<AudioTrackMetadata> DropUnreliableFields(IReadOnlyList<AudioTrackMetadata> tracks)
    {
        var reliable = tracks.ToList();

        // Les deux analyses comparent des pistes entre elles : rien à faire avec une seule piste
        if (reliable.Count < 2)
            return reliable;

        foreach (var index in CopiedTrackTitleDetector.Find(reliable).Order())
        {
            var track = reliable[index];
            logger?.Log($"[META - Audio (MediaInfo)] Track {track.Index}: {string.Format(CoreTexts.AudioTitleCopied, track.Title)}");
            reliable[index] = track with { Title = null };
        }

        var fieldLanguages = reliable
            .Select(track =>
            {
                var languageLanguage = FindFieldLanguage(track.LanguageName);
                return (FindTitleLanguage(track.Title, languageLanguage), languageLanguage);
            })
            .ToList();

        foreach (var index in UnreliableTrackLanguageDetector.Find(fieldLanguages).Order())
        {
            var track = reliable[index];
            logger?.Log($"[META - Audio (MediaInfo)] Track {track.Index}: {string.Format(CoreTexts.AudioLanguageCopied, track.LanguageName, track.Title)}");
            reliable[index] = track with { LanguageName = null, IsoCode = null };
        }

        return reliable;
    }

    /// <summary>
    /// Langue désignée par un champ seul (Title ou Language/String), avec la même recherche que
    /// <see cref="TryResolveBestLanguageMatch"/> : listes spécifiques d'abord, puis ISO 639-2.
    /// Null si le champ est vide, écarté (commentaire, audiodescription) ou sans langue connue.
    /// </summary>
    private static string? FindFieldLanguage(string? value)
    {
        if (AudioTrackExclusionRules.IsExcluded(value, null))
            return null;

        var cleaned = CleanForMatching(value);
        return (FindBestMatchInList(cleaned, SpecificLanguages) ?? FindBestMatchInList(cleaned, GenericIsoLanguages))?.Langue;
    }

    /// <summary>
    /// Langue désignée par un Title, en écartant un code ISO qui n'est qu'un mot courant
    /// (<see cref="TitleIsoCodeCredibility"/>) sauf si Language/String le confirme.
    /// </summary>
    private static string? FindTitleLanguage(string? title, string? languageLanguage)
    {
        if (AudioTrackExclusionRules.IsExcluded(title, null))
            return null;

        var cleaned = CleanForMatching(title);
        return (FindBestMatchInList(cleaned, SpecificLanguages) ?? FindCredibleTitleIsoMatch(cleaned, languageLanguage))?.Langue;
    }

    /// <summary>
    /// Code ISO générique du Title, retenu s'il est confirmé par Language/String ou crédible seul.
    /// </summary>
    private static VideoLanguage? FindCredibleTitleIsoMatch(string? cleanedTitle, string? languageLanguage)
    {
        var match = FindBestMatchInList(cleanedTitle, GenericIsoLanguages);
        if (match == null)
            return null;

        var isConfirmed = languageLanguage != null && !TrackLanguageConflictResolver.AreInConflict(match.Langue, languageLanguage);
        return isConfirmed || TitleIsoCodeCredibility.IsCredible(match.Code!, cleanedTitle!) ? match : null;
    }

    /// <summary>
    /// Méthode de secours pour extraire les pistes audio via TagLib (Matroska uniquement : TagLib
    /// n'expose pas la langue des pistes MP4)
    /// </summary>
    private List<string?> GetAudioTrackFromTagLib(MediaInfoSession session, MovieInformation movieInformation, List<LanguageResolution> resolutions, Stopwatch sw)
    {
        var audioTracks = new List<string?>();

        try
        {
            var audioLangues = session.TagLibFile.Properties.Codecs.Where(c => c.MediaTypes == TagLib.MediaTypes.Audio).ToList();

            if (audioLangues.Count == 0)
                return audioTracks;

            if (audioLangues[0] is not TagLib.Matroska.AudioTrack)
                return audioTracks;

            audioLangues.ForEach(track =>
            {
                var trackName = typeof(TagLib.Matroska.Track)
                    .GetField("track_name", BindingFlags.NonPublic | BindingFlags.Instance)?
                    .GetValue(track)?.ToString()?.Trim();
                var trackLanguage = typeof(TagLib.Matroska.Track)
                    .GetField("track_language", BindingFlags.NonPublic | BindingFlags.Instance)?
                    .GetValue(track)?.ToString()?.Trim();

                logger?.Log($"[META - Audio (TagLib)] {string.Format(CoreTexts.AudioFallbackTrack, $"TrackName:[{trackName}] | TrackLanguage:[{trackLanguage}]")}   | {sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms");

                // TagLib renvoie le code brut du conteneur (ex. "nor", "fre") : il sert aussi de code ISO
                var resolution = ResolveTrackLanguage(trackName, trackLanguage, trackLanguage, movieInformation, audioTracks, sw);
                resolutions.Add(resolution);
                logger?.Log($"[META - Audio (TagLib)]   ↳ {resolution}");
            });

            if (audioTracks.Count == 0)
            {
                ApplyVersionOriginalFallback(movieInformation, audioTracks, resolutions);
            }
        }
        catch (Exception ex)
        {
            logger?.Log($"[META - Audio (TagLib)] {string.Format(CoreTexts.AudioTagLibError, ex.Message)}");
        }

        return audioTracks;
    }

    /// <summary>
    /// Détermine la langue d'une piste et l'ajoute à <paramref name="audioTracks"/>. Retourne la
    /// résolution obtenue : la langue et son niveau de confiance, qui dépend de l'étape du
    /// pipeline ayant trouvé la langue.
    /// </summary>
    /// <remarks>
    /// <paramref name="trackIsoCode"/> est le code ISO 639-2 fourni par MediaInfo (Language/String3) :
    /// il sert quand ni Title ni Language/String ne nomment une langue connue des tables
    /// (ex. "Norwegian" absent, mais code "nor"), avant tout repli VO. Null s'il est inconnu.
    /// </remarks>
    private LanguageResolution ResolveTrackLanguage(string? trackName, string? trackLanguage, string? trackIsoCode, MovieInformation movieInformation, List<string?> audioTracks, Stopwatch sw)
    {
        var bestMatch = TryResolveBestLanguageMatch(trackName, trackLanguage, audioTracks);
        if (bestMatch != null) return bestMatch;

        var isoMatch = TryResolveFromIsoCode(trackIsoCode, audioTracks);
        if (isoMatch != null) return isoMatch;

        // Une langue déjà présente (doublon) termine la résolution de la piste sans rien ajouter :
        // sinon la piste poursuivrait jusqu'au "?" alors que sa langue est connue.
        string? langue;
        bool isDuplicate;

        if (!string.IsNullOrEmpty(trackName) && trackName.Contains(Vo))
        {
            logger?.Log($"[META - Audio (MediaInfo)] {string.Format(CoreTexts.AudioCheckOriginalVersion, $"TrackName = [{trackName}]")}   | {sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms");
            if ((langue = CheckVersionOriginal(movieInformation, trackName, audioTracks, out isDuplicate)) != null)
                return Deduced(langue, isDuplicate, string.Format(CoreTexts.ReasonOriginalVersionTag, "Title", OriginalLanguageCode(movieInformation)));
        }

        if (!string.IsNullOrEmpty(trackLanguage) && trackLanguage.Contains(Vo))
        {
            logger?.Log($"[META - Audio (MediaInfo)] {string.Format(CoreTexts.AudioCheckOriginalVersion, $"TrackLanguage = [{trackLanguage}]")}   | {sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms");
            if ((langue = CheckVersionOriginal(movieInformation, trackLanguage, audioTracks, out isDuplicate)) != null)
                return Deduced(langue, isDuplicate, string.Format(CoreTexts.ReasonOriginalVersionTag, "Language", OriginalLanguageCode(movieInformation)));
        }

        if (trackName is { Length: 2 })
        {
            logger?.Log($"[META - Audio (MediaInfo)] {string.Format(CoreTexts.AudioCheckCountryCode, $"TrackName = [{trackName}]")}   | {sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms");
            if ((langue = CheckIso3166(trackName, audioTracks, out isDuplicate)) != null)
                return new LanguageResolution(langue, LanguageResolutionLevel.Faible, string.Format(CoreTexts.ReasonCountryCode, trackName, "Title"), IsDuplicate: isDuplicate);
        }

        if (trackLanguage is { Length: 2 })
        {
            logger?.Log($"[META - Audio (MediaInfo)] {string.Format(CoreTexts.AudioCheckCountryCode, $"TrackLanguage = [{trackLanguage}]")}   | {sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms");
            if ((langue = CheckIso3166(trackLanguage, audioTracks, out isDuplicate)) != null)
                return new LanguageResolution(langue, LanguageResolutionLevel.Faible, string.Format(CoreTexts.ReasonCountryCode, trackLanguage, "Language"), IsDuplicate: isDuplicate);
        }

        if ((langue = CheckVersionOriginal(movieInformation, Vo, audioTracks, out isDuplicate)) != null)
            return Deduced(langue, isDuplicate, string.Format(CoreTexts.ReasonNothingUsable, OriginalLanguageCode(movieInformation)));

        // Plusieurs pistes inconnues ne donnent qu'un seul "?", comme pour toute autre langue
        return LanguageResolution.Unknown() with { IsDuplicate = AddIfAbsent(audioTracks, "?") };
    }

    /// <summary>
    /// Langue du code ISO 639-2 fourni par MediaInfo, ajoutée si elle n'est pas déjà présente.
    /// Niveau Forte : le code est calculé par MediaInfo à partir du conteneur, il ne dépend pas du
    /// texte libre d'un Title. Retourne null si le code est vide, inconnu ou ne désigne aucune langue.
    /// </summary>
    private static LanguageResolution? TryResolveFromIsoCode(string? isoCode, List<string?> audioTracks)
    {
        var langue = LanguagesByIso6392.FindByMediaInfoCode(isoCode);
        if (langue == null)
            return null;

        var isDuplicate = AddIfAbsent(audioTracks, langue);
        return new LanguageResolution(langue, LanguageResolutionLevel.Forte, string.Format(CoreTexts.ReasonMediaInfoIsoCode, isoCode!.Trim()), IsDuplicate: isDuplicate);
    }

    /// <summary>
    /// Résolution "Déduite" pour la langue trouvée par <see cref="CheckVersionOriginal"/>.
    /// </summary>
    private static LanguageResolution Deduced(string langue, bool isDuplicate, string reason) =>
        new(langue, LanguageResolutionLevel.Deduite, reason, IsDuplicate: isDuplicate);

    /// <summary>
    /// Résout la langue en comparant les meilleurs matches de trackName et trackLanguage,
    /// et retient le plus spécifique (ex: "French (CA)" dans Language/String doit l'emporter
    /// sur un match générique "French" trouvé dans un Title corrompu).
    /// Retourne null si aucun des deux champs ne permet de conclure.
    /// </summary>
    private static LanguageResolution? TryResolveBestLanguageMatch(string? trackName, string? trackLanguage, List<string?> audioTracks)
    {
        // Test sur les valeurs brutes : le nettoyage retire "Audio", ce qui transformait
        // "Audiodescription" en "description" et empêchait l'exclusion
        if (AudioTrackExclusionRules.IsExcluded(trackName, trackLanguage))
            return LanguageResolution.Ignored(CoreTexts.ReasonCommentary);

        var cleanedName = CleanForMatching(trackName);
        var cleanedLanguage = CleanForMatching(trackLanguage);

        if (cleanedName == null && cleanedLanguage == null)
            return null;

        if (IsUndetermined(cleanedName) || IsUndetermined(cleanedLanguage))
        {
            // "und" ne dit rien sur la langue : il ne doit pas effacer une langue lisible dans l'autre champ
            var otherField = IsUndetermined(cleanedName) ? cleanedLanguage : cleanedName;
            if (IsUndetermined(otherField) ||
                (FindBestMatchInList(otherField, SpecificLanguages) ?? FindBestMatchInList(otherField, GenericIsoLanguages)) == null)
                return LanguageResolution.Ignored(CoreTexts.ReasonUndetermined);

            cleanedName = IsUndetermined(cleanedName) ? null : cleanedName;
            cleanedLanguage = IsUndetermined(cleanedLanguage) ? null : cleanedLanguage;
        }

        var nameSpecific = FindBestMatchInList(cleanedName, SpecificLanguages);
        var languageSpecific = FindBestMatchInList(cleanedLanguage, SpecificLanguages);

        // Meilleur match de chaque champ (liste spécifique d'abord, ISO générique sinon) :
        // sert à savoir si l'autre champ confirme ou contredit la langue retenue.
        var languageMatch = languageSpecific ?? FindBestMatchInList(cleanedLanguage, GenericIsoLanguages);
        var nameMatch = nameSpecific ?? FindCredibleTitleIsoMatch(cleanedName, languageMatch?.Langue);

        // Title et Language désignent deux langues différentes : TrackLanguageConflictResolver
        // tranche. Sinon, le match le plus spécifique l'emporte (listes spécifiques d'abord, puis
        // code le plus long, ex. "French (CA)" plutôt que "French").
        var match = TrackLanguageConflictResolver.ResolveConflict(nameMatch, languageMatch)
                    ?? PickBestMatch(nameSpecific, languageSpecific)
                    ?? PickBestMatch(nameMatch, languageMatch);

        if (match == null)
            return null;

        var isSpecific = ReferenceEquals(match, nameSpecific) || ReferenceEquals(match, languageSpecific);
        var resolved = OverrideWithQuebecoisIfAcronymPresent(match, cleanedName, cleanedLanguage);
        var resolution = RateMatch(match, resolved, isSpecific, nameMatch, languageMatch);

        return AddIfAbsent(audioTracks, resolved.Langue) ? resolution with { IsDuplicate = true } : resolution;
    }

    /// <summary>
    /// Ajoute <paramref name="langue"/> à <paramref name="audioTracks"/> si elle n'y est pas déjà.
    /// Retourne true si elle y était (doublon : rien n'est ajouté, mais la piste est bien résolue).
    /// </summary>
    private static bool AddIfAbsent(List<string?> audioTracks, string? langue)
    {
        if (langue != null && audioTracks.Contains(langue))
            return true;

        audioTracks.Add(langue);
        return false;
    }

    /// <summary>
    /// Note la fiabilité d'un match : nom explicite (listes <see cref="LanguagesByCountry"/>) ou
    /// simple code ISO 639-2, confirmé ou non par l'autre champ. Si Title et Language désignent
    /// deux langues différentes, le gagnant est conservé mais le niveau baisse d'un cran
    /// (piste "contestée").
    /// </summary>
    private static LanguageResolution RateMatch(VideoLanguage match, VideoLanguage resolved, bool isSpecific, VideoLanguage? nameMatch, VideoLanguage? languageMatch)
    {
        var isQuebecoisOverride = !ReferenceEquals(resolved, match);

        if (!isQuebecoisOverride && nameMatch != null && languageMatch != null && nameMatch.Langue == languageMatch.Langue)
        {
            return new LanguageResolution(match.Langue,
                isSpecific
                    ? LanguageResolutionLevel.Certaine
                    : LanguageResolutionLevel.Forte,
                string.Format(isSpecific ? CoreTexts.ReasonExplicitNameConfirmed : CoreTexts.ReasonIsoCodeConfirmed, match.Code));
        }

        var resolution = isQuebecoisOverride
            ? new LanguageResolution(resolved.Langue, LanguageResolutionLevel.Forte, string.Format(CoreTexts.ReasonQuebecois, match.Code))
            : new LanguageResolution(match.Langue,
                isSpecific ? LanguageResolutionLevel.Forte : LanguageResolutionLevel.Moyenne,
                string.Format(isSpecific ? CoreTexts.ReasonExplicitNameInField : CoreTexts.ReasonIsoCodeInField,
                    match.Code, ReferenceEquals(match, nameMatch) ? "Title" : "Language"));

        // Un Québécois forcé par acronyme peut lui aussi contredire l'autre champ (ex.
        // Title "French [VFQ]", Language "English (CA)") : la piste est alors contestée
        if (!TrackLanguageConflictResolver.AreInConflict(nameMatch?.Langue, languageMatch?.Langue))
            return resolution;

        return resolution.Downgrade() with
        {
            IsContested = true,
            Reason = $"{resolution.Reason} ; Title={nameMatch!.Langue} ≠ Language={languageMatch!.Langue}"
        };
    }

    private static string? CleanForMatching(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        WordAtRemoved.ForEach(w => value = value?.Replace(w, string.Empty, StringComparison.InvariantCultureIgnoreCase).Trim());
        return value;
    }

    private static bool IsUndetermined(string? value)
    {
        return value != null && value.Equals("Und", StringComparison.InvariantCultureIgnoreCase);
    }

    /// <summary>
    /// Retient, parmi les codes qui matchent (mot entier) dans <paramref name="value"/>,
    /// celui dont le Code est le plus long (le plus spécifique).
    /// </summary>
    private static VideoLanguage? FindBestMatchInList(string? value, IEnumerable<VideoLanguage> list)
    {
        if (value == null)
            return null;

        return list
            .Where(lang => lang.Code != null && IsWholeWordMatch(value, lang.Code))
            .OrderByDescending(lang => lang.Code!.Length)
            .FirstOrDefault();
    }

    /// <summary>
    /// Choisit le match le plus spécifique (Code le plus long) entre celui trouvé dans trackName
    /// et celui trouvé dans trackLanguage ; en cas d'égalité, privilégie trackName.
    /// </summary>
    private static VideoLanguage? PickBestMatch(VideoLanguage? fromName, VideoLanguage? fromLanguage)
    {
        if (fromName == null) return fromLanguage;
        if (fromLanguage == null) return fromName;

        return fromLanguage.Code!.Length > fromName.Code!.Length
            ? fromLanguage
            : fromName;
    }

    /// <summary>
    /// Cas particulier : un match générique "French"/"Français" ne doit pas évincer un acronyme
    /// québécois plus court (VFQ, VOQ, VQ, QC) présent dans l'autre champ (trackName ou
    /// trackLanguage), même si "French"/"Français" l'emporte au tri par longueur de code.
    /// </summary>
    private static VideoLanguage OverrideWithQuebecoisIfAcronymPresent(VideoLanguage match, string? cleanedName, string? cleanedLanguage)
    {
        if (match.Code == null || !GenericFrenchCodes.Contains(match.Code, StringComparer.OrdinalIgnoreCase))
            return match;

        var isQuebecois = HasQuebecoisMarker(cleanedName) || HasQuebecoisMarker(cleanedLanguage);

        return isQuebecois
            ? new VideoLanguage { Code = match.Code, Langue = "Québécois" }
            : match;
    }

    /// <summary>
    /// Acronyme québécois (VFQ, VOQ, VQ, QC) comme mot entier, ou mention indirecte (Canadian,
    /// Québec…) sans marqueur de version de France ou internationale dans le même champ.
    /// </summary>
    private static bool HasQuebecoisMarker(string? value)
    {
        if (value == null)
            return false;

        if (QuebecoisAcronyms.Any(code => IsWholeWordMatch(value, code)))
            return true;

        return QuebecMentions.Any(mention => IsWholeWordMatch(value, mention)) &&
               !FranceVersionMarkers.Any(marker => IsWholeWordMatch(value, marker));
    }

    /// <summary>
    /// Vérifie que <paramref name="code"/> apparaît dans <paramref name="value"/> comme un mot entier,
    /// et non comme sous-chaîne d'un mot plus long (ex: "Aze" ne doit pas matcher dans "GazetteTeam").
    /// </summary>
    private static bool IsWholeWordMatch(string value, string code)
    {
        // Équivaut au motif (?<![A-Za-z0-9])code(?![A-Za-z0-9]) insensible à la casse, sans
        // construire une Regex par code : la fonction est appelée pour chaque entrée des tables
        for (var index = value.IndexOf(code, StringComparison.OrdinalIgnoreCase);
             index >= 0;
             index = value.IndexOf(code, index + 1, StringComparison.OrdinalIgnoreCase))
        {
            var end = index + code.Length;
            if ((index == 0 || !char.IsAsciiLetterOrDigit(value[index - 1])) &&
                (end == value.Length || !char.IsAsciiLetterOrDigit(value[end])))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Repli "VO" : langue originale du film, via <see cref="FindOriginalLanguage"/>. Retourne null
    /// si <paramref name="language"/> ne contient pas "VO" ou si la langue originale est inconnue.
    /// </summary>
    private static string? CheckVersionOriginal(MovieInformation movieInformation, string language, List<string?> audioTracks, out bool isDuplicate)
    {
        isDuplicate = false;

        if (!language.Contains(Vo)) // Pas de code iso existant pour VO
            return null;

        if (string.IsNullOrWhiteSpace(movieInformation.ProductionCountry))
            return null;

        var langue = FindOriginalLanguage(movieInformation);
        if (langue != null)
            isDuplicate = AddIfAbsent(audioTracks, langue);

        return langue;
    }

    /// <summary>
    /// Langue originale du film : code de langue ISO 639-1 d'abord. Sans langue connue du provider,
    /// repli sur le pays de production, jamais lu comme un code de langue ("BE" reste la Belgique).
    /// </summary>
    private static string? FindOriginalLanguage(MovieInformation movieInformation) =>
        string.IsNullOrWhiteSpace(movieInformation.OriginalLanguage)
            ? FindIso3166Language(movieInformation.ProductionCountry)
            : LanguagesByIso6391.FindByCode(movieInformation.OriginalLanguage) ?? FindIso3166Language(movieInformation.OriginalLanguage);

    /// <summary>
    /// Code affiché dans le journal pour la langue originale : le pays quand le provider n'en donne pas.
    /// </summary>
    private static string? OriginalLanguageCode(MovieInformation movieInformation) =>
        string.IsNullOrWhiteSpace(movieInformation.OriginalLanguage)
            ? movieInformation.ProductionCountry
            : movieInformation.OriginalLanguage;

    /// <summary>
    /// Langue d'un code à 2 lettres lu sur une piste (code pays d'abord, puis code de langue ISO
    /// 639-1), ajoutée à <paramref name="audioTracks"/> si elle n'y est pas déjà. Retourne null si
    /// le code est inconnu ; <paramref name="isDuplicate"/> indique que la
    /// langue était déjà présente (rien n'est ajouté, mais la piste est bien résolue).
    /// </summary>
    private static string? CheckIso3166(string? language, List<string?> audioTracks, out bool isDuplicate)
    {
        isDuplicate = false;
        var displayedLanguage = FindIso3166Language(language) ?? LanguagesByIso6391.FindByCode(language);

        if (string.IsNullOrWhiteSpace(displayedLanguage))
            return null;

        isDuplicate = AddIfAbsent(audioTracks, displayedLanguage);
        return displayedLanguage;
    }

    /// <summary>
    /// Langue associée à un code à 2 lettres (pays ISO 3166 ou code ISO 639-1), null si inconnu.
    /// </summary>
    private static string? FindIso3166Language(string? code)
    {
        return LanguagesByIso31661.Iso3166
            .Concat(LanguagesByIso31661.Iso3166NonConformes)
            .FirstOrDefault(i => i.Code != null && i.Code.Equals(code, StringComparison.InvariantCultureIgnoreCase)
        )?.Langue;
    }

    private static readonly List<string> WordAtRemoved =
    [
        "Unrated",
        "International",
        "European",
        "Original",
        "Synchronisé",
        "Stereo",
        "Stéréo",
        "Mono",
        "Surround",
        "Surroud",
        "Sound-track",
        "Dolby",
        "Digital",
        "Master",
        "Theater",
        "Systems",
        "Audio",
        "Canaux",
        "Channels",
        "Synchro",
        "Encoded",
        "Bits",
        "DTS-HD MA",
        "DTS-HD",
        "HDMA",
        "NTSC",
        "VHS",
        "AAC-LC",
        "AAC LC",
        "Atmos",
        "Repack",
        "Plus",
        "Kbps",
        "Kb/s",
        "Khz",
        "AC-3",
        "DVD",
        "AC3",
        "AAC",
        "DTS",
        "EAC3",
        "MP3",
        "DDP",
        "6ch"
    ];
}

public class VideoLanguage
{
    public string? Code;
    public string? Langue;
}
