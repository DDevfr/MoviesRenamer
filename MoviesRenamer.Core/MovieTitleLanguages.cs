using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

/// <summary>Langue proposée dans Settings pour les titres de films.</summary>
/// <param name="Code">Code ISO 639-1, transmis tel quel à TMDB.</param>
public record MovieTitleLanguage(string Code)
{
    /// <summary>Nom affiché dans la liste déroulante et le journal, dans la langue de l'interface.</summary>
    public string DisplayName => Code switch
    {
        "fr" => CoreTexts.LanguageFrench,
        "en" => CoreTexts.LanguageEnglish,
        "es" => CoreTexts.LanguageSpanish,
        "it" => CoreTexts.LanguageItalian,
        "de" => CoreTexts.LanguageGerman,
        _ => Code
    };
}

/// <summary>
/// Langues dans lesquelles TMDB peut fournir le titre, les genres et les noms. Pour en proposer une
/// nouvelle, il suffit de l'ajouter à <see cref="All"/> et à <see cref="MovieTitleLanguage.DisplayName"/>, à
/// condition qu'elle s'écrive en alphabet latin : <see cref="MovieTitleSelector"/> et
/// <see cref="PersonNameSelector"/> remplacent les autres par l'anglais.
/// </summary>
public static class MovieTitleLanguages
{
    public static MovieTitleLanguage Default { get; } = new("fr");

    /// <summary>Langue de repli quand TMDB n'a pas de titre ou de nom lisible dans la langue choisie.</summary>
    public static MovieTitleLanguage English { get; } = new("en");

    /// <summary>
    /// Langues proposées. L'ordre est celui dans lequel <see cref="TmdbApi"/> cherche un film dont le titre
    /// n'est pas dans la langue choisie ; Settings les affiche par ordre alphabétique.
    /// </summary>
    public static IReadOnlyList<MovieTitleLanguage> All { get; } =
    [
        Default,
        English,
        new("es"),
        new("it"),
        new("de")
    ];

    /// <summary>
    /// Retourne la langue du code donné, ou <see cref="Default"/> s'il est vide ou inconnu (fichier de
    /// configuration modifié à la main).
    /// </summary>
    public static MovieTitleLanguage FromCode(string? code) =>
        All.FirstOrDefault(language => string.Equals(language.Code, code?.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? Default;
}
