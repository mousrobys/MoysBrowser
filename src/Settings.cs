using System.Text.Json;

namespace MoysBrowser;

public class Bookmark
{
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
}

public class HistoryItem
{
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime When { get; set; }
}

public class CustomSite
{
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public string Icon { get; set; } = "";
}

public class DownloadInfo
{
    public string FileName { get; set; } = "";
    public string Url { get; set; } = "";
    public long Size { get; set; }
    public long Received { get; set; }
    public bool Completed { get; set; }
    public DateTime When { get; set; }
}

public class AppSettings
{
    public string SearchEngine { get; set; } = "Google";
    public string Accent { get; set; } = "#19c37d";
    public bool GameMode { get; set; } = false;
    public bool EcoMode { get; set; } = false;
    public bool AdBlock { get; set; } = false;
    public bool SidebarVisible { get; set; } = true;
    public bool VpnDemo { get; set; } = false;
    public bool ShowFps { get; set; } = false;
    public bool RunOnStartup { get; set; } = false;
    public string HomePage { get; set; } = "start";
    public string BackgroundColor { get; set; } = "#0a0a0c";
    public bool DarkModeAllSites { get; set; } = false;
    public int WindowLeft { get; set; } = -1;
    public int WindowTop { get; set; } = -1;
    public int WindowWidth { get; set; } = -1;
    public int WindowHeight { get; set; } = -1;
    public bool WindowMax { get; set; } = false;
    public List<Bookmark> Bookmarks { get; set; } = new();
    public List<HistoryItem> History { get; set; } = new();
    public List<CustomSite> CustomSites { get; set; } = new();
    public List<DownloadInfo> Downloads { get; set; } = new();

    private static readonly string FilePath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoysBrowser", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath));
                if (s != null) return s;
            }
        }
        catch { }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(FilePath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}
