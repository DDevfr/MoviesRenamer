using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

/// <summary>
/// Associe chaque fichier à son épisode. Le fournisseur n'est interrogé qu'une fois par série, puis une fois par
/// saison, quel que soit le nombre de fichiers.
/// </summary>
public class SeriesSearchService(
    IEpisodeFileNameParser fileNameParser,
    ISeriesApi seriesApi,
    IBuildEpisodeFileName buildEpisodeFileName,
    ILogger? logger = null) : ISeriesSearchService
{
    public async Task<SeriesSearchResult> SearchAsync(IReadOnlyList<string> filePaths)
    {
        var matches = filePaths
            .Select(path => new EpisodeMatch { FilePath = path, File = fileNameParser.Parse(path) })
            .ToList();
        foreach (var match in matches.Where(match => match.File == null))
            match.SearchError = CoreTexts.EpisodeNotRecognized;

        var groups = new List<SeriesGroup>();
        var matchesBySeries = matches
            .Where(match => match.File != null)
            .GroupBy(match => (Name: match.File!.FileNameInfo.Name!.ToUpperInvariant(), match.File.FileNameInfo.Year));
        foreach (var seriesMatches in matchesBySeries)
            groups.Add(await SearchGroupAsync([.. seriesMatches]));

        var result = new SeriesSearchResult { Matches = matches, Groups = groups };
        RebuildNames(result);
        logger?.Log($"[SERIES] {string.Format(CoreTexts.EpisodesFound, matches.Count(match => match.Episodes.Count > 0), matches.Count)}");
        LogErrors(matches);
        return result;
    }

    public async Task SelectSeriesAsync(SeriesSearchResult result, SeriesGroup group, int candidateIndex)
    {
        await AssignSeriesAsync(group.Matches, group.Candidates[candidateIndex]);
        group.SelectedIndex = candidateIndex;
        RebuildNames(result);
        LogErrors(group.Matches);
    }

    public void RebuildNames(SeriesSearchResult result)
    {
        var pending = result.Matches.Where(match => match is { IsRenamed: false, IsExcluded: false }).ToList();
        foreach (var match in pending)
            RebuildName(match);

        // Deux fichiers du même épisode, ou un format sans {ep} : les renommer en écraserait un
        var duplicates = pending
            .Where(match => match.NewFileName != null)
            .GroupBy(match => Path.Combine(Path.GetDirectoryName(match.FilePath) ?? "", match.NewFileName!), StringComparer.OrdinalIgnoreCase)
            .Where(sameName => sameName.Count() > 1)
            .SelectMany(sameName => sameName)
            .ToList();
        foreach (var match in duplicates)
        {
            match.Error = string.Format(CoreTexts.DuplicateNewName, match.NewFileName);
            match.NewFileName = null;
        }
    }

    private void RebuildName(EpisodeMatch match)
    {
        match.SuggestedName = match.ManualName ?? (match.Episodes.Count > 0
            // Nom nettoyé avant d'ajouter l'extension : « Que faire ? » laisserait sinon un espace devant elle
            ? FileNameSanitizer.Sanitize(buildEpisodeFileName.Build(match.Series!, match.File!.Season, match.Episodes), null)
            : null);
        match.NewFileName = match.SuggestedName == null ? null : match.SuggestedName + Path.GetExtension(match.FilePath);
        match.Error = match.SuggestedName == null ? match.SearchError : null;
    }

    private async Task<SeriesGroup> SearchGroupAsync(IReadOnlyList<EpisodeMatch> matches)
    {
        var (name, year) = (matches[0].File!.FileNameInfo.Name!, matches[0].File!.FileNameInfo.Year);
        logger?.Log($"[SERIES] {string.Format(CoreTexts.SearchName, name)}");
        logger?.Log($"[SERIES] {string.Format(CoreTexts.SearchYear, year == 0 ? "" : year)}");

        var candidates = await seriesApi.SearchSeriesAsync(name, year);
        var selectedIndex = SeriesMatchFinder.FindBestIndex(name, year, candidates);
        if (candidates.Count > 0)
            await AssignSeriesAsync(matches, candidates[selectedIndex]);
        else
            foreach (var match in matches)
                match.SearchError = string.Format(CoreTexts.NoSeriesFound, seriesApi.ProviderName, name);

        return new SeriesGroup
        {
            SearchedName = name,
            SearchedYear = year,
            Candidates = candidates,
            SelectedIndex = selectedIndex,
            Matches = matches
        };
    }

    private async Task AssignSeriesAsync(IReadOnlyList<EpisodeMatch> matches, SeriesInformation series)
    {
        logger?.Log($"[SERIES] {string.Format(CoreTexts.SeriesSelected, series.Title, series.Year)}");

        // Toutes les saisons avant la première affectation : une erreur réseau ne doit pas mélanger deux séries
        var seasons = new Dictionary<int, IReadOnlyList<EpisodeInformation>>();
        foreach (var season in matches.Select(match => match.File!.Season).Distinct())
            seasons[season] = await seriesApi.GetEpisodesAsync(series, season);

        foreach (var match in matches)
        {
            var file = match.File!;
            var episodes = file.Episodes
                .Select(number => seasons[file.Season].FirstOrDefault(episode => episode.Number == number))
                .OfType<EpisodeInformation>()
                .ToList();
            var allFound = episodes.Count == file.Episodes.Count;

            match.Series = series;
            // Un nom saisi à la main ne dépend pas de la série : le fichier déjà renommé avec lui le reste
            match.IsRenamed = match.IsRenamed && match.ManualName != null;
            match.Episodes = allFound ? episodes : [];
            match.SearchError = allFound
                ? null
                : string.Format(CoreTexts.EpisodeNotFound, series.Title, $"S{file.Season:00}E{string.Join("E", file.Episodes.Select(number => $"{number:00}"))}");
        }
    }

    private void LogErrors(IEnumerable<EpisodeMatch> matches)
    {
        foreach (var match in matches.Where(match => match is { IsExcluded: false, Error: not null }))
            logger?.Log($"[SERIES] ✗ {Path.GetFileName(match.FilePath)} : {match.Error}");
    }
}
