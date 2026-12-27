using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Core;

/// <summary>
/// Lit la série, la saison et l'épisode dans un nom de fichier. Le nom de la série, placé avant le repère d'épisode,
/// passe par le même nettoyage que les titres de films.
/// </summary>
public class EpisodeFileNameParser(IFileNameCleaner fileNameCleaner) : IEpisodeFileNameParser
{
    private static readonly char[] Separators = [' ', '.', '_', '-', '[', '('];

    public EpisodeFile? Parse(string filePath)
    {
        var name = Path.GetFileNameWithoutExtension(filePath);
        var marker = EpisodeMarkerDetector.Detect(name);
        if (marker == null)
            return null;

        var rawSeriesName = name[..marker.Index].Trim(Separators);
        if (rawSeriesName.Length == 0)
            return null;

        // Extension fixe : le nettoyage en attend une, et celle du fichier est reprise plus bas
        var series = fileNameCleaner.Cleanup($"{rawSeriesName}.mkv");
        if (string.IsNullOrWhiteSpace(series.Name))
            return null;

        return new EpisodeFile(
            new FileNameInformation
            {
                OriginalName = filePath,
                OriginalPath = Path.GetDirectoryName(filePath),
                Extension = Path.GetExtension(filePath),
                Name = series.Name,
                Year = series.Year
            },
            marker.Season,
            marker.Episodes);
    }
}
