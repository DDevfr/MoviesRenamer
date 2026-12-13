namespace MoviesRenamer.Core;

internal static class MediaInfoPathHelper
{
    /// <summary>
    /// Sur Linux, l'ouverture native de MediaInfo échoue silencieusement (handle 0) dès que le
    /// chemin contient un caractère non-ASCII (accents). On contourne le problème en ouvrant un
    /// lien symbolique temporaire au nom 100% ASCII pointant vers le fichier réel.
    /// </summary>
    public static string GetSafePath(string path, out string? tempSymlinkPath)
    {
        tempSymlinkPath = null;

        if (!OperatingSystem.IsLinux() || path.All(c => c < 128))
            return path;

        var candidatePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}{Path.GetExtension(path)}");

        try
        {
            File.CreateSymbolicLink(candidatePath, path);
            tempSymlinkPath = candidatePath;
            return candidatePath;
        }
        catch
        {
            return path;
        }
    }
}
