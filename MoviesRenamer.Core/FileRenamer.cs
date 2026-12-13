using System.Text.RegularExpressions;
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

        // Caractere non gerer par windows dans les noms de fichier : \/:*?"<>|
        var nameNormalizedForWindows = buildFileName.Build(movieInformation)
            ?.Replace(":", " - ")
            .Replace("?", "")
            .Replace("/", " - ")
            .Replace(@"\", " - ")
            .Replace(@"""", "'")
            .Replace("*", ".")
            .Replace("<", "(")
            .Replace(">", ")")
            .Replace("|", "-");
        var newName = $"{nameNormalizedForWindows}{fileNameInformation.Extension}";

        // Remplacement des doublement ou plus de " " par un seul blanc
        newName = Regex.Replace(newName, @"\s{2,}", " ");
        newName = newName.Trim();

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
