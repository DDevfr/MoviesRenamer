using System.Reflection;

namespace MoviesRenamer.Core;

public static class ApplicationInfo
{
    public static string GetWindowTitle()
    {
        var assemblyName = Assembly.GetEntryAssembly()?.GetName();
        return $"{assemblyName?.Name} {assemblyName?.Version}";
    }
}
