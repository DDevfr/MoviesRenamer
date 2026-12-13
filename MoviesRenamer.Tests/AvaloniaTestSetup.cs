using System.Globalization;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Threading;
using MoviesRenamer.Core;

namespace MoviesRenamer.Tests;

/// <summary>
/// Initialise une fois par assemblée un environnement Avalonia "headless" (sans fenêtre réelle),
/// avec une véritable boucle de dispatch active sur un thread dédié pour toute la durée des tests.
///
/// C'est nécessaire car <c>MainViewModel</c> loggue via <c>ObservableCollectionLogger</c>, qui
/// s'appuie sur <c>Avalonia.Threading.Dispatcher.UIThread</c> : tout appel effectué depuis un
/// thread différent de celui qui "possède" le dispatcher est marshalé via
/// <c>Dispatcher.UIThread.InvokeAsync(...).GetAwaiter().GetResult()</c>, ce qui bloque
/// indéfiniment si personne ne traite jamais la file d'attente (ce qui est le cas par défaut
/// avec un simple <c>SetupWithoutStarting()</c> — utilisé seul, sans boucle active, il ne
/// convient qu'à des tests qui restent sur le thread d'initialisation, ce que l'exécution
/// parallèle de MSTest ne garantit pas). Le thread dédié ci-dessous fait tourner
/// <see cref="Dispatcher.MainLoop"/> en continu afin que tout appel provenant d'un thread de
/// test soit correctement traité et débloqué.
///
/// On configure le type de base <see cref="Application"/> (et non <c>MoviesRenamer.Avalonia.App</c>)
/// pour ne pas déclencher la création d'une véritable <c>MainWindow</c> au démarrage.
/// </summary>
[TestClass]
public static class AvaloniaTestSetup
{
    private static readonly CancellationTokenSource DispatcherLoopCancellation = new();

    [AssemblyInitialize]
    public static void Initialize(TestContext context)
    {
        // Les tests lisent toujours le modèle livré (copié dans le répertoire de sortie),
        // jamais le fichier de configuration utilisateur de la machine.
        SettingsManager.PathOverride = Path.Combine(AppContext.BaseDirectory, "AppSettings.json");

        // Textes attendus en français par les tests, quelle que soit la langue de la machine. Un test dans une
        // autre langue fixe CultureInfo.CurrentUICulture, propre à son contexte d'exécution.
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("fr");

        using var ready = new ManualResetEventSlim(false);

        var dispatcherThread = new Thread(() =>
        {
            AppBuilder.Configure<Application>()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions())
                .SetupWithoutStarting();

            ready.Set();

            Dispatcher.UIThread.MainLoop(DispatcherLoopCancellation.Token);
        })
        {
            IsBackground = true,
            Name = "Avalonia-Headless-Dispatcher"
        };
        dispatcherThread.Start();

        ready.Wait();
    }

    [AssemblyCleanup]
    public static void Cleanup()
    {
        DispatcherLoopCancellation.Cancel();
    }
}
