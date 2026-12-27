using System.Text.RegularExpressions;

namespace MoviesRenamer.Core;

/// <summary>Repère de saison et d'épisode trouvé dans un nom de fichier.</summary>
/// <param name="Index">Position du repère : ce qui précède est le nom de la série.</param>
/// <param name="Season">Numéro de saison (0 pour les épisodes spéciaux).</param>
/// <param name="Episodes">Numéros d'épisode : plusieurs si le fichier en contient plusieurs.</param>
public record EpisodeMarker(int Index, int Season, IReadOnlyList<int> Episodes);

/// <summary>
/// Cherche la saison et l'épisode dans un nom de fichier : « S01E05 », « S01E05E06 », « S01E05-06 », « 1x05 »,
/// « Saison 1 Épisode 5 ».
/// </summary>
public static class EpisodeMarkerDetector
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    // Au-delà, « S01E05-24 » est plus sûrement un titre qui commence par un nombre qu'une suite d'épisodes
    private const int MaxEpisodesInRange = 10;

    private static readonly Regex[] Patterns =
    [
        // S01E05, s01.e05, S01E05E06, S01E05-E06, S01E05-06 (mais pas S01E05-720p)
        new(@"(?<![A-Z0-9])S(?<season>\d{1,2})[ ._-]*E(?<episode>\d{1,3})(?!\d)(?:(?<range>-)E?(?<next>\d{1,3})(?![A-Z0-9])|E(?<next>\d{1,3})(?!\d))*", Options),
        // 1x05 (mais pas 1920x1080)
        new(@"(?<![A-Z0-9])(?<season>\d{1,2})x(?<episode>\d{2,3})(?![A-Z0-9])", Options),
        // Saison 1 Épisode 5, Season 1 - Episode 5, Temporada 1 Episodio 5
        new(@"(?<![A-Z0-9])(?:Saison|Season|Temporada)[ ._-]*(?<season>\d{1,2})[ ._,-]*(?:[EÉ]pisode|Episodio|Ep|E)[ ._-]*(?<episode>\d{1,3})(?!\d)", Options)
    ];

    /// <summary>Retourne le repère trouvé, ou <c>null</c> si le nom n'en contient pas.</summary>
    public static EpisodeMarker? Detect(string fileName)
    {
        var match = Patterns.Select(pattern => pattern.Match(fileName)).FirstOrDefault(match => match.Success);
        if (match == null)
            return null;

        return new EpisodeMarker(match.Index, int.Parse(match.Groups["season"].Value), Episodes(match));
    }

    private static List<int> Episodes(Match match)
    {
        var first = int.Parse(match.Groups["episode"].Value);
        var others = match.Groups["next"].Captures.Select(capture => int.Parse(capture.Value)).ToList();
        if (others.Count == 0)
            return [first];

        if (!match.Groups["range"].Success)
            return [.. others.Prepend(first).Distinct().Order()];

        var last = others[^1];
        return last > first && last - first < MaxEpisodesInRange
            ? [.. Enumerable.Range(first, last - first + 1)]
            : [first];
    }
}
