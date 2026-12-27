namespace MoviesRenamer.Core.Interfaces;

/// <summary>Fournisseur de métadonnées de séries, équivalent de <see cref="IMovieApi"/>.</summary>
public interface ISeriesApi
{
    string ProviderName { get; }

    /// <summary>Séries qui correspondent au nom (année 0 si inconnue), liste vide si aucune.</summary>
    Task<IReadOnlyList<SeriesInformation>> SearchSeriesAsync(string name, int year);

    /// <summary>Épisodes d'une saison, liste vide si la série n'a pas cette saison.</summary>
    Task<IReadOnlyList<EpisodeInformation>> GetEpisodesAsync(SeriesInformation series, int season);
}
