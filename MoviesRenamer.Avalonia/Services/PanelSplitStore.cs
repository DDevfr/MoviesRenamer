using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia.Services;

/// <summary>
/// Persistance de la proportion Movie Match / Activity Log entre deux lancements.
/// N'enregistre et ne restitue rien tant que l'utilisateur n'a pas coché
/// « Mémoriser la taille des panneaux » dans les Settings.
/// </summary>
public interface IPanelSplitStore
{
    /// <summary>Proportion mémorisée, ou <c>null</c> pour la taille par défaut.</summary>
    double? LoadRatio();

    void SaveRatio(double ratio);
}

/// <summary>
/// Implémentation basée sur le fichier de settings. Le chemin est relu à chaque appel
/// (les settings ne sont jamais mis en cache).
/// </summary>
public sealed class SettingsPanelSplitStore(Func<string> settingsPathProvider) : IPanelSplitStore
{
    public double? LoadRatio()
    {
        var settings = SettingsManager.Load(settingsPathProvider());
        return settings.RememberPanelSplit ? settings.MovieMatchPanelRatio : null;
    }

    public void SaveRatio(double ratio)
    {
        var path = settingsPathProvider();
        var settings = SettingsManager.Load(path);
        if (!settings.RememberPanelSplit)
            return;

        settings.MovieMatchPanelRatio = Math.Round(ratio, 4);
        SettingsManager.Save(path, settings);
    }
}
