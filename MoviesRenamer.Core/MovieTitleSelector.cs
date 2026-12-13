using System.Text.RegularExpressions;

namespace MoviesRenamer.Core;

/// <summary>
/// Choisit le titre d'un film TMDB. Faute de titre dans la langue demandée, TMDB renvoie le titre
/// d'origine, qui peut être en chinois, en coréen ou en russe.
/// </summary>
public static class MovieTitleSelector
{
    // Seules les lettres comptent : chiffres et ponctuation sont acceptés (WALL·E, 2001 : …).
    // Les « Spacing Modifier Letters » servent aussi à des titres latins (Hawaiʻi).
    private static readonly Regex NonLatinLetter = new(
        @"[\p{L}-[\p{IsBasicLatin}\p{IsLatin-1Supplement}\p{IsLatinExtended-A}\p{IsLatinExtended-B}\p{IsLatinExtendedAdditional}\p{IsSpacingModifierLetters}]]");

    /// <summary>
    /// Retourne le titre dans la langue demandée, sauf s'il est absent ou contient une lettre non
    /// latine et que le titre anglais, lui, est lisible.
    /// </summary>
    public static string? Select(string? localizedTitle, string? englishTitle) =>
        !IsLatinTitle(localizedTitle) && IsLatinTitle(englishTitle) ? englishTitle : localizedTitle;

    private static bool IsLatinTitle(string? title) =>
        !string.IsNullOrWhiteSpace(title) && !NonLatinLetter.IsMatch(title);
}
