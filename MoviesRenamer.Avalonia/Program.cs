using Avalonia;
using Avalonia.Media;

namespace MoviesRenamer.Avalonia
{
    public class Program
    {
        // Police livrée avec l'application : sans elle, Avalonia lève « Default font family name can't be null or
        // empty » au démarrage quand le système ne lui fournit aucune police (constaté sur un poste Windows 11).
        public const string DefaultFontFamilyName = "fonts:Inter#Inter";

        [STAThread]
        public static void Main(string[] args) => BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);

        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>()
                .UsePlatformDetect()
                // WithInterFont ne suffit pas : FontManager échoue avant d'ajouter la police si aucun nom par défaut n'est fixé
                .With(new FontManagerOptions { DefaultFamilyName = DefaultFontFamilyName })
                .WithInterFont()
                .LogToTrace();
    }
}
