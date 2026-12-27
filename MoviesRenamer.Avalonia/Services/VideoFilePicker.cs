using Avalonia.Controls;
using Avalonia.Platform.Storage;
using MoviesRenamer.Avalonia.Localization;
using MoviesRenamer.Core;

namespace MoviesRenamer.Avalonia.Services;

public interface IVideoFilePicker
{
    /// <summary>Demande un ou plusieurs fichiers vidéo ; liste vide si l'utilisateur annule.</summary>
    Task<IReadOnlyList<string>> PickAsync();
}

public sealed class VideoFilePicker(TopLevel topLevel) : IVideoFilePicker
{
    public async Task<IReadOnlyList<string>> PickAsync()
    {
        var initialDirectory = SettingsManager.Load(SettingsManager.DefaultPath).InitialDirectory;
        var startFolder = string.IsNullOrWhiteSpace(initialDirectory)
            ? null
            : await topLevel.StorageProvider.TryGetFolderFromPathAsync(initialDirectory);

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = UiTexts.SelectVideoFiles,
            AllowMultiple = true,
            SuggestedStartLocation = startFolder,
            FileTypeFilter =
            [
                new FilePickerFileType(UiTexts.VideoFiles) { Patterns = [.. SupportedVideoFileTypes.Extensions.Select(ext => "*" + ext)] },
                new FilePickerFileType(UiTexts.AllFiles) { Patterns = ["*"] }
            ]
        });

        return [.. files.Select(file => file.Path.LocalPath)];
    }
}
