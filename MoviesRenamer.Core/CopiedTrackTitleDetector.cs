namespace MoviesRenamer.Core;

/// <summary>
/// Repère les Title recopiés d'une piste à l'autre par l'outil d'encodage : un même Title porté
/// par des pistes dont Language/String désigne des langues différentes ne décrit pas la langue de
/// chaque piste (ex. "English AC3 5.1" sur la piste française et sur l'anglaise).
/// </summary>
public static class CopiedTrackTitleDetector
{
    /// <summary>
    /// Positions (dans <paramref name="tracks"/>) des pistes dont le Title doit être ignoré : ce
    /// Title (comparé sans tenir compte de la casse ni des espaces en bordure) est porté par au moins
    /// deux pistes dont les Language/String non vides diffèrent. Une piste sans Language/String garde
    /// son Title, qui est alors sa seule information.
    /// </summary>
    public static IReadOnlySet<int> Find(IReadOnlyList<AudioTrackMetadata> tracks) =>
        tracks
            .Select((track, position) => (track, position))
            .Where(t => !string.IsNullOrWhiteSpace(t.track.Title) && !string.IsNullOrWhiteSpace(t.track.LanguageName))
            .GroupBy(t => t.track.Title!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Select(t => t.track.LanguageName!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
            .SelectMany(g => g.Select(t => t.position))
            .ToHashSet();
}
