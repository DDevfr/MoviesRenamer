namespace MoviesRenamer.Core;

/// <summary>Choisit, parmi les séries trouvées, celle qui correspond le mieux au nom du fichier.</summary>
public static class SeriesMatchFinder
{
    /// <summary>
    /// Retourne l'index de la série au même titre et à la même année, à défaut au même titre, à défaut 0 :
    /// les fournisseurs classent leurs résultats du plus au moins pertinent.
    /// </summary>
    public static int FindBestIndex(string name, int year, IReadOnlyList<SeriesInformation> candidates)
    {
        var sameTitle = Enumerable.Range(0, candidates.Count)
            .Where(index => HasTitle(candidates[index], name))
            .ToList();
        if (sameTitle.Count == 0)
            return 0;

        var sameYear = sameTitle.FindIndex(index => year != 0 && candidates[index].Year == year);
        return sameYear >= 0 ? sameTitle[sameYear] : sameTitle[0];
    }

    private static bool HasTitle(SeriesInformation series, string name) =>
        series.OtherTitles.Prepend(series.Title)
            .Any(title => title != null && Letters(title).Equals(Letters(name), StringComparison.InvariantCultureIgnoreCase));

    // Un nom de fichier perd souvent la ponctuation du titre (« : », « ' », « . »)
    private static string Letters(string title) => string.Concat(title.Where(char.IsLetterOrDigit));
}
