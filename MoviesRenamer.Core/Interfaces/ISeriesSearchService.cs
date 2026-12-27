namespace MoviesRenamer.Core.Interfaces;

public interface ISeriesSearchService
{
    /// <summary>Cherche l'épisode de chaque fichier. Un fichier non reconnu n'arrête pas la recherche des autres.</summary>
    Task<SeriesSearchResult> SearchAsync(IReadOnlyList<string> filePaths);

    /// <summary>Remplace la série d'un groupe par un autre candidat et recalcule les noms.</summary>
    Task SelectSeriesAsync(SeriesSearchResult result, SeriesGroup group, int candidateIndex);

    /// <summary>
    /// Recalcule les nouveaux noms des fichiers ni renommés ni exclus, après un changement de format, un nom saisi à la
    /// main ou une exclusion.
    /// </summary>
    void RebuildNames(SeriesSearchResult result);
}
