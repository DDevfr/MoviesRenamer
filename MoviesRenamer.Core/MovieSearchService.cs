using System.Diagnostics;
using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

public class MovieSearchCandidates
{
    public List<MovieInformation> Candidates { get; init; } = [];
    public int BestMatchIndex { get; init; }
    public bool IsExactMatch { get; init; }
}

public class MovieSearchResult
{
    public FileNameInformation FileNameInfo { get; init; } = null!;
    public List<MovieInformation> Candidates { get; init; } = [];
    public int SelectedIndex { get; set; }
    public bool IsExactMatch { get; init; }
    public MovieInformation MovieInfo { get; set; } = null!;
    public string? NewFileName { get; set; } = string.Empty;
}

public interface IMovieSearchService
{
    Task<MovieSearchResult> SearchAsync(string filePath);
    MovieSearchResult SelectCandidate(MovieSearchResult current, int candidateIndex);
}

public class MovieSearchService(
    IFileNameCleaner fileNameCleaner,
    IMovieApi movieApi,
    IBuildFileName buildFileName,
    ILogger? logger = null) : IMovieSearchService
{
    public async Task<MovieSearchResult> SearchAsync(string filePath)
    {
        var fileNameInfo = fileNameCleaner.Cleanup(filePath);

        logger?.Log($"[API] {string.Format(CoreTexts.SearchName, fileNameInfo.Name)}");
        logger?.Log($"[API] {string.Format(CoreTexts.SearchYear, fileNameInfo.Year == 0 ? string.Empty : fileNameInfo.Year)}");
        var sw = Stopwatch.StartNew();
        var searchCandidates = await Task.Run(() => movieApi.SearchMovies(fileNameInfo));
        sw.Stop();
        logger?.Log($"[API] {string.Format(CoreTexts.ElapsedTime, $"{sw.Elapsed.Hours}h {sw.Elapsed.Minutes}m {sw.Elapsed.Seconds}s {sw.Elapsed.Milliseconds}ms")}");

        if (searchCandidates.Candidates.Count == 0)
            throw new InvalidOperationException(string.Format(CoreTexts.NoMovieFound, movieApi.ProviderName));

        var movieInfo = searchCandidates.Candidates[searchCandidates.BestMatchIndex];

        // Une seule ouverture du fichier pour les trois extracteurs : c'est le Open() natif qui
        // coûte plusieurs secondes sur un gros fichier, les Get() qui suivent sont négligeables.
        var (videoScale, audioTracks, videoCodec) = await Task.Run(() =>
        {
            using var session = new MediaInfoSession(filePath, logger);

            return (
                new VideoResolutionExtractor(filePath, logger).Extract(session),
                new AudioTrackExtractor(filePath, logger).Extract(movieInfo, session),
                new VideoCodecExtractor(filePath, logger).Extract(session));
        });

        movieInfo.VideoHeight = videoScale.Height;
        movieInfo.VideoWidth = videoScale.Width;
        movieInfo.AudioTracks = audioTracks;
        movieInfo.VideoCodec = videoCodec;

        var newFileName = buildFileName.Build(movieInfo);
        logger?.Log($"[BUILD] ✓ {string.Format(CoreTexts.NewNameProposed, newFileName)}");

        return new MovieSearchResult
        {
            FileNameInfo = fileNameInfo,
            Candidates = searchCandidates.Candidates,
            SelectedIndex = searchCandidates.BestMatchIndex,
            IsExactMatch = searchCandidates.IsExactMatch,
            MovieInfo = movieInfo,
            NewFileName = newFileName
        };
    }

    public MovieSearchResult SelectCandidate(MovieSearchResult current, int candidateIndex)
    {
        var newMovieInfo = current.Candidates[candidateIndex];

        newMovieInfo.VideoHeight = current.MovieInfo.VideoHeight;
        newMovieInfo.VideoWidth = current.MovieInfo.VideoWidth;
        newMovieInfo.VideoCodec = current.MovieInfo.VideoCodec;
        newMovieInfo.AudioTracks = current.MovieInfo.AudioTracks;

        current.SelectedIndex = candidateIndex;
        current.MovieInfo = newMovieInfo;
        current.NewFileName = buildFileName.Build(newMovieInfo);
        logger?.Log($"[BUILD] ✓ {string.Format(CoreTexts.NewNameProposedAfterChange, current.NewFileName)}");

        return current;
    }
}
