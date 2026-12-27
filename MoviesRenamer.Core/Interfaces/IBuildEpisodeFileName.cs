namespace MoviesRenamer.Core.Interfaces;

public interface IBuildEpisodeFileName
{
    /// <summary>Construit le nom, sans extension, d'un fichier qui contient un ou plusieurs épisodes.</summary>
    string Build(SeriesInformation series, int season, IReadOnlyList<EpisodeInformation> episodes);
}
