namespace MoviesRenamer.Core.Interfaces;

public interface IEpisodeFileNameParser
{
    /// <summary>
    /// Retourne la série, la saison et l'épisode lus dans le nom du fichier, ou <c>null</c> s'il manque l'un d'eux.
    /// </summary>
    EpisodeFile? Parse(string filePath);
}
