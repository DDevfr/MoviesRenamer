using Avalonia.Threading;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Core;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Tests;

/// <summary>
/// Exécute un test de fenêtre avec son propre fichier de configuration, puis rétablit le chemin et la langue de
/// l'application. Modifie <see cref="SettingsManager.PathOverride"/> : réservé aux classes [DoNotParallelize].
/// </summary>
internal static class TestSettingsFile
{
    public static void Run(AppSettingsData data, Action<string> test)
    {
        var directory = Directory.CreateTempSubdirectory();
        var previousPath = SettingsManager.PathOverride;
        try
        {
            var path = Path.Combine(directory.FullName, "AppSettings.json");
            SettingsManager.Save(path, data);
            SettingsManager.PathOverride = path;

            Dispatcher.UIThread.InvokeAsync(() => test(path)).GetAwaiter().GetResult();
        }
        finally
        {
            SettingsManager.PathOverride = previousPath;
            CoreTexts.Culture = null;
            UiTexts.Culture = null;
            directory.Delete(true);
        }
    }
}
