namespace MoviesRenamer.Core;

/// <summary>Trie les fichiers d'une série par saison puis épisode, quel que soit l'ordre de sélection.</summary>
public static class EpisodeFileSorter
{
    /// <summary>Les fichiers sans repère d'épisode sont placés à la fin, par ordre alphabétique.</summary>
    public static IReadOnlyList<string> Sort(IEnumerable<string> filePaths) =>
    [
        .. filePaths
            .Select(path => (Path: path, Name: Path.GetFileNameWithoutExtension(path)))
            .Select(file => (file.Path, file.Name, Marker: EpisodeMarkerDetector.Detect(file.Name)))
            .OrderBy(file => file.Marker == null)
            .ThenBy(file => SeriesPart(file.Name, file.Marker), StringComparer.OrdinalIgnoreCase)
            .ThenBy(file => file.Marker?.Season)
            .ThenBy(file => file.Marker?.Episodes[0])
            .ThenBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
            .Select(file => file.Path)
    ];

    // « Ma.Serie » et « Ma Serie » désignent la même série : la ponctuation ne doit pas séparer les saisons
    private static string SeriesPart(string name, EpisodeMarker? marker) =>
        marker == null ? "" : string.Concat(name[..marker.Index].Where(char.IsLetterOrDigit));
}
