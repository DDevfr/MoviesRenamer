using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia.Views;

public partial class SettingsWindow : Window
{
    private static string SettingsPath => SettingsManager.DefaultPath;

    /// <summary>
    /// Demande à la fenêtre principale de revenir immédiatement à la taille par défaut
    /// des panneaux Movie Match / Activity Log.
    /// </summary>
    public event EventHandler? PanelSplitResetRequested;

    /// <summary>
    /// Signale que les settings viennent d'être enregistrés, pour appliquer la langue de l'interface
    /// aux fenêtres ouvertes.
    /// </summary>
    public event EventHandler? InterfaceLanguageSaved;

    public SettingsWindow()
    {
        InitializeComponent();
        LoadSettings();
    }

    private void LoadSettings()
    {
        var data = SettingsManager.Load(SettingsPath);
        ApiKeyBox.Text = data.TmdbApiKey;
        OmdbApiKeyBox.Text = data.OmdbApiKey;
        FormatBox.Text = data.DefaultMovieFileFormat;
        SeriesFormatBox.Text = SeriesFileFormat.OrDefault(data.DefaultSeriesFileFormat);
        DirectoryBox.Text = data.InitialDirectory;

        var automaticLanguage = new InterfaceLanguage(InterfaceLanguages.Auto, UiTexts.InterfaceLanguageAuto);
        InterfaceLanguageComboBox.ItemsSource = new[] { automaticLanguage }.Concat(InterfaceLanguages.All).ToList();
        InterfaceLanguageComboBox.SelectedItem = InterfaceLanguages.FromCode(data.InterfaceLanguage) ?? automaticLanguage;

        TmdbProviderRadio.IsChecked = data.MovieApiProvider != "OMDB";
        OmdbProviderRadio.IsChecked = data.MovieApiProvider == "OMDB";

        TitleLanguageComboBox.ItemsSource = MovieTitleLanguages.All
            .OrderBy(language => language.DisplayName, StringComparer.CurrentCulture)
            .ToList();
        TitleLanguageComboBox.SelectedItem = MovieTitleLanguages.FromCode(data.MovieTitleLanguage);

        ActivityLogDefaultCheckBox.IsChecked = data.OpenActivityLogPanelByDefault;
        RememberPanelSplitCheckBox.IsChecked = data.RememberPanelSplit;

        if (data.Theme == "Light")
            LightRadio.IsChecked = true;
        else
            DarkRadio.IsChecked = true;
    }

    private async void OnBrowseClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = GetTopLevel(this);
        if (topLevel == null) return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = UiTexts.SelectInitialDirectory,
            AllowMultiple = false
        });

        if (folders.Count > 0)
            DirectoryBox.Text = folders[0].Path.LocalPath;
    }

    private void OnInfoClick(object? sender, RoutedEventArgs e)
    {
        GeneralHelpPanel.IsVisible = false;
        FormatDocPanel.IsVisible = true;
    }

    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        FormatDocPanel.IsVisible = false;
        GeneralHelpPanel.IsVisible = true;
    }

    private async void OnTmdbLinkClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = GetTopLevel(this);
        if (topLevel?.Launcher != null)
            await topLevel.Launcher.LaunchUriAsync(new Uri("https://www.themoviedb.org/settings/api"));
    }

    private async void OnOmdbLinkClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = GetTopLevel(this);
        if (topLevel?.Launcher != null)
            await topLevel.Launcher.LaunchUriAsync(new Uri("https://www.omdbapi.com/apikey.aspx"));
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        // On repart du fichier existant pour conserver les champs absents du formulaire
        // (Note, proportion des panneaux…) au lieu de les remettre à leur valeur par défaut.
        var data = SettingsManager.Load(SettingsPath);
        data.InterfaceLanguage = (InterfaceLanguageComboBox.SelectedItem as InterfaceLanguage)?.Code ?? InterfaceLanguages.Auto;
        data.TmdbApiKey = ApiKeyBox.Text ?? "";
        data.OmdbApiKey = OmdbApiKeyBox.Text ?? "";
        data.MovieApiProvider = OmdbProviderRadio.IsChecked == true ? "OMDB" : "TMDB";
        data.MovieTitleLanguage = (TitleLanguageComboBox.SelectedItem as MovieTitleLanguage ?? MovieTitleLanguages.Default).Code;
        data.DefaultMovieFileFormat = FormatBox.Text ?? "";
        data.DefaultSeriesFileFormat = SeriesFileFormat.OrDefault(SeriesFormatBox.Text);
        data.InitialDirectory = DirectoryBox.Text ?? "";
        data.Theme = LightRadio.IsChecked == true ? "Light" : "Dark";
        data.OpenActivityLogPanelByDefault = ActivityLogDefaultCheckBox.IsChecked == true;
        data.RememberPanelSplit = RememberPanelSplitCheckBox.IsChecked == true;
        if (!data.RememberPanelSplit)
            data.MovieMatchPanelRatio = null;

        SettingsManager.Save(SettingsPath, data);

        Application.Current!.RequestedThemeVariant =
            data.Theme == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;
        InterfaceLanguageSaved?.Invoke(this, EventArgs.Empty);

        Close();
    }

    private void OnTestTokenClick(object? sender, RoutedEventArgs e)
    {
        TestOutputBorder.IsVisible = false;
        TestErrorBorder.IsVisible  = false;

        var format = FormatBox.Text ?? "";
        if (string.IsNullOrWhiteSpace(format))
        {
            ShowTestError(UiTexts.TestEmptyFormat);
            return;
        }

        try
        {
            var testMovie = new MovieInformation
            {
                Title             = "Inception",
                Year              = 2010,
                ProductionCountry = "US",
                Rating            = "8.8",
                Directors         = ["Christopher Nolan", "James Cameron", "Ridley Scott"],
                Actors            = ["DiCaprio", "Gordon-Levitt", "Page", "Hardy", "Cotillard"],
                Genres            = ["Action", "Adventure", "Thriller", "Science-Fiction", "Mystère"],
                VideoWidth        = 1920,
                VideoHeight       = 1080,
                VideoCodec        = "H265",
                AudioTracks       = ["Français", "Anglais", "Espagnol", "Allemand", "Italien"]
            };

            var result = new BuildFileName(format).Build(testMovie) ?? "";

            TestOutputBorder.IsVisible = true;
            TestOutputText.Text = result;

            if (Regex.IsMatch(result, @"\{[^}]+\}"))
                ShowTestError(UiTexts.TestUnknownTokens);
            else if (string.IsNullOrWhiteSpace(result))
                ShowTestError(UiTexts.TestEmptyResult);
        }
        catch (Exception ex)
        {
            ShowTestError(string.Format(UiTexts.TestError, ex.Message));
        }
    }

    private void ShowTestError(string message)
    {
        TestErrorBorder.IsVisible = true;
        TestErrorText.Text = message;
    }

    private void OnTestSeriesFormatClick(object? sender, RoutedEventArgs e)
    {
        var series = new SeriesInformation { Id = "", Title = "Ma Série", Year = 2019, Rating = 8.1m };
        var result = new BuildEpisodeFileName(SeriesFileFormat.OrDefault(SeriesFormatBox.Text))
            .Build(series, 1, [new EpisodeInformation(5, "Le Retour")]);

        SeriesTestOutputBorder.IsVisible = true;
        SeriesTestOutputText.Text = result;
        SeriesTestErrorBorder.IsVisible = Regex.IsMatch(result, @"\{[^}]+\}");
        SeriesTestErrorText.Text = UiTexts.TestUnknownTokens;
    }

    private void OnResetPanelSplitClick(object? sender, RoutedEventArgs e)
    {
        PanelSplitResetRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
