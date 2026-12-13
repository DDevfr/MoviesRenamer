namespace MoviesRenamer.Core;

/// <summary>
/// Repère, à l'échelle d'un fichier, les pistes dont le champ Language/String n'est pas fiable et
/// doit céder la place au Title. Il travaille sur la langue désignée par chaque champ (et non sur
/// le texte brut) pour chaque piste, dans l'ordre des pistes.
/// </summary>
public static class UnreliableTrackLanguageDetector
{
    /// <summary>
    /// Index des pistes dont Language/String doit être ignoré :
    /// <list type="bullet">
    /// <item><b>Language recopié</b> : la même langue figure dans Language/String de plusieurs
    /// pistes dont les Title désignent des langues de familles différentes (ex. "French AC3"
    /// et "English AC3", toutes deux en Language "French"). Seules les pistes où Title et Language
    /// se contredisent sont retenues.</item>
    /// <item><b>Étiquettes croisées</b> : les pistes en conflit échangent leurs langues (ex.
    /// Title "FR VFi" / Language "English", puis Title "ENG VO" / Language "French").</item>
    /// </list>
    /// </summary>
    /// <param name="tracks">Pour chaque piste : langue trouvée dans Title et dans Language/String
    /// (null si le champ ne désigne aucune langue).</param>
    public static IReadOnlySet<int> Find(IReadOnlyList<(string? TitleLanguage, string? LanguageLanguage)> tracks)
    {
        var indexed = tracks
            .Select((track, index) => (track.TitleLanguage, track.LanguageLanguage, Index: index,
                IsConflict: TrackLanguageConflictResolver.AreInConflict(track.TitleLanguage, track.LanguageLanguage)))
            .Where(t => t is { TitleLanguage: not null, LanguageLanguage: not null })
            .ToList();

        var conflicts = indexed.Where(t => t.IsConflict).ToList();

        var result = new HashSet<int>();

        // Language recopié : une même valeur de Language, des Title de familles différentes
        foreach (var group in indexed.GroupBy(t => t.LanguageLanguage))
        {
            if (group.Select(t => Family(t.TitleLanguage)).Distinct().Count() > 1)
                result.UnionWith(group.Where(t => t.IsConflict).Select(t => t.Index));
        }

        // Étiquettes croisées : les langues des Title et des Language en conflit sont les mêmes
        if (conflicts.Count >= 2 &&
            conflicts.Select(c => Family(c.TitleLanguage)).ToHashSet().SetEquals(conflicts.Select(c => Family(c.LanguageLanguage))))
        {
            result.UnionWith(conflicts.Select(c => c.Index));
        }

        return result;
    }

    private static string? Family(string? langue) => TrackLanguageConflictResolver.Family(langue);
}
