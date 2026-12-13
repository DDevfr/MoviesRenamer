using System.Runtime.InteropServices;
using MoviesRenamer.Core.Interfaces;

namespace MoviesRenamer.Core;

public class ConfigProvider : IConfigProvider
{
    public virtual string GetAppSettingsPath()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return GetLinuxAppSettingsPath();
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return GetWindowsAppSettingsPath();
        }

        return GetDefaultAppSettingsPath();
    }

    protected virtual string GetLinuxAppSettingsPath()
    {
        var configDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), 
            ".config", "MoviesRenamer");
            
        if (!Directory.Exists(configDir))
            Directory.CreateDirectory(configDir);

        return Path.Combine(configDir, "AppSettings.json");
    }

    protected virtual string GetWindowsAppSettingsPath()
    {
        var appDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), 
            "MoviesRenamer");
            
        if (!Directory.Exists(appDir))
            Directory.CreateDirectory(appDir);

        return Path.Combine(appDir, "AppSettings.json");
    }

    protected virtual string GetDefaultAppSettingsPath()
    {
        var appDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), 
            "MoviesRenamer");
            
        if (!Directory.Exists(appDir))
            Directory.CreateDirectory(appDir);

        return Path.Combine(appDir, "AppSettings.json");
    }
}