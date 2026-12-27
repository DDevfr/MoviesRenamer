namespace MoviesRenamer.Core;

/// <summary>Série proposée par un fournisseur de métadonnées.</summary>
public class SeriesInformation
{
    /// <summary>Identifiant chez le fournisseur, pour demander ensuite les épisodes.</summary>
    public required string Id { get; init; }
    public string? Title { get; init; }

    /// <summary>Titres dans d'autres langues, pour reconnaître un fichier qui porte l'un d'eux.</summary>
    public IReadOnlyList<string?> OtherTitles { get; init; } = [];

    /// <summary>Année de première diffusion, 0 si elle est inconnue.</summary>
    public int Year { get; init; }

    /// <summary>Note moyenne de la série, <c>null</c> si elle n'en a pas.</summary>
    public decimal? Rating { get; init; }
}

public record EpisodeInformation(int Number, string? Title);
