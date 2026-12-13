using TMDbLib.Objects.Search;

namespace MoviesRenamer.Core;

/// <summary>
/// Cherche, parmi des résultats TMDB, le film qui porte exactement le titre et l'année du fichier.
/// </summary>
public static class MovieMatchFinder
{
    /// <summary>Retourne le premier film au même titre (casse ignorée) et à la même année, sinon <c>null</c>.</summary>
    public static SearchMovie? FindExactMatch(FileNameInformation fileNameInfo, IEnumerable<SearchMovie> results) =>
        results.FirstOrDefault(movie =>
            string.Equals(fileNameInfo.Name, movie.Title, StringComparison.InvariantCultureIgnoreCase)
            && fileNameInfo.Year == movie.ReleaseDate?.Year);
}
