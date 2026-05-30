using System.Runtime.InteropServices;

namespace Image2Client.Core.Configuration;

public sealed class AppPaths
{
    public AppPaths(string configDirectory)
    {
        ConfigDirectory = configDirectory;
        ConfigFile = Path.Combine(ConfigDirectory, "config.json");
        HistoryDirectory = Path.Combine(ConfigDirectory, "history");
    }

    public string ConfigDirectory { get; }
    public string ConfigFile { get; }
    public string HistoryDirectory { get; }

    public static AppPaths CreateDefault()
    {
        var overrideDirectory = Environment.GetEnvironmentVariable("IMAGE2CLIENT_CONFIG_DIR");
        if (!string.IsNullOrWhiteSpace(overrideDirectory))
        {
            return new AppPaths(overrideDirectory);
        }

        string root;
        if (OperatingSystem.IsWindows())
        {
            root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        }
        else if (OperatingSystem.IsMacOS())
        {
            root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library",
                "Application Support");
        }
        else
        {
            root = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME")
                   ?? Path.Combine(
                       Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                       ".config");
        }

        return new AppPaths(Path.Combine(root, "Image2Client"));
    }

    public static string ExecutableName =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "Image2Client.exe" : "Image2Client";
}
