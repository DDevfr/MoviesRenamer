using System.Text.Json;
using System.Text.Json.Serialization;

namespace MoviesRenamer.Core;

public static class SettingsManager
{
    private static readonly ConfigProvider Config = new();

    /// <summary>
    /// Fichier de configuration propre à l'utilisateur, hors du dépôt :
    ///   Linux   → ~/.config/MoviesRenamer/AppSettings.json
    ///   Windows → %USERPROFILE%\Documents\MoviesRenamer\AppSettings.json
    /// Le répertoire parent est créé au besoin.
    /// </summary>
    public static string UserConfigPath => Config.GetAppSettingsPath();

    /// <summary>
    /// Modèle livré avec l'application (copié à côté de l'exécutable via
    /// <c>CopyToOutputDirectory</c>). Sert de graine au fichier utilisateur au premier
    /// lancement, et de repli tant que celui-ci n'existe pas — notamment en tests, où
    /// aucun fichier utilisateur n'est créé.
    /// </summary>
    public static string TemplatePath => Path.Combine(AppContext.BaseDirectory, "AppSettings.json");

    /// <summary>
    /// Force le chemin retourné par <see cref="DefaultPath"/>, quel que soit l'état du
    /// disque. Réservé aux tests, pour ne dépendre ni du fichier utilisateur de la
    /// machine ni de son absence.
    /// </summary>
    public static string? PathOverride { get; set; }

    /// <summary>
    /// Chemin effectivement lu/écrit : l'éventuel <see cref="PathOverride"/>, sinon le
    /// fichier utilisateur dès qu'il existe, sinon le modèle livré.
    /// </summary>
    public static string DefaultPath =>
        PathOverride ?? (File.Exists(UserConfigPath) ? UserConfigPath : TemplatePath);

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    /// <summary>
    /// Au premier lancement, crée le fichier de configuration utilisateur à partir du
    /// modèle livré (ou de valeurs par défaut si le modèle est absent). Ne touche à rien
    /// si le fichier existe déjà. À appeler une fois au démarrage de l'application.
    /// </summary>
    public static void EnsureUserConfig()
    {
        var userPath = UserConfigPath;
        if (File.Exists(userPath))
            return;

        if (File.Exists(TemplatePath))
            File.Copy(TemplatePath, userPath);
        else
            Save(userPath, new AppSettingsData());
    }

    public static AppSettingsData Load(string path)
    {
        if (!File.Exists(path))
            return new AppSettingsData();

        var json = File.ReadAllText(path);
        var root = JsonSerializer.Deserialize<AppSettingsRoot>(json, Options);
        return root?.AppSettings ?? new AppSettingsData();
    }

    public static void Save(string path, AppSettingsData data)
    {
        var root = new AppSettingsRoot { AppSettings = data };
        var json = JsonSerializer.Serialize(root, Options);
        File.WriteAllText(path, json);
    }
}
