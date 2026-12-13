using MovieCollection.OpenMovieDatabase;
using MovieCollection.OpenMovieDatabase.Models;
using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

public class OmdbApi(string apiKey, ILogger? logger = null) : IMovieApi
{
    public string ProviderName => "IMDB via OMDB";

    private static readonly HttpClient HttpClient = new();

    // Créé à la première recherche : son constructeur refuse une clé vide, ce qui empêchait
    // l'application de démarrer (MainViewModel instancie le provider au lancement)
    private readonly Lazy<OpenMovieDatabaseService> _service =
        new(() => new OpenMovieDatabaseService(HttpClient, new OpenMovieDatabaseOptions { ApiKey = apiKey }));

    private static readonly Dictionary<string, string> CountryMap = new()
    {
        ["United States"] = "US", ["France"] = "FR", ["United Kingdom"] = "GB",
        ["Germany"] = "DE", ["Italy"] = "IT", ["Spain"] = "ES", ["Japan"] = "JP",
        ["China"] = "CN", ["South Korea"] = "KR", ["Canada"] = "CA",
        ["Australia"] = "AU", ["Brazil"] = "BR", ["Mexico"] = "MX",
        ["India"] = "IN", ["Russia"] = "RU", ["Belgium"] = "BE",
        ["Switzerland"] = "CH", ["Netherlands"] = "NL", ["Sweden"] = "SE",
        ["Denmark"] = "DK", ["Norway"] = "NO", ["Poland"] = "PL",
        ["Argentina"] = "AR", ["Portugal"] = "PT", ["Austria"] = "AT",
    };

    private static readonly Dictionary<string, string> LanguageMap = new()
    {
        ["English"] = "EN", ["French"] = "FR", ["German"] = "DE",
        ["Italian"] = "IT", ["Spanish"] = "ES", ["Japanese"] = "JA",
        ["Mandarin"] = "ZH", ["Chinese"] = "ZH", ["Korean"] = "KO",
        ["Portuguese"] = "PT", ["Russian"] = "RU", ["Arabic"] = "AR",
        ["Dutch"] = "NL", ["Swedish"] = "SV", ["Danish"] = "DA",
        ["Norwegian"] = "NO", ["Polish"] = "PL", ["Hindi"] = "HI",
        ["Turkish"] = "TR", ["Hebrew"] = "HE",
    };

    private static readonly Dictionary<string, string> GenreMapInFrench = new()
    {
        ["Action"] = "Action", ["Adventure"] = "Aventure", ["Animation"] = "Animation",
        ["Biography"] = "Biographie", ["Comedy"] = "Comédie", ["Crime"] = "Crime",
        ["Documentary"] = "Documentaire", ["Drama"] = "Drame", ["Family"] = "Familial",
        ["Fantasy"] = "Fantastique", ["Film-Noir"] = "Film noir", ["History"] = "Histoire",
        ["Horror"] = "Horreur", ["Music"] = "Musique", ["Musical"] = "Comédie musicale",
        ["Mystery"] = "Mystère", ["News"] = "Actualités", ["Romance"] = "Romance",
        ["Sci-Fi"] = "Science-Fiction", ["Short"] = "Court métrage", ["Sport"] = "Sport",
        ["Thriller"] = "Thriller", ["War"] = "Guerre", ["Western"] = "Western",
        ["Adult"] = "Adulte", ["Game-Show"] = "Jeu télévisé", ["Reality-TV"] = "Télé-réalité",
        ["Talk-Show"] = "Talk-show",
    };

    private const int MaxCandidatesWithDetails = 10;

    public MovieSearchCandidates SearchMovies(FileNameInformation fileNameInfo)
    {
        ApiKeyGuard.EnsureConfigured(apiKey, "OMDb");

        logger?.Log($"[OMDB] {string.Format(CoreTexts.SearchName, fileNameInfo.Name)}");
        logger?.Log($"[OMDB] {string.Format(CoreTexts.SearchYear, fileNameInfo.Year == 0 ? string.Empty : fileNameInfo.Year)}");

        var searchItems = SearchListAsync(fileNameInfo.Name ?? string.Empty, fileNameInfo.Year == 0
            ? null
            : fileNameInfo.Year.ToString()).GetAwaiter().GetResult();

        if (searchItems.Count == 0)
        {
            logger?.Log($"[OMDB] ✗ {CoreTexts.NoResult}");
            return new MovieSearchCandidates();
        }

        logger?.Log($"[OMDB] ✓ {string.Format(CoreTexts.ResultsFound, searchItems.Count)}");

        var (bestIndex, isExactMatch) = SearchInResult(fileNameInfo, searchItems);

        var candidateItems = searchItems.Take(MaxCandidatesWithDetails).ToList();
        if (searchItems.Count > MaxCandidatesWithDetails)
            logger?.Log($"[OMDB] {string.Format(CoreTexts.ResultsNotShown, searchItems.Count - MaxCandidatesWithDetails)}");

        if (bestIndex >= candidateItems.Count)
        {
            candidateItems[^1] = searchItems[bestIndex];
            bestIndex = candidateItems.Count - 1;
        }

        var candidates = Task.WhenAll(candidateItems.Select(GetMovieDetailsAsync)).GetAwaiter().GetResult()
            .Where(m => m != null)
            .Cast<MovieInformation>()
            .ToList();

        return new MovieSearchCandidates
        {
            Candidates = candidates,
            BestMatchIndex = Math.Min(bestIndex, Math.Max(candidates.Count - 1, 0)),
            IsExactMatch = isExactMatch
        };
    }

    private async Task<List<SearchItem>> SearchListAsync(string title, string? year)
    {
        var request = new NewMoviesSearch
        {
            Query = title,
            Year = year,
            SearchType = MovieCollection.OpenMovieDatabase.Enums.SearchType.Movie,
        };

        var result = await _service.Value.SearchMoviesAsync(request);
        if (result is { IsSuccess: true })
            return [.. result.Items];

        // Retry sans l'année
        if (year == null) return [];

        request.Year = null;
        result = await _service.Value.SearchMoviesAsync(request);

        if (result is not { IsSuccess: true }) return [];

        logger?.Log($"[OMDB] {CoreTexts.FoundWithoutYear}");
        return [.. result.Items];
    }

    private async Task<MovieInformation?> GetMovieDetailsAsync(SearchItem item)
    {
        var movie = await _service.Value.SearchMovieByImdbIdAsync(item.ImdbId);
        return movie is { IsSuccess: true } ? MapToMovieInformation(movie) : null;
    }

    private static (int Index, bool IsExactMatch) SearchInResult(FileNameInformation fileNameInfo, IReadOnlyList<SearchItem> results)
    {
        for (var i = 0; i < results.Count; i++)
        {
            _ = int.TryParse(results[i].Year?.Length >= 4 ? results[i].Year![..4] : results[i].Year, out var itemYear);
            if (string.Compare(fileNameInfo.Name, results[i].Title, StringComparison.InvariantCultureIgnoreCase) != 0 ||
                fileNameInfo.Year != itemYear)
                continue;
            return (i, true);
        }

        return (0, false);
    }

    private MovieInformation MapToMovieInformation(Movie movie)
    {
        _ = int.TryParse(movie.Year?.Length >= 4 
            ? movie.Year[..4] 
            : movie.Year, out var year);

        return new MovieInformation
        {
            Title = movie.Title,
            OriginalTitle = movie.Title,
            Year = year,
            Genres = MapGenres(movie.Genre),
            Directors = SplitListNullable(movie.Director),
            Actors = SplitListNullable(movie.Actors),
            Rating = movie.ImdbRating,
            ProductionCountry = MapCountry(movie.Country),
            OriginalLanguage = MapLanguage(movie.Language),
        };
    }

    private static List<string?>? SplitListNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value) 
            ? null 
            : [.. value.Split(", ").Cast<string?>()];
    }

    private static List<string>? SplitList(string? value)
    {
        return string.IsNullOrWhiteSpace(value) 
            ? null 
            : [.. value.Split(", ")];
    }

    private static List<string>? MapGenres(string? genres)
    {
        var list = SplitList(genres);
        return list?.Select(g => GenreMapInFrench.GetValueOrDefault(g.Trim(), g.Trim())).ToList();
    }

    private static string? MapCountry(string? country)
    {
        if (string.IsNullOrWhiteSpace(country))
            return null;
        var first = country.Split(',')[0].Trim();
        return CountryMap.GetValueOrDefault(first, first);
    }

    private static string? MapLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
            return null;
        var first = language.Split(',')[0].Trim();
        return LanguageMap.GetValueOrDefault(first, first);
    }
}
