using System.Reflection;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MoviesRenamer.Avalonia.Views
{
    public record NugetPackageInfo(string Name, string Version);

    public partial class VersionWindow : Window
    {
        private static readonly IReadOnlyList<NugetPackageInfo> NugetPackages =
        [
            new("Avalonia", "12.2.1"),
            new("Avalonia.Desktop", "12.2.1"),
            new("Avalonia.Fonts.Inter", "12.2.1"),
            new("Avalonia.Themes.Fluent", "12.2.1"),
            new("MediaInfo.Wrapper.Core", "26.10.0"),
            new("MovieCollection.OpenMovieDatabase", "4.0.4"),
            new("TagLibSharp", "2.3.0"),
            new("TMDbLib", "4.0.0"),
        ];

        public VersionWindow()
        {
            InitializeComponent();

            var ver = Assembly.GetEntryAssembly()?.GetName().Version;
            VersionText.Text = $"{ver}";

            PackagesList.ItemsSource = NugetPackages;
        }

        public void OnOkClick(object? sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
