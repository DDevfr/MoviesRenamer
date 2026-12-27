using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia.Services;

/// <summary>Assemble la recherche de séries à partir des settings, relus à chaque appel.</summary>
public static class SeriesSearchServiceFactory
{
    public static ISeriesSearchService Create(ILogger logger)
    {
        var settings = SettingsManager.Load(SettingsManager.DefaultPath);
        ISeriesApi seriesApi = settings.MovieApiProvider == "OMDB"
            ? new OmdbSeriesApi(settings.OmdbApiKey, logger)
            : new TmdbSeriesApi(settings.TmdbApiKey, MovieTitleLanguages.FromCode(settings.MovieTitleLanguage), logger);

        return new SeriesSearchService(
            new EpisodeFileNameParser(new FileNameCleaner(logger)),
            seriesApi,
            new BuildEpisodeFileName(SeriesFileFormat.OrDefault(settings.DefaultSeriesFileFormat)),
            logger);
    }
}
