namespace MoviesRenamer.Core;

public class AppSettingsRoot
{
    public AppSettingsData AppSettings { get; set; } = new();
}

public class AppSettingsData
{
    public string InterfaceLanguage { get; set; } = InterfaceLanguages.Auto; // "Auto" (langue du système) ou code de InterfaceLanguages.All
    public string TmdbApiKey { get; set; } = "";
    public string OmdbApiKey { get; set; } = "";
    public string MovieApiProvider { get; set; } = "TMDB"; // "TMDB" | "OMDB"
    public string MovieTitleLanguage { get; set; } = MovieTitleLanguages.Default.Code; // voir MovieTitleLanguages.All
    public string Note { get; set; } = "";
    public string DefaultMovieFileFormat { get; set; } = "";
    public string DefaultSeriesFileFormat { get; set; } = SeriesFileFormat.Default;
    public bool SeriesMode { get; set; } = false; // dernier mode utilisé : true = Séries, false = Films
    public string InitialDirectory { get; set; } = "";
    public string Theme { get; set; } = "Dark";
    public bool OpenActivityLogPanelByDefault { get; set; } = true;
    public bool RememberPanelSplit { get; set; } = false;
    public double? MovieMatchPanelRatio { get; set; } = null; // part de Movie Match ; null = taille par défaut
}
