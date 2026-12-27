namespace MoviesRenamer.Core;

/// <summary>Un fichier de la liste et l'épisode qui lui correspond.</summary>
public class EpisodeMatch
{
    /// <summary>Chemin actuel du fichier, mis à jour après un renommage.</summary>
    public required string FilePath { get; set; }

    /// <summary>Ce que dit le nom du fichier, <c>null</c> s'il n'est pas reconnu.</summary>
    public EpisodeFile? File { get; init; }
    public SeriesInformation? Series { get; set; }

    /// <summary>Épisodes trouvés, vide si l'un de ceux du fichier est introuvable.</summary>
    public IReadOnlyList<EpisodeInformation> Episodes { get; set; } = [];

    /// <summary>Raison pour laquelle la recherche n'a pas trouvé l'épisode ; un nom saisi à la main permet de s'en passer.</summary>
    public string? SearchError { get; set; }

    /// <summary>Nom saisi à la main, sans extension, <c>null</c> pour le nom automatique.</summary>
    public string? ManualName { get; private set; }

    /// <summary>Nom proposé sans extension, conservé même quand un doublon empêche de l'utiliser.</summary>
    public string? SuggestedName { get; set; }

    /// <summary>Nouveau nom avec son extension, <c>null</c> si le fichier ne peut pas être renommé.</summary>
    public string? NewFileName { get; set; }

    /// <summary>Raison pour laquelle le fichier n'a pas de nouveau nom ou n'a pas pu être renommé.</summary>
    public string? Error { get; set; }
    public bool IsRenamed { get; set; }

    /// <summary>Fichier écarté par l'utilisateur : ni renommé, ni compté parmi les doublons.</summary>
    public bool IsExcluded { get; set; }

    /// <summary>
    /// Remplace le nom automatique par celui donné, avec ou sans extension. Retourne <c>false</c>, sans rien changer,
    /// s'il n'en reste rien une fois les caractères interdits retirés. Les noms sont ensuite à recalculer
    /// (<see cref="Interfaces.ISeriesSearchService.RebuildNames"/>).
    /// </summary>
    public bool TryUseManualName(string? name)
    {
        var extension = Path.GetExtension(FilePath);
        var nameOnly = name?.Trim() ?? "";
        if (extension.Length > 0 && nameOnly.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            nameOnly = nameOnly[..^extension.Length];

        nameOnly = FileNameSanitizer.Sanitize(nameOnly, null);
        if (nameOnly.Length == 0)
            return false;

        ManualName = nameOnly;
        IsRenamed = false;
        return true;
    }

    /// <summary>Revient au nom automatique, à recalculer ensuite.</summary>
    public void UseAutomaticName()
    {
        ManualName = null;
        IsRenamed = false;
    }
}

/// <summary>Fichiers d'une même série : le choix d'une autre série s'applique à tous.</summary>
public class SeriesGroup
{
    public required string SearchedName { get; init; }
    public int SearchedYear { get; init; }
    public required IReadOnlyList<SeriesInformation> Candidates { get; init; }
    public int SelectedIndex { get; set; }
    public required IReadOnlyList<EpisodeMatch> Matches { get; init; }
}

public class SeriesSearchResult
{
    /// <summary>Une correspondance par fichier, dans l'ordre des fichiers fournis.</summary>
    public required IReadOnlyList<EpisodeMatch> Matches { get; init; }
    public required IReadOnlyList<SeriesGroup> Groups { get; init; }
}
