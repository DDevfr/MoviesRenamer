using Avalonia.Input;
using Avalonia.Platform.Storage;

namespace MoviesRenamer.Avalonia.Services;

/// <summary>
/// Résultat de l'extraction d'un glisser-déposer : chemins de fichiers valides retenus,
/// ainsi que les compteurs d'éléments ignorés (dossiers, extensions non supportées) afin
/// que l'appelant puisse en informer l'utilisateur.
/// </summary>
public sealed record DroppedFilesResult(
    IReadOnlyList<string> SupportedFilePaths,
    int IgnoredFolderCount,
    int IgnoredUnsupportedFileCount)
{
    public static DroppedFilesResult Empty { get; } = new([], 0, 0);
}

/// <summary>
/// Traduit les données brutes d'un événement de glisser-déposer Avalonia en une liste de
/// chemins de fichiers vidéo valides. N'a aucune connaissance de la ViewModel ni du logging
/// (SRP) : c'est un simple traducteur d'API OS -> chemins de fichiers filtrés.
/// </summary>
public interface IDroppedFilesExtractor
{
    DroppedFilesResult Extract(IDataTransfer dataTransfer);
}

public sealed class DroppedFilesExtractor : IDroppedFilesExtractor
{
    public DroppedFilesResult Extract(IDataTransfer dataTransfer)
    {
        var items = dataTransfer.TryGetFiles();
        if (items is null || items.Length == 0)
            return DroppedFilesResult.Empty;

        var supported = new List<string>();
        var ignoredFolders = 0;
        var ignoredUnsupported = 0;

        foreach (var item in items)
        {
            if (item is IStorageFolder)
            {
                ignoredFolders++;
                continue;
            }

            var path = item.Path.LocalPath;
            var extension = Path.GetExtension(path);
            if (!SupportedVideoFileTypes.Extensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                ignoredUnsupported++;
                continue;
            }

            supported.Add(path);
        }

        return new DroppedFilesResult(supported, ignoredFolders, ignoredUnsupported);
    }
}
