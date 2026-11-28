namespace Veil.Core;

/// Helpers for the site lists in Settings (notifications, keep-running sites).
public static class BackgroundSites
{
    public static bool Matches(string host, IEnumerable<string> list)
    {
        var h = (host ?? "").ToLowerInvariant();
        if (h.Length == 0 || list == null) return false;
        foreach (var raw in list)
        {
            var d = (raw ?? "").Trim().ToLowerInvariant();
            if (d.Length > 0 && (h == d || h.EndsWith("." + d))) return true;
        }
        return false;
    }

    public static bool SameSite(string a, string b)
    {
        a = (a ?? "").ToLowerInvariant();
        b = (b ?? "").ToLowerInvariant();
        if (a.Length == 0 || b.Length == 0) return false;
        return a == b || a.EndsWith("." + b) || b.EndsWith("." + a);
    }

    /// A page that was just asked for (for example the Discord shortcut) only reloads when it is a specific address.
    public static bool NeedsNavigation(string currentUrl, string url)
    {
        try
        {
            var p = new Uri(url).AbsolutePath;
            if (p.Length == 0 || p == "/" || p == "/app") return false;
        }
        catch { }
        return currentUrl != url;
    }
}
