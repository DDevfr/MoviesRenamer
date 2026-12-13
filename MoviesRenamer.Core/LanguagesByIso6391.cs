namespace MoviesRenamer.Core;

/// <summary>
/// Codes de langue ISO 639-1, tels que TMDB les fournit pour la langue originale d'un film
/// ("cn" est le code TMDB du cantonais). Table distincte de <see cref="LanguagesByIso31661"/> :
/// "ar" y désigne l'arabe, alors qu'en code pays AR désigne l'Argentine.
/// </summary>
public static class LanguagesByIso6391
{
    public static readonly List<VideoLanguage> Iso6391 =
    [
        new() { Code = "af", Langue = "Afrikaans" },
        new() { Code = "am", Langue = "Amharique" },
        new() { Code = "ar", Langue = "Arabe" },
        new() { Code = "az", Langue = "Azéri" },
        new() { Code = "be", Langue = "Biélorusse" },
        new() { Code = "bg", Langue = "Bulgare" },
        new() { Code = "bn", Langue = "Bangali" },
        new() { Code = "bo", Langue = "Tibétain" },
        new() { Code = "bs", Langue = "Bosniaque" },
        new() { Code = "ca", Langue = "Catalan" },
        new() { Code = "cn", Langue = "Chinois" },
        new() { Code = "cs", Langue = "Tchèque" },
        new() { Code = "cy", Langue = "Gallois" },
        new() { Code = "da", Langue = "Danois" },
        new() { Code = "de", Langue = "Allemand" },
        new() { Code = "dz", Langue = "Dzongkha" },
        new() { Code = "el", Langue = "Grec" },
        new() { Code = "en", Langue = "Anglais" },
        new() { Code = "es", Langue = "Espagnol" },
        new() { Code = "et", Langue = "Estonien" },
        new() { Code = "eu", Langue = "Basque" },
        new() { Code = "fa", Langue = "Persan" },
        new() { Code = "fi", Langue = "Finnois" },
        new() { Code = "fj", Langue = "Fidjien" },
        new() { Code = "fr", Langue = "Français" },
        new() { Code = "gl", Langue = "Galicien" },
        new() { Code = "gu", Langue = "Goudjrati" },
        new() { Code = "he", Langue = "Hébreu" },
        new() { Code = "hi", Langue = "Hindi" },
        new() { Code = "hr", Langue = "Croate" },
        new() { Code = "hu", Langue = "Hongrois" },
        new() { Code = "hy", Langue = "Arménien" },
        new() { Code = "id", Langue = "Indonésien" },
        new() { Code = "is", Langue = "Islandais" },
        new() { Code = "it", Langue = "Italien" },
        new() { Code = "ja", Langue = "Japonais" },
        new() { Code = "ka", Langue = "Géorgien" },
        new() { Code = "kk", Langue = "Kazakh" },
        new() { Code = "km", Langue = "Khmer" },
        new() { Code = "kn", Langue = "Kannada" },
        new() { Code = "ko", Langue = "Coréen" },
        new() { Code = "ku", Langue = "Kurde" },
        new() { Code = "lo", Langue = "Lao" },
        new() { Code = "lt", Langue = "Lituanien" },
        new() { Code = "lv", Langue = "Letton" },
        new() { Code = "mk", Langue = "Macédonien" },
        new() { Code = "ml", Langue = "Malayalam" },
        new() { Code = "mn", Langue = "Mongol" },
        new() { Code = "mr", Langue = "Marathi" },
        new() { Code = "ms", Langue = "Malais" },
        new() { Code = "mt", Langue = "Maltais" },
        new() { Code = "my", Langue = "Birman" },
        new() { Code = "nb", Langue = "Norvégien" },
        new() { Code = "ne", Langue = "Népalais" },
        new() { Code = "nl", Langue = "Néerlandais" },
        new() { Code = "nn", Langue = "Norvégien" },
        new() { Code = "no", Langue = "Norvégien" },
        new() { Code = "os", Langue = "Ossète" },
        new() { Code = "pa", Langue = "Pendjabi" },
        new() { Code = "pl", Langue = "Polonais" },
        new() { Code = "ps", Langue = "Pachto" },
        new() { Code = "pt", Langue = "Portugais" },
        new() { Code = "ro", Langue = "Roumain" },
        new() { Code = "ru", Langue = "Russe" },
        new() { Code = "sd", Langue = "Sindhi" },
        new() { Code = "se", Langue = "Same du Nord" },
        new() { Code = "sh", Langue = "Serbo-croate" },
        new() { Code = "si", Langue = "Cingalais" },
        new() { Code = "sk", Langue = "Slovaque" },
        new() { Code = "sl", Langue = "Slovene" },
        new() { Code = "sq", Langue = "Albanais" },
        new() { Code = "sr", Langue = "Serbe" },
        new() { Code = "sv", Langue = "Suédois" },
        new() { Code = "sw", Langue = "Swahili" },
        new() { Code = "ta", Langue = "Tamoul" },
        new() { Code = "te", Langue = "Télougou" },
        new() { Code = "th", Langue = "Thai" },
        new() { Code = "tl", Langue = "Tagalog" },
        new() { Code = "tn", Langue = "Tswana" },
        new() { Code = "tr", Langue = "Turc" },
        new() { Code = "uk", Langue = "Ukrainien" },
        new() { Code = "ur", Langue = "Ourdou" },
        new() { Code = "uz", Langue = "Ouzbek" },
        new() { Code = "vi", Langue = "Vietnamien" },
        new() { Code = "wo", Langue = "Wolof" },
        new() { Code = "yi", Langue = "Yiddish" },
        new() { Code = "zh", Langue = "Chinois" },
        new() { Code = "zu", Langue = "Zoulou" },
    ];

    /// <summary>Langue d'un code ISO 639-1, par égalité insensible à la casse. Null si inconnu.</summary>
    public static string? FindByCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        var trimmed = code.Trim();
        return Iso6391.FirstOrDefault(language => string.Equals(language.Code, trimmed, StringComparison.OrdinalIgnoreCase))?.Langue;
    }
}
