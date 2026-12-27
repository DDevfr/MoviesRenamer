using System.Text.RegularExpressions;

namespace MoviesRenamer.Core;

/// <summary>Rend un nom de fichier valide sous Windows comme sous Linux, pour les films et les séries.</summary>
public static class FileNameSanitizer
{
    /// <summary>Remplace les caractères interdits du nom, ajoute l'extension et réduit les espaces multiples.</summary>
    public static string Sanitize(string? name, string? extension)
    {
        // Caractere non gerer par windows dans les noms de fichier : \/:*?"<>|
        var nameNormalizedForWindows = name
            ?.Replace(":", " - ")
            .Replace("?", "")
            .Replace("/", " - ")
            .Replace(@"\", " - ")
            .Replace(@"""", "'")
            .Replace("*", ".")
            .Replace("<", "(")
            .Replace(">", ")")
            .Replace("|", "-");
        var newName = $"{nameNormalizedForWindows}{extension}";

        // Remplacement des doublement ou plus de " " par un seul blanc
        newName = Regex.Replace(newName, @"\s{2,}", " ");
        return newName.Trim();
    }
}
