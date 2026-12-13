namespace MoviesRenamer.Core;

/// <summary>
/// Départage Title et Language/String quand ils désignent deux langues différentes pour une même
/// piste. Remplace l'ancienne règle « le code le plus long gagne », qui dépendait de l'orthographe
/// (« English » battait « French », mais perdait face à « Français »).
/// </summary>
public static class TrackLanguageConflictResolver
{
    // Langue que de nombreux outils d'encodage écrivent par défaut dans le conteneur : quand
    // Language vaut l'anglais et que Title nomme une autre langue, c'est Title qui a été renseigné
    // à la main (ex. Title "French AC3", Language "English").
    private const string DefaultToolLanguage = "Anglais";

    /// <summary>
    /// Famille d'une langue : le Québécois précise le Français sans le contredire.
    /// </summary>
    public static string? Family(string? langue) => langue == "Québécois" ? "Français" : langue;

    /// <summary>
    /// Français et Québécois ne se contredisent pas : le Québécois précise le Français.
    /// </summary>
    public static bool AreSameLanguageFamily(string? first, string? second) => Family(first) == Family(second);

    /// <summary>
    /// Title et Language/String désignent tous deux une langue, de familles différentes.
    /// </summary>
    public static bool AreInConflict(string? titleLanguage, string? languageLanguage) =>
        titleLanguage != null && languageLanguage != null && !AreSameLanguageFamily(titleLanguage, languageLanguage);

    /// <summary>
    /// Retourne le match gagnant quand <paramref name="nameMatch"/> (Title) et
    /// <paramref name="languageMatch"/> (Language/String) désignent deux langues de familles
    /// différentes : Title si Language vaut l'anglais, Language sinon (le code du conteneur a alors
    /// été choisi délibérément, ex. Title "ENG AC3", Language "Japanese").
    /// Retourne null s'il n'y a pas de conflit (un champ sans match, ou même famille de langue).
    /// </summary>
    public static VideoLanguage? ResolveConflict(VideoLanguage? nameMatch, VideoLanguage? languageMatch)
    {
        if (nameMatch == null || languageMatch == null || !AreInConflict(nameMatch.Langue, languageMatch.Langue))
            return null;

        return languageMatch.Langue == DefaultToolLanguage
            ? nameMatch
            : languageMatch;
    }
}
