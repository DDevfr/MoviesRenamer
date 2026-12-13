using System.Text.RegularExpressions;

namespace MoviesRenamer.Core;

/// <summary>
/// Choisit, pour un réalisateur ou un acteur, entre le nom TMDB demandé dans la langue des titres et
/// celui demandé en anglais. Faute de nom dans la langue des titres, TMDB renvoie le nom d'origine : il
/// peut être dans un autre alphabet (張震), ou dans l'ordre nom puis prénom (Enyedi Ildikó, noms hongrois).
/// </summary>
public static class PersonNameSelector
{
    /// <summary>
    /// Retourne le nom dans la langue des titres, sauf dans deux cas où le nom anglais est préféré :
    /// le premier n'est pas en alphabet latin, ou il n'est que le nom d'origine et l'anglais a les
    /// mêmes mots dans un autre ordre. Ce second cas ne s'applique pas à un film dont la langue
    /// originale est la langue des titres.
    /// </summary>
    /// <param name="localizedName">Champ <c>name</c> de la réponse TMDB dans la langue des titres.</param>
    /// <param name="englishName">Champ <c>name</c> de la même personne dans la réponse en anglais.</param>
    /// <param name="originalName">Champ <c>original_name</c> de la personne.</param>
    /// <param name="movieOriginalLanguage">Langue originale du film (code ISO 639-1 de TMDB).</param>
    /// <param name="titleLanguage">Langue des titres choisie dans Settings (code ISO 639-1).</param>
    public static string? Select(string? localizedName, string? englishName, string? originalName,
        string? movieOriginalLanguage, string titleLanguage)
    {
        if (string.IsNullOrEmpty(englishName)) return localizedName;
        if (!IsLatinName(localizedName)) return englishName;
        if (string.Equals(movieOriginalLanguage, titleLanguage, StringComparison.OrdinalIgnoreCase)) return localizedName;

        // Un nom différent du nom d'origine a été saisi exprès (ex. Sun-kyun Lee en français) : on le garde
        var isUntranslated = string.Equals(localizedName, originalName, StringComparison.Ordinal);

        return isUntranslated && HasSameWordsInAnotherOrder(localizedName!, englishName) ? englishName : localizedName;
    }

    // Les accents comptent : « Faime Jurno » n'est pas « Faime Jürno » dans un autre ordre, et le
    // préférer ferait perdre le tréma.
    private static bool HasSameWordsInAnotherOrder(string first, string second)
    {
        var firstWords = SplitWords(first);
        var secondWords = SplitWords(second);

        return !firstWords.SequenceEqual(secondWords, StringComparer.OrdinalIgnoreCase)
               && firstWords.Order(StringComparer.OrdinalIgnoreCase)
                   .SequenceEqual(secondWords.Order(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
    }

    private static string[] SplitWords(string name) =>
        name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    private static bool IsLatinName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;

        // Accepte : lettres latines (a-z, A-Z), accents (é, è, ê, ë, à, â, ä, á, ã, ù, û, ü, ú, ô, ö, õ, ó, ò, î, ï, í, ì, ç, ñ, œ, æ), tirets, apostrophes, espaces
        return Regex.IsMatch(name, @"^[a-zA-Z\s\-'.áàâäãäæçéèêëíìîïñóòôöõœúùûüýÿ]+$");
    }
}
