namespace MoviesRenamer.Core.Interfaces;

public interface IEpisodeRenamer
{
    /// <summary>
    /// Renomme sur le disque chaque fichier qui a un nouveau nom, et met à jour sa correspondance. Un échec est noté
    /// dans <see cref="EpisodeMatch.Error"/> et n'arrête pas les autres. Retourne le nombre de fichiers renommés.
    /// </summary>
    int Rename(IReadOnlyList<EpisodeMatch> matches);
}
