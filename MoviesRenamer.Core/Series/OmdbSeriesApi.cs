using System.Globalization;
using MovieCollection.OpenMovieDatabase;
using MovieCollection.OpenMovieDatabase.Enums;
using MovieCollection.OpenMovieDatabase.Models;
using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

public class OmdbSeriesApi(string apiKey, ILogger? logger = null) : ISeriesApi
{
    private const int MaxCandidates = 10;

    private static readonly HttpClient HttpClient = new();

    // Créé à la première recherche : son constructeur refuse une clé vide
    private readonly Lazy<OpenMovieDatabaseService> _service =
        new(() => new OpenMovieDatabaseService(HttpClient, new OpenMovieDatabaseOptions { ApiKey = apiKey }));

    public string ProviderName => "IMDB via OMDB";

    public async Task<IReadOnlyList<SeriesInformation>> SearchSeriesAsync(string name, int year)
    {
        ApiKeyGuard.EnsureConfigured(apiKey, "OMDb");

        var items = await SearchAsync(name, year);
        if (items.Count == 0 && year != 0)
            items = await SearchAsync(name, 0);

        logger?.Log($"[OMDB] {string.Format(CoreTexts.ResultsFound, items.Count)}");

        // La note ne figure que dans la fiche de chaque série
        var details = await Task.WhenAll(items.Take(MaxCandidates)
            .Select(item => _service.Value.SearchMovieByImdbIdAsync(item.ImdbId)));
        return [.. details.Where(series => series is { IsSuccess: true }).Select(ToSeriesInformation)];
    }

    public async Task<IReadOnlyList<EpisodeInformation>> GetEpisodesAsync(SeriesInformation series, int season)
    {
        var result = await _service.Value.SearchSeasonAsync(series.Id, season);
        if (result is not { IsSuccess: true })
            return [];

        return
        [
            .. from episode in result.Episodes ?? []
               let number = ParseNumber(episode.EpisodeNumber)
               where number != null
               select new EpisodeInformation(number.Value, episode.Title)
        ];
    }

    private async Task<List<SearchItem>> SearchAsync(string name, int year)
    {
        var result = await _service.Value.SearchMoviesAsync(new NewMoviesSearch
        {
            Query = name,
            Year = year == 0 ? null : year.ToString(CultureInfo.InvariantCulture),
            SearchType = SearchType.Series
        });
        return result is { IsSuccess: true } ? [.. result.Items] : [];
    }

    private static SeriesInformation ToSeriesInformation(Movie series) => new()
    {
        Id = series.ImdbId,
        Title = series.Title,
        // « 2008–2013 » : seule la première année compte
        Year = ParseNumber(series.Year?.Length >= 4 ? series.Year[..4] : series.Year) ?? 0,
        // « N/A » si la série n'a pas de note
        Rating = decimal.TryParse(series.ImdbRating, NumberStyles.Number, CultureInfo.InvariantCulture, out var rating) ? rating : null
    };

    private static int? ParseNumber(string? text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
}
