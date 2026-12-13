using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using MoviesRenamer.Avalonia.Services;
using MoviesRenamer.Avalonia.Views;
using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia
{
    public partial class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            SettingsManager.EnsureUserConfig();

            var settings = SettingsManager.Load(SettingsManager.DefaultPath);
            RequestedThemeVariant = settings.Theme == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;

            // Avant toute fenêtre : CurrentUICulture est la langue d'affichage du système
            var interfaceLanguageService = new InterfaceLanguageService(Resources, CultureInfo.CurrentUICulture);
            interfaceLanguageService.Apply(settings.InterfaceLanguage);

            var mainWindow = new MainWindow(interfaceLanguageService);
            mainWindow.Show();

            base.OnFrameworkInitializationCompleted();
        }
    }
}
