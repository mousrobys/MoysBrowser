namespace MoysBrowser;

public class SearchEngine
{
    public string Name { get; }
    public string SearchUrl { get; }   // contains {q}
    public string HomeUrl { get; }
    public string Color { get; }

    public SearchEngine(string name, string searchUrl, string homeUrl, string color)
    {
        Name = name;
        SearchUrl = searchUrl;
        HomeUrl = homeUrl;
        Color = color;
    }

    public string BuildQuery(string q) => SearchUrl.Replace("{q}", Uri.EscapeDataString(q));
}

public static class SearchEngines
{
    // Real, user-selectable search engines. Default is Google.
    public static readonly List<SearchEngine> All = new()
    {
        new SearchEngine("Google", "https://www.google.com/search?q={q}", "https://www.google.com/", "#4f9dff"),
        new SearchEngine("Yandex", "https://yandex.com/search/?text={q}", "https://yandex.com/", "#ff2d55"),
        new SearchEngine("Bing", "https://www.bing.com/search?q={q}", "https://www.bing.com/", "#19c37d"),
        new SearchEngine("DuckDuckGo", "https://duckduckgo.com/?q={q}", "https://duckduckgo.com/", "#ffcc00"),
        new SearchEngine("Brave", "https://search.brave.com/search?q={q}", "https://search.brave.com/", "#fb542b"),
    };

    public static SearchEngine Get(string name) => All.FirstOrDefault(e => e.Name == name) ?? All[0];
    public static SearchEngine Default => All[0];
}
