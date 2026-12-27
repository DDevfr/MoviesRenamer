using MoviesRenamer.Core.Interfaces;
using MoviesRenamer.Core.Localization;

namespace MoviesRenamer.Core;

public class EpisodeRenamer(ILogger? logger = null) : IEpisodeRenamer
{
    public int Rename(IReadOnlyList<EpisodeMatch> matches)
    {
        var renamedCount = 0;
        foreach (var match in matches.Where(match => match is { IsExcluded: false, IsRenamed: false, NewFileName: not null }))
        {
            try
            {
                match.FilePath = Move(match.FilePath, match.NewFileName!);
                match.IsRenamed = true;
                match.Error = null;
                renamedCount++;
                logger?.Log($"[BUILD - Rename] ✓ {string.Format(CoreTexts.NewName, match.NewFileName)}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                match.Error = ex.Message;
                logger?.Log($"[BUILD - Rename] ✗ {Path.GetFileName(match.FilePath)} : {ex.Message}");
            }
        }

        return renamedCount;
    }

    private static string Move(string path, string newFileName)
    {
        // Le fichier a pu être déplacé ou supprimé depuis la recherche
        if (!File.Exists(path))
            throw new FileNotFoundException(string.Format(CoreTexts.FileToRenameNotFound, path), path);

        var newPath = Path.Combine(Path.GetDirectoryName(path) ?? "", newFileName);
        if (newPath == path)
            return path;

        // Sous Windows, un changement de casse seul désigne le même fichier : il ne bloque pas le renommage
        var isCaseChange = OperatingSystem.IsWindows() && string.Equals(newPath, path, StringComparison.OrdinalIgnoreCase);
        if (!isCaseChange && File.Exists(newPath))
            throw new IOException(string.Format(CoreTexts.TargetFileExists, newFileName));

        File.Move(path, newPath);
        return newPath;
    }
}
