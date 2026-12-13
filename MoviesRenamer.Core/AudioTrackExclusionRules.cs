using System.Text.RegularExpressions;

namespace MoviesRenamer.Core;

/// <summary>
/// Pistes audio écartées de la détection des langues : commentaires et audiodescription. Ces
/// pistes répètent une langue déjà présente (ou en ajoutent une à tort) et ne doivent pas
/// apparaître dans le nom du fichier.
/// </summary>
public static partial class AudioTrackExclusionRules
{
    // Cherchés comme sous-chaîne, insensible à la casse. "Commentaire" couvre aussi le pluriel,
    // "Description" couvre "Audio Description", "Audio-Description", "AudioDescription",
    // "Audiodescription" et "Vidéodescription" (terme québécois).
    private static readonly List<string> ExcludedTerms =
    [
        "Audiodescritption", // Faute de frappe rencontrée ("Frnech Audiodescritption")
        "Commenatire", // Faute de frappe rencontrée
        "Commentaire",
        "Commentaries",
        "Commentary",
        "Description",
        "Descriptive"
    ];

    // Abréviation de l'audiodescription : "AD" en majuscules comme mot entier ("FR AD", "VFF AD",
    // "VFF-AD") ou "(Ad)" / "[AD]" entre parenthèses ou crochets, quelle que soit la casse. Un "Ad"
    // isolé n'est pas retenu, pour ne pas écarter un nom de release comme "Ad.Exemple.2019.MULTI".
    [GeneratedRegex(@"(?<![A-Za-z0-9])AD(?![A-Za-z0-9])|[(\[](?i:ad)[)\]]", RegexOptions.CultureInvariant)]
    private static partial Regex AudioDescriptionAbbreviation();

    /// <summary>
    /// Indique si la piste est un commentaire ou une audiodescription, d'après ses valeurs
    /// brutes (avant tout nettoyage) de Title et de Language/String.
    /// </summary>
    public static bool IsExcluded(string? title, string? language) =>
        IsExcludedValue(title) || IsExcludedValue(language);

    private static bool IsExcludedValue(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        (ExcludedTerms.Any(term => value.Contains(term, StringComparison.InvariantCultureIgnoreCase)) ||
         AudioDescriptionAbbreviation().IsMatch(value));
}
