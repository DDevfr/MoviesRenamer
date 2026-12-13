using System.Globalization;

namespace MoviesRenamer.Core;

/// <summary>Langue dans laquelle l'interface et le journal sont disponibles.</summary>
/// <param name="Code">Code ISO 639-1, suffixe des fichiers de textes (<c>CoreTexts.fr.resx</c>).</param>
/// <param name="DisplayName">Nom de la langue dans cette langue : lisible même si l'interface est dans une autre.</param>
public record InterfaceLanguage(string Code, string DisplayName);

/// <summary>
/// Langues de l'interface. Pour en proposer une nouvelle : l'ajouter à <see cref="All"/> et traduire
/// <c>CoreTexts.resx</c> et <c>UiTexts.resx</c> (<c>LocalizationResourcesTests</c> signale les oublis).
/// </summary>
public static class InterfaceLanguages
{
    /// <summary>Valeur du setting qui suit la langue du système.</summary>
    public const string Auto = "Auto";

    /// <summary>Langue de repli, quand celle du système n'est pas disponible.</summary>
    public static InterfaceLanguage English { get; } = new("en", "English");

    /// <summary>Langues proposées, par ordre alphabétique de leur nom.</summary>
    public static IReadOnlyList<InterfaceLanguage> All { get; } =
    [
        English,
        new("es", "Español"),
        new("fr", "Français")
    ];

    /// <summary>
    /// Retourne la langue du code donné, ou null s'il vaut <see cref="Auto"/>, est vide ou inconnu (fichier de
    /// configuration modifié à la main).
    /// </summary>
    public static InterfaceLanguage? FromCode(string? code) =>
        All.FirstOrDefault(language => string.Equals(language.Code, code?.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Langue à appliquer : celle du setting, sinon celle du système (<c>fr-CA</c> donne le français), sinon
    /// <see cref="English"/>.
    /// </summary>
    public static InterfaceLanguage Resolve(string? setting, CultureInfo systemCulture) =>
        FromCode(setting) ?? FromCode(systemCulture.TwoLetterISOLanguageName) ?? English;
}
