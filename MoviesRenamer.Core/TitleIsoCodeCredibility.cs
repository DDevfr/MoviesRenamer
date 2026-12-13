using System.Text.RegularExpressions;

namespace MoviesRenamer.Core;

/// <summary>
/// Dit si un code ISO 639-2 trouvé dans un Title désigne vraiment une langue. Beaucoup de ces codes
/// sont aussi des mots courants ("Cat", "Mon", "Fin", "Vie") : dans "Cat Story 1982", "Cat" n'est
/// pas le catalan. Le code est crédible s'il est écrit en majuscules ou si c'est le seul mot du champ.
/// </summary>
public static partial class TitleIsoCodeCredibility
{
    [GeneratedRegex(@"(?<![\p{L}\p{N}])\p{L}{2,}(?![\p{L}\p{N}])")]
    private static partial Regex AlphabeticWord();

    public static bool IsCredible(string code, string cleanedTitle)
    {
        if (Regex.IsMatch(cleanedTitle, $"(?<![A-Za-z0-9]){Regex.Escape(code.ToUpperInvariant())}(?![A-Za-z0-9])"))
            return true;

        var rest = Regex.Replace(cleanedTitle, $"(?<![A-Za-z0-9]){Regex.Escape(code)}(?![A-Za-z0-9])", " ", RegexOptions.IgnoreCase);
        return !AlphabeticWord().IsMatch(rest);
    }
}
