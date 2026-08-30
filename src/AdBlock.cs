using System.Text.RegularExpressions;

namespace MoysBrowser;

public static class AdBlock
{
    // Conservative blocklist of common ad / tracker hosts. The toggle is OFF by default
    // so sites never break unexpectedly; enable it from the sidebar / settings.
    private static readonly HashSet<string> Hosts = new()
    {
        "googlesyndication.com", "doubleclick.net", "googleadservices.com", "google-analytics.com",
        "adservice.google.com", "pubads.g.doubleclick.net", "adsystem.com", "ads.yahoo.com",
        "adnxs.com", "rubiconproject.com", "pubmatic.com", "criteo.com", "taboola.com",
        "outbrain.com", "scorecardresearch.com", "hotjar.com", "fullstory.com", "mixpanel.com",
        "segment.io", "segment.com", "analytics.tiktok.com", "facebook.net", "connect.facebook.net",
        "adsrvr.org", "casalemedia.com", "spotx.tv", "yieldmo.com", "districtm.net", "serving-sys.com",
        "moatads.com", "adsafeprotected.com", "bounceexchange.com", "criteo.net", "adsco.re",
        "adform.net", "smartadserver.com", "openx.net", "liverail.com", "innovid.com", "free-counter.co.uk"
    };

    private static readonly Regex HostRe = new(@"^https?://([^/]+)/", RegexOptions.IgnoreCase);

    public static bool IsBlocked(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        var m = HostRe.Match(url);
        if (!m.Success) return false;
        var host = m.Groups[1].Value;
        // match exact or subdomain of a blocked host
        foreach (var h in Hosts)
        {
            if (host == h || host.EndsWith("." + h, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
