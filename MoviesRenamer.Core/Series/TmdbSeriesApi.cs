using System.Globalization;
using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;
using TMDbLib.Client;
using TMDbLib.Objects.Search;

namespace MoviesRenamer.Core;

public class TmdbSeriesApi(string apiKey, MovieTitleLanguage titleLanguage, ILogger? logger = null) : ISeriesApi
{
    private const int MaxCandidates = 10;

    // Créé à la première recherche : la clé peut manquer au lancement
    private readonly Lazy<TMDbClient> _client = new(() => new TMDbClient(apiKey) { DefaultLanguage = titleLanguage.Code });

    public string ProviderName => "TMDB";

    public async Task<IReadOnlyList<SeriesInformation>> SearchSeriesAsync(string name, int year)
    {
        ApiKeyGuard.EnsureConfigured(apiKey, "TMDB");
        logger?.Log($"[TMDB] {string.Format(CoreTexts.TitleLanguageUsed, titleLanguage.DisplayName, titleLanguage.Code)}");

        var results = await SearchAsync(name, year, titleLanguage);
        if (results.Count == 0 && year != 0)
        {
            year = 0;
            results = await SearchAsync(name, year, titleLanguage);
        }

        logger?.Log($"[TMDB] {string.Format(CoreTexts.ResultsFound, results.Count)}");
        if (results.Count == 0)
            return [];

        // Titres anglais : ils remplacent un titre non latin et font reconnaître un fichier nommé en anglais
        var englishResults = titleLanguage == MovieTitleLanguages.English
            ? results
            : await SearchAsync(name, year, MovieTitleLanguages.English);
        var englishTitles = englishResults.DistinctBy(series => series.Id).ToDictionary(series => series.Id, series => series.Name);

        return [.. results.Take(MaxCandidates).Select(series => ToSeriesInformation(series, englishTitles.GetValueOrDefault(series.Id)))];
    }

    public async Task<IReadOnlyList<EpisodeInformation>> GetEpisodesAsync(SeriesInformation series, int season)
    {
        var result = await _client.Value.GetTvSeasonAsync(int.Parse(series.Id, CultureInfo.InvariantCulture), season,
            language: titleLanguage.Code);
        return [.. (result?.Episodes ?? []).Select(episode => new EpisodeInformation(episode.EpisodeNumber, episode.Name))];
    }

    private async Task<List<SearchTv>> SearchAsync(string name, int year, MovieTitleLanguage language)
    {
        var results = await _client.Value.SearchTvShowAsync(name, language: language.Code, firstAirDateYear: year);
        return results?.Results ?? [];
    }

    private static SeriesInformation ToSeriesInformation(SearchTv series, string? englishTitle) => new()
    {
        Id = series.Id.ToString(CultureInfo.InvariantCulture),
        Title = MovieTitleSelector.Select(series.Name, englishTitle),
        OtherTitles = [englishTitle, series.OriginalName],
        Year = series.FirstAirDate?.Year ?? 0,
        // Sans aucun vote, TMDB indique 0
        Rating = series.VoteCount == 0 ? null : (decimal)series.VoteAverage
    };
}
