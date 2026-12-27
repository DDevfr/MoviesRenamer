namespace MoviesRenamer.Core;

/// <summary>Format de renommage des épisodes de séries (voir <see cref="BuildEpisodeFileName"/> pour les tokens).</summary>
public static class SeriesFileFormat
{
    public const string Default = "{sn} ({y})({r:n.n}) - S{sa}E{ep} - {te}";

    /// <summary>Format enregistré, ou celui par défaut s'il est vide : tous les épisodes porteraient sinon un nom vide.</summary>
    public static string OrDefault(string? format) => string.IsNullOrWhiteSpace(format) ? Default : format;
}
