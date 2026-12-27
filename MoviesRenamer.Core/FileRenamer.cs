using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

public class FileRenamer(IBuildFileName buildFileName, ILogger? logger = null) : IFileRenamer
{
    public string Rename(FileNameInformation fileNameInformation, MovieInformation movieInformation)
    {
        if (string.IsNullOrEmpty(movieInformation.Title)
            || fileNameInformation.OriginalName == null
            || fileNameInformation.OriginalPath == null)
            throw new InvalidOperationException(CoreTexts.NoFileToRename);

        var fi = new FileInfo(fileNameInformation.OriginalName);
        // Le fichier a pu être déplacé ou supprimé depuis la recherche
        if (!fi.Exists)
            throw new FileNotFoundException(
                string.Format(CoreTexts.FileToRenameNotFound, fileNameInformation.OriginalName),
                fileNameInformation.OriginalName);

        var newName = FileNameSanitizer.Sanitize(buildFileName.Build(movieInformation), fileNameInformation.Extension);

        logger?.Log($"[BUILD] {string.Format(CoreTexts.NewName, newName)}");
        var newPath = Path.Combine(fileNameInformation.OriginalPath, newName);
        fi.MoveTo(newPath);
        return newPath;
    }
}

public interface IFileRenamer
{
    /// <summary>Renomme le fichier sur le disque et renvoie son nouveau chemin ; lève une exception s'il n'a pas pu l'être.</summary>
    string Rename(FileNameInformation fileNameInformation, MovieInformation movieInformation);
}
