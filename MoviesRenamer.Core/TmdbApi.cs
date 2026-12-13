using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;
using TMDbLib.Client;
using TMDbLib.Objects.General;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.Search;

namespace MoviesRenamer.Core;

public class TmdbApi(MovieTitleLanguage titleLanguage, ILogger? logger = null) : IMovieApi
{
    public string ProviderName => "TMDB";

    private readonly string? _tmdbApiKey =
        SettingsManager.Load(SettingsManager.DefaultPath).TmdbApiKey;

    private const int MaxCandidatesWithDetails = 10;

    public MovieSearchCandidates SearchMovies(FileNameInformation fileNameInfo)
    {
        ApiKeyGuard.EnsureConfigured(_tmdbApiKey, "TMDB");

        if (string.IsNullOrEmpty(fileNameInfo.Name))
            return new MovieSearchCandidates();

        logger?.Log($"[TMDB] {string.Format(CoreTexts.TitleLanguageUsed, titleLanguage.DisplayName, titleLanguage.Code)}");

        var client = new TMDbClient(_tmdbApiKey!) { DefaultLanguage = titleLanguage.Code };

        var pass = 1;
        var results = client.SearchMovieAsync(fileNameInfo.Name, year: fileNameInfo.Year, language: titleLanguage.Code).Result;
        var searchResults = results?.Results ?? [];
        if (searchResults.Count == 0)
        {
            pass = 2;
            results = client.SearchMovieAsync(fileNameInfo.Name, language: titleLanguage.Code).Result;
            searchResults = results?.Results ?? [];
        }

        if (searchResults.Count == 0)
            return new MovieSearchCandidates();

        var exactMatch = MovieMatchFinder.FindExactMatch(fileNameInfo, searchResults);

        // Le fichier peut porter un titre d'une autre langue que celle choisie. Inutile sans année, ou si
        // la première passe n'a rien donné : aucun film ne peut alors avoir l'année du fichier.
        if (exactMatch == null && pass == 1 && fileNameInfo.Year != 0)
            exactMatch = FindExactMatchInOtherLanguagesAsync(client, fileNameInfo).Result;

        var isExactMatch = exactMatch != null;
        var bestIndex = isExactMatch ? searchResults.FindIndex(movie => movie.Id == exactMatch!.Id) : 0;

        // L'ordre des résultats dépend de la langue : le film peut manquer dans ceux de la langue choisie
        if (bestIndex < 0)
        {
            searchResults.Add(exactMatch!);
            bestIndex = searchResults.Count - 1;
        }

        logger?.Log($"[TMDB] {string.Format(CoreTexts.TmdbResultCount, pass, searchResults.Count, results?.TotalResults)}");
        foreach (var otherMovie in searchResults)
            logger?.Log($"[TMDB]   {otherMovie.Title} ({otherMovie.ReleaseDate?.Year})");

        var candidateResults = searchResults.Take(MaxCandidatesWithDetails).ToList();
        if (searchResults.Count > MaxCandidatesWithDetails)
            logger?.Log($"[TMDB] {string.Format(CoreTexts.ResultsNotShown, searchResults.Count - MaxCandidatesWithDetails)}");

        // Le meilleur match doit rester visible même s'il tombe hors de la liste plafonnée
        if (bestIndex >= candidateResults.Count)
        {
            candidateResults[^1] = searchResults[bestIndex];
            bestIndex = candidateResults.Count - 1;
        }

        var candidates = Task.WhenAll(candidateResults.Select(r => GetMovieDetailsAsync(r, fileNameInfo))).Result.ToList();

        return new MovieSearchCandidates
        {
            Candidates = candidates,
            BestMatchIndex = bestIndex,
            IsExactMatch = isExactMatch
        };
    }

    private async Task<SearchMovie?> FindExactMatchInOtherLanguagesAsync(TMDbClient client, FileNameInformation fileNameInfo)
    {
        var otherLanguages = MovieTitleLanguages.All.Where(language => language != titleLanguage).ToList();
        var searches = await Task.WhenAll(otherLanguages.Select(language =>
            client.SearchMovieAsync(fileNameInfo.Name!, year: fileNameInfo.Year, language: language.Code)));

        foreach (var (language, search) in otherLanguages.Zip(searches))
        {
            var match = MovieMatchFinder.FindExactMatch(fileNameInfo, search?.Results ?? []);
            if (match == null) continue;

            logger?.Log($"[TMDB] {string.Format(CoreTexts.MovieRecognizedByOtherTitle, language.DisplayName, match.Title, match.ReleaseDate?.Year)}");
            return match;
        }

        return null;
    }

    private async Task<Movie> GetMovieWithCreditsAsync(int movieId, MovieTitleLanguage language)
    {
        var client = new TMDbClient(_tmdbApiKey!) { DefaultLanguage = language.Code };
        return (await client.GetMovieAsync(movieId, MovieMethods.Credits))!;
    }

    private async Task<MovieInformation> GetMovieDetailsAsync(SearchMovie searchResult, FileNameInformation fileNameInfo)
    {
        var movie = await GetMovieWithCreditsAsync(searchResult.Id, titleLanguage);

        // Récupérer aussi la fiche en anglais : MovieTitleSelector et PersonNameSelector y prennent les
        // titres et noms non latins, ainsi que les noms donnés dans l'ordre nom puis prénom
        var movieEnglish = titleLanguage == MovieTitleLanguages.English
            ? movie
            : await GetMovieWithCreditsAsync(searchResult.Id, MovieTitleLanguages.English);

        var crews = movie.Credits?.Crew;
        var crewsEnglish = movieEnglish.Credits?.Crew;
        var casts = movie.Credits?.Cast;
        var castsEnglish = movieEnglish.Credits?.Cast;
        var genres = movie.Genres;
        var year = movie.ReleaseDate?.Year ?? fileNameInfo.Year;
        var productionCountries = movie.ProductionCountries;

        return new MovieInformation
        {
            // Titre de la fiche, pas celui de la recherche : il est toujours dans la langue choisie
            Title = MovieTitleSelector.Select(movie.Title, movieEnglish.Title),
            OriginalTitle = searchResult.OriginalTitle,
            Year = year,
            Directors = GetDirectorNames(crews, crewsEnglish, movie.OriginalLanguage),
            Actors = GetActorNames(casts, castsEnglish, movie.OriginalLanguage),
            Genres = genres?.Where(genre => genre.Name != null).Select(genre => genre.Name!).ToList() ?? [],
            Rating = $"{movie.VoteAverage:#0.0#}".Replace(",", "."),
            ProductionCountry = productionCountries is { Count: > 0 }
                ? productionCountries[0].Iso_3166_1
                : movie.OriginalLanguage?.ToUpperInvariant(),
            // Reste vide si TMDB n'indique aucune langue : un code pays n'est pas un code de langue
            // ("BE" serait lu comme du biélorusse). AudioTrackExtractor se replie alors sur le pays.
            OriginalLanguage = string.IsNullOrWhiteSpace(movie.OriginalLanguage)
                ? null
                : movie.OriginalLanguage.ToUpperInvariant()
        };
    }

    private List<string?> GetDirectorNames(IReadOnlyList<Crew>? crews, IReadOnlyList<Crew>? crewsEn,
        string? movieOriginalLanguage)
    {
        if (crews == null) return [];

        var result = new List<string?>();

        // Créer un dictionnaire des directeurs anglais par ID pour une recherche rapide
        // DistinctBy élimine les doublons d'ID avant la création du dictionnaire
        var directorsEnDict = crewsEn?.Where(crew => crew.Job == nameof(EnumCrewJob.Director))
            .DistinctBy(cast => cast.Id)
            .ToDictionary(crew => crew.Id, crew => crew.Name) ?? new Dictionary<int, string?>();

        // Filtrer les directeurs
        var directors = crews.Where(crew => crew.Job == nameof(EnumCrewJob.Director)).ToList();

        foreach (var director in directors)
        {
            var englishName = directorsEnDict.GetValueOrDefault(director.Id);

            result.Add(PersonNameSelector.Select(director.Name, englishName, director.OriginalName, movieOriginalLanguage,
                titleLanguage.Code));
        }

        return result;
    }

    private List<string?> GetActorNames(IReadOnlyList<Cast>? casts, IReadOnlyList<Cast>? castsEn,
        string? movieOriginalLanguage)
    {
        if (casts == null) return [];

        var result = new List<string?>();

        // Créer un dictionnaire des acteurs anglais par ID pour une recherche rapide
        // DistinctBy élimine les doublons d'ID avant la création du dictionnaire
        var actorsEnDict = castsEn?.DistinctBy(cast => cast.Id)
            .ToDictionary(cast => cast.Id, cast => cast.Name) ?? new Dictionary<int, string?>();

        foreach (var actor in casts)
        {
            var englishName = actorsEnDict.GetValueOrDefault(actor.Id);

            result.Add(PersonNameSelector.Select(actor.Name, englishName, actor.OriginalName, movieOriginalLanguage,
                titleLanguage.Code));
        }

        return result;
    }
}

public enum EnumCrewJob
{
    Director,
    Producer,
    Editor,
    Casting,
    ArtDirection,
    CostumDesign
}
