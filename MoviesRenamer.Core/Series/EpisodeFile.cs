namespace MoviesRenamer.Core;

/// <summary>Ce que le nom d'un fichier dit de l'épisode : série (dans <see cref="FileNameInformation.Name"/>), saison et numéros.</summary>
public record EpisodeFile(FileNameInformation FileNameInfo, int Season, IReadOnlyList<int> Episodes);
