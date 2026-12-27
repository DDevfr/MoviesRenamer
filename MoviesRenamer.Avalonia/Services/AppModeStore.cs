using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia.Services;

/// <summary>Mémorise le dernier mode utilisé (Films ou Séries) entre deux lancements.</summary>
public interface IAppModeStore
{
    bool LoadIsSeriesMode();

    void SaveIsSeriesMode(bool isSeriesMode);
}

/// <summary>Implémentation basée sur le fichier de settings, relu à chaque appel.</summary>
public sealed class SettingsAppModeStore(Func<string> settingsPathProvider) : IAppModeStore
{
    public bool LoadIsSeriesMode() => SettingsManager.Load(settingsPathProvider()).SeriesMode;

    public void SaveIsSeriesMode(bool isSeriesMode)
    {
        var path = settingsPathProvider();
        var settings = SettingsManager.Load(path);
        settings.SeriesMode = isSeriesMode;
        SettingsManager.Save(path, settings);
    }
}
