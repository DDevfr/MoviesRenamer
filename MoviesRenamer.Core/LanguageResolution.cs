using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

/// <summary>
/// Niveau de confiance de la langue détectée pour une piste audio, du plus fiable (Certaine)
/// au moins fiable (Inconnue). Calqué sur les étapes successives de
/// <see cref="AudioTrackExtractor"/> : plus l'étape qui a trouvé la langue est tardive, plus le
/// niveau est bas.
/// </summary>
public enum LanguageResolutionLevel
{
    Ignoree = -1, // Commentaire, audiodescription ou "und" : piste volontairement écartée
    Inconnue = 0, // Aucune langue trouvée, "?" ajouté
    Deduite = 1,  // Langue originale du film (tag VO ou dernier recours), pas d'info sur la piste
    Faible = 2,   // Code pays ISO 3166 à 2 lettres
    Moyenne = 3,  // Code ISO 639-2 dans un seul champ
    Forte = 4,    // Nom explicite dans un seul champ, ou ISO 639-2 confirmé par les deux champs
    Certaine = 5  // Nom explicite confirmé par les deux champs (Title et Language)
}

/// <summary>
/// Résultat de la résolution de la langue d'une piste audio : la langue retenue, le niveau de
/// confiance et la raison de ce niveau. Affiché dans les logs sous la forme
/// "Français - Certaine ●●●●● (raison)".
/// </summary>
public sealed record LanguageResolution(
    string? Langue,
    LanguageResolutionLevel Level,
    string Reason,
    bool IsContested = false,
    bool IsDuplicate = false)
{
    private const int GaugeLength = 5;

    public string Label => Level switch
    {
        LanguageResolutionLevel.Certaine => CoreTexts.LevelCertain,
        LanguageResolutionLevel.Forte => CoreTexts.LevelStrong,
        LanguageResolutionLevel.Moyenne => CoreTexts.LevelMedium,
        LanguageResolutionLevel.Faible => CoreTexts.LevelWeak,
        LanguageResolutionLevel.Deduite => CoreTexts.LevelDeduced,
        LanguageResolutionLevel.Inconnue => CoreTexts.LevelUnknown,
        _ => CoreTexts.LevelIgnored
    };

    /// <summary>Jauge visuelle sur 5 positions (●●●○○ pour Moyenne).</summary>
    public string Gauge
    {
        get
        {
            var filled = Math.Clamp((int)Level, 0, GaugeLength);
            return new string('●', filled) + new string('○', GaugeLength - filled);
        }
    }

    /// <summary>
    /// Baisse le niveau d'un cran (utilisé quand Title et Language se contredisent), sans
    /// descendre sous <see cref="LanguageResolutionLevel.Deduite"/> : une langue a bien été lue
    /// sur la piste, elle reste plus fiable qu'une simple déduction.
    /// </summary>
    public LanguageResolution Downgrade() =>
        Level > LanguageResolutionLevel.Deduite ? this with { Level = Level - 1 } : this;

    public static LanguageResolution Ignored(string reason) =>
        new(null, LanguageResolutionLevel.Ignoree, reason);

    public static LanguageResolution Unknown() =>
        new("?", LanguageResolutionLevel.Inconnue, CoreTexts.ReasonNoInformation);

    public override string ToString()
    {
        var contested = IsContested ? $" {CoreTexts.AudioContested}" : string.Empty;
        var duplicate = IsDuplicate ? $", {CoreTexts.AudioDuplicate}" : string.Empty;
        return $"{Langue ?? CoreTexts.AudioIgnoredTrack} - {Label} {Gauge}{contested} ({Reason}{duplicate})";
    }
}
