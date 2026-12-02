using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Veil.Core;

namespace Veil;

static class Theme
{
    // dark accent, light accent (same colours as the start page and settings)
    static readonly Dictionary<string, (string dark, string light)> Accents = new()
    {
        ["snow"] = ("#6ec1ff", "#2b8de0"), ["mist"] = ("#8fb3c9", "#3d6c8a"), ["coral"] = ("#f0907d", "#c4503a"), ["mint"] = ("#6fd0a8", "#26896a"),
        ["violet"] = ("#ab94f5", "#6f52c9"), ["amber"] = ("#e8b058", "#a8700f"), ["pink"] = ("#f48fbe", "#be3c78"),
        ["sky"] = ("#64b5f6", "#1976d2"), ["lime"] = ("#aad65c", "#628c14"), ["crimson"] = ("#e8646e", "#b02838"),
    };

    // Browser themes (hue, saturation), same table as the Mac version.
    static readonly Dictionary<string, (double hue, double sat)> Hues = new()
    {
        ["midnight"] = (222, 0.60), ["forest"] = (140, 0.45), ["rose"] = (340, 0.50), ["sunset"] = (18, 0.62), ["grape"] = (272, 0.50),
        ["ocean"] = (190, 0.58), ["mocha"] = (28, 0.35), ["mint"] = (160, 0.48), ["graphite"] = (220, 0.0),
    };

    /// Colour of the tab bar / toolbar; the Windows title bar is painted the same colour.
    public static Color ChromeColor = Color.FromRgb(19, 20, 23);

    static Color Rgb(int r, int g, int b) => Color.FromRgb((byte)r, (byte)g, (byte)b);
    static Color Alpha(int a, int v) => Color.FromArgb((byte)a, (byte)v, (byte)v, (byte)v);
    static Brush Solid(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    static Color HexColor(string h) => (Color)ColorConverter.ConvertFromString(h);

    static Color Hsb(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360 / 60.0;
        int i = (int)Math.Floor(h);
        double f = h - i;
        double p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
        double r, g, b;
        switch (i)
        {
            case 0: r = v; g = t; b = p; break;
            case 1: r = q; g = v; b = p; break;
            case 2: r = p; g = v; b = t; break;
            case 3: r = p; g = q; b = v; break;
            case 4: r = t; g = p; b = v; break;
            default: r = v; g = p; b = q; break;
        }
        return Rgb((int)Math.Round(r * 255), (int)Math.Round(g * 255), (int)Math.Round(b * 255));
    }

    public static bool IsDark()
    {
        var t = Services.Settings.Str("theme");
        if (t == "light") return false;
        if (t != "system") return true;
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return !(k?.GetValue("AppsUseLightTheme") is int v && v == 1);
        }
        catch { return true; }
    }

    static string lastThemeKey;

    public static void Apply()
    {
        bool dark = IsDark();
        var themeKey = dark + "|" + Services.Settings.Str("browserTheme") + "|" + Services.Settings.Str("accent");
        if (themeKey == lastThemeKey) return;
        lastThemeKey = themeKey;
        var r = Application.Current.Resources;

        Color chrome, field, tab, back;
        var themeName = Services.Settings.Str("browserTheme") ?? "";
        if (Hues.TryGetValue(themeName, out var hs))
        {
            if (dark) { chrome = Hsb(hs.hue, hs.sat, 0.16); field = Hsb(hs.hue, hs.sat * 0.9, 0.23); tab = Hsb(hs.hue, hs.sat * 0.8, 0.31); back = Hsb(hs.hue, hs.sat, 0.14); }
            else { chrome = Hsb(hs.hue, hs.sat * 0.28, 0.93); field = Hsb(hs.hue, hs.sat * 0.10, 0.99); tab = Colors.White; back = Hsb(hs.hue, hs.sat * 0.20, 0.96); }
        }
        else if (themeName == "black")
        {
            if (dark) { chrome = Rgb(10, 10, 11); field = Rgb(26, 26, 29); tab = Rgb(40, 40, 45); back = Rgb(10, 10, 11); }
            else { chrome = Rgb(232, 232, 228); field = Rgb(250, 250, 248); tab = Colors.White; back = Rgb(244, 244, 241); }
        }
        else if (themeName == "snowflake")
        {
            if (dark) { chrome = Rgb(35, 59, 84); field = Rgb(48, 78, 108); tab = Rgb(66, 104, 140); back = Rgb(16, 30, 44); }
            else { chrome = Rgb(194, 223, 245); field = Rgb(234, 245, 253); tab = Colors.White; back = Rgb(221, 238, 250); }
        }
        else
        {
            // "default": plain gray
            if (dark) { chrome = Rgb(61, 62, 67); field = Rgb(75, 76, 82); tab = Rgb(94, 95, 102); back = Rgb(26, 26, 28); }
            else { chrome = Rgb(221, 222, 225); field = Rgb(239, 239, 241); tab = Colors.White; back = Rgb(232, 232, 235); }
        }
        ChromeColor = chrome;

        r["Bg"] = Solid(back);
        r["Bar"] = Solid(chrome);
        r["Field"] = Solid(field);
        r["TabActive"] = Solid(tab);
        r["Text"] = Solid(dark ? Rgb(236, 236, 240) : Rgb(27, 27, 31));
        r["Mute"] = Solid(dark ? Rgb(154, 154, 166) : Rgb(102, 102, 111));
        r["Line"] = Solid(dark ? Alpha(0x2B, 255) : Alpha(0x2B, 0));
        r["TabClear"] = Brushes.Transparent;
        r["TabIdle"] = Brushes.Transparent;
        r["TabHover"] = Solid(dark ? Alpha(0x0E, 255) : Alpha(0x0D, 0));
        r["TabSelBorder"] = Solid(dark ? Alpha(0x24, 255) : Alpha(0x24, 0));
        r["TabIdleBorder"] = Solid(dark ? Alpha(0x10, 255) : Alpha(0x12, 0));
        var accent = Accents.TryGetValue(Services.Settings.Str("accent") ?? "", out var a) ? a : Accents["snow"];
        r["Accent"] = Solid(HexColor(dark ? accent.dark : accent.light));
    }
}

public sealed partial class MainWindow : Window
{
    public static MainWindow Current;

    sealed class Parts { public Image Fav; public TextBlock Title; public Button Audio, Close; }

    static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    static readonly ControlTemplate FlatTemplate = (ControlTemplate)XamlReader.Parse(
        "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
        "<Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}'>" +
        "<ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>" +
        "<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#33888888'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");

    readonly List<BrowserTab> tabs = new();
    readonly Stack<string> closed = new();
    BrowserTab active;
    readonly string startupUrl;

    readonly Grid content = new();
    readonly StackPanel tabStrip = new();
    readonly ScrollViewer tabScroll = new();
    readonly DockPanel tabArea = new();
    readonly Border topWrap = new(), sideWrap = new();
    readonly Button newTabBtn;
    readonly TextBox address = new();
    Button backB, fwdB, reloadB, starB, shieldB, dlB, menuB;
    readonly StackPanel bookmarksBar = new();
    readonly Border bookmarksWrap = new();
    readonly Grid chrome = new();
    readonly Grid rootGrid = new();
    readonly Grid captionRow = new();
    bool servicesPending;
    System.Windows.Shell.WindowChrome captionChrome;
    bool fullscreen; WindowState prevState; WindowStyle prevStyle;

    public MainWindow(string startUrl)
    {
        Current = this;
        startupUrl = startUrl;
        Title = "Snowflake";
        MinWidth = 520; MinHeight = 360;
        Theme.Apply();
        SetResourceReference(BackgroundProperty, "Bg");

        newTabBtn = Btn("\uE710", "New tab (Ctrl+T)", () => NewTab());
        newTabBtn.Margin = new Thickness(2, 0, 0, 4);
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(newTabBtn, true);
        tabScroll.Content = tabStrip;
        tabScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        tabScroll.SizeChanged += (_, __) => FitTabs();
        tabScroll.PreviewMouseWheel += (s, e) =>
        {
            if (Services.Settings.Bool("verticalTabs")) return;
            tabScroll.ScrollToHorizontalOffset(tabScroll.HorizontalOffset - e.Delta);
            e.Handled = true;
        };
        tabArea.Children.Add(tabScroll);

        // columns: [side tabs] [main]
        rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        sideWrap.Width = 210; sideWrap.Padding = new Thickness(4);
        sideWrap.SetResourceReference(Border.BackgroundProperty, "Bar");
        Grid.SetColumn(sideWrap, 0);
        rootGrid.Children.Add(sideWrap);

        for (int i = 0; i < 5; i++) chrome.RowDefinitions.Add(new RowDefinition { Height = i == 4 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
        Grid.SetColumn(chrome, 1);
        rootGrid.Children.Add(chrome);

        topWrap.Padding = new Thickness(8, 6, 8, 0);
        topWrap.SetResourceReference(Border.BackgroundProperty, "Bar");
        // Title bar: tabs on the left, window buttons in the corner (like Chrome). The system title bar is switched off.
        captionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        captionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        captionRow.SetResourceReference(Panel.BackgroundProperty, "Bar");
        Grid.SetColumn(topWrap, 0);
        captionRow.Children.Add(topWrap);
        var winButtons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(winButtons, true);
        winButtons.Children.Add(CaptionButton("\uE921", "Minimize", () => WindowState = WindowState.Minimized, false, false));
        winButtons.Children.Add(CaptionButton("\uE922", "Maximize", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized, false, true));
        winButtons.Children.Add(CaptionButton("\uE8BB", "Close", () => Close(), true, false));
        Grid.SetColumn(winButtons, 1);
        captionRow.Children.Add(winButtons);
        Grid.SetRow(captionRow, 0); chrome.Children.Add(captionRow);
        captionChrome = new System.Windows.Shell.WindowChrome
        {
            CaptionHeight = 42, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0),
            UseAeroCaptionButtons = false, CornerRadius = new CornerRadius(0),
        };
        System.Windows.Shell.WindowChrome.SetWindowChrome(this, captionChrome);
        StateChanged += (s, e) =>
        {
            UpdateCaptionButtons();
            Dispatcher.BeginInvoke(new Action(FixMaximizedInset), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        };
        SizeChanged += (s, e) => FixMaximizedInset();

        var toolbar = BuildToolbar();
        Grid.SetRow(toolbar, 1); chrome.Children.Add(toolbar);
        InitSuggestions();

        bookmarksWrap.Child = new ScrollViewer { Content = bookmarksBar, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        bookmarksBar.Orientation = Orientation.Horizontal;
        bookmarksWrap.Padding = new Thickness(6, 0, 6, 4);
        bookmarksWrap.SetResourceReference(Border.BackgroundProperty, "Bar");
        Grid.SetRow(bookmarksWrap, 2); chrome.Children.Add(bookmarksWrap);

        var findRow = BuildFindBar();
        Grid.SetRow(findRow, 3); chrome.Children.Add(findRow);
        InitSplitLayout();
        Grid.SetRow(content, 4); chrome.Children.Add(content);
        Content = rootGrid;

        PreviewKeyDown += (s, e) =>
        {
            var k = e.Key == Key.System ? e.SystemKey : e.Key;
            var m = Keyboard.Modifiers;
            if (HandleShortcut(k, m.HasFlag(ModifierKeys.Control), m.HasFlag(ModifierKeys.Shift), m.HasFlag(ModifierKeys.Alt))) e.Handled = true;
        };
        Services.Changed += () =>
        {
            if (servicesPending) return;
            servicesPending = true;
            Dispatcher.BeginInvoke(new Action(() => { servicesPending = false; OnServicesChanged(); }));
        };
        SourceInitialized += (s, e) => ApplyTitleBar();
        PreviewMouseMove += (s, e) => OnTabDragMove(e);
        PreviewMouseLeftButtonUp += (s, e) => EndTabDrag();
        PreviewMouseDown += (s, e) =>
        {
            if (!Services.Settings.Bool("mouseNavButtons")) return;
            if (e.ChangedButton == MouseButton.XButton1) { active?.GoBack(); e.Handled = true; }
            else if (e.ChangedButton == MouseButton.XButton2) { active?.GoForward(); e.Handled = true; }
        };
        idleTimer.Tick += (_, __) => DiscardIdleTabs();
        idleTimer.Start();
        cookieTimer.Tick += (_, __) => _ = KeepSessionCookiesAsync();
        cookieTimer.Start();
        Loaded += async (s, e) => await StartAsync();
        Closing += OnClosing;
    }

    // ---------- startup ----------
    async Task StartAsync()
    {
        try { await Services.InitEnvAsync(); }
        catch (Exception ex)
        {
            if (MessageBox.Show("Snowflake could not start its browser engine.\n\n" + ex.Message +
                                "\n\nIf this says the Microsoft WebView2 Runtime is missing, install it. Open the download page?", "Snowflake", MessageBoxButton.YesNo, MessageBoxImage.Error) == MessageBoxResult.Yes)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/") { UseShellExecute = true });
            Close();
            return;
        }
        _ = Services.Blocker.RebuildAsync();
        Services.Downloads.Started += () => Dispatcher.BeginInvoke(new Action(() =>
        {
            if (Services.Settings.Bool("openDownloadsOnStart")) OpenInternal("veil://downloads");
        }));
        var w = Services.Window.Value;
        if (Services.Settings.Bool("rememberWindow") && !double.IsNaN(w.Left))
        {
            Left = w.Left; Top = w.Top; Width = w.Width; Height = w.Height;
            if (w.Maximized) WindowState = WindowState.Maximized;
        }
        var sess = Services.Session.Value;
        if (Services.Settings.Bool("restoreSession") && sess.Tabs.Count > 0)
        {
            foreach (var st in sess.Tabs) { var t = NewTab(st.Url, false, false); t.Title = st.Title ?? ""; }
            Activate(tabs[Math.Max(0, Math.Min(sess.Active, tabs.Count - 1))]);
        }
        else NewTab(UrlResolver.NewTab);
        if (!string.IsNullOrWhiteSpace(startupUrl)) OpenExternal(startupUrl);
        OnServicesChanged();
        if (Services.Settings.Str("cookieMode") == "all") _ = PurgeCookiesAsync();
        Services.Blocker.MaybeAutoUpdate();
        OfferLists();
    }

    void OfferLists()
    {
        if (Services.Settings.Bool("didOfferLists")) return;
        Services.Settings.Set("didOfferLists", System.Text.Json.Nodes.JsonValue.Create(true));
        var r = MessageBox.Show("Snowflake can block ads and trackers using the public EasyList / uBlock Origin filter lists.\n\n" +
            "Downloading them contacts easylist.to and ublockorigin.github.io (no cookies, no identifiers). A small built-in list works offline.\n\n" +
            "Download the lists now?", "Snowflake", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (r == MessageBoxResult.Yes) _ = Services.Blocker.DownloadListsAsync();
    }

    async Task PurgeCookiesAsync()
    {
        try
        {
            var deadline = DateTime.UtcNow.AddSeconds(15);
            CoreWebView2 core;
            while ((core = PersistentCore()) == null && DateTime.UtcNow < deadline) await Task.Delay(300);
            if (core == null) return;
            var keep = Services.Settings.List("cookieExceptions").Select(x => x.Trim().ToLowerInvariant()).Where(x => x.Length > 0).ToList();
            foreach (var c in await core.CookieManager.GetCookiesAsync(null))
            {
                var d = c.Domain.TrimStart('.').ToLowerInvariant();
                if (!keep.Any(k => d == k || d.EndsWith("." + k))) core.CookieManager.DeleteCookie(c);
            }
        }
        catch { }
    }

    public void OpenExternal(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) { Activate_Window(); return; }
        var resolved = UrlResolver.Resolve(url, SearchEngines.Template(Services.Settings.Str("searchEngine")));
        NewTab(resolved);
        Activate_Window();
    }
    void Activate_Window()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        base.Activate();
    }

    public CoreWebView2 PersistentCore() =>
        (active != null && !active.IsPrivate && active.Core != null ? active : tabs.FirstOrDefault(t => !t.IsPrivate && t.Core != null))?.Core;

    // ---------- toolbar ----------
    Button Btn(string glyph, string tip, Action click, double size = 14)
    {
        var b = new Button
        {
            Content = glyph, FontFamily = IconFont, FontSize = size, Width = 32, Height = 30, Template = FlatTemplate,
            Background = Brushes.Transparent, BorderThickness = new Thickness(0), ToolTip = tip, Focusable = false,
            Margin = new Thickness(1, 0, 1, 0), Padding = new Thickness(0),
        };
        b.SetResourceReference(Control.ForegroundProperty, "Text");
        b.Click += (_, __) => click();
        return b;
    }

    UIElement BuildToolbar()
    {
        backB = Btn("\uE72B", "Back (Alt+Left)", () => active?.GoBack());
        fwdB = Btn("\uE72A", "Forward (Alt+Right)", () => active?.GoForward());
        reloadB = Btn("\uE72C", "Reload (Ctrl+R)", () => { if (active != null) { if (active.Loading) active.Stop(); else active.Reload(); } });
        starB = Btn("\uE734", "Bookmark this page (Ctrl+D)", ToggleBookmark);
        shieldB = Btn("🛡", "Blocking for this site", ToggleShield, 13); shieldB.FontFamily = new FontFamily("Segoe UI Emoji");
        dlB = Btn("\uE896", "Downloads (Ctrl+J)", () => ShowDownloadsMenu());
        menuB = Btn("\uE712", "Menu", () => ShowMainMenu());

        address.BorderThickness = new Thickness(0);
        address.Background = Brushes.Transparent;
        address.VerticalContentAlignment = VerticalAlignment.Center;
        address.FontSize = 14;
        address.Padding = new Thickness(6, 0, 6, 0);
        address.SetResourceReference(Control.ForegroundProperty, "Text");
        address.SetResourceReference(TextBox.CaretBrushProperty, "Text");
        address.GotKeyboardFocus += (s, e) => address.Dispatcher.BeginInvoke(new Action(address.SelectAll));
        address.KeyDown += (s, e) =>
        {
            if (e.Key == Key.Enter)
            {
                var url = UrlResolver.Resolve(address.Text, SearchEngines.Template(Services.Settings.Str("searchEngine")));
                active?.Navigate(url);
                active?.FocusPage();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape) { UpdateChrome(true); active?.FocusPage(); e.Handled = true; }
        };
        var field = addressBox = new Border { CornerRadius = new CornerRadius(10), Height = 34, Margin = new Thickness(6, 0, 6, 0), Child = address, BorderThickness = new Thickness(1) };
        field.SetResourceReference(Border.BackgroundProperty, "Field");
        field.SetResourceReference(Border.BorderBrushProperty, "Line");

        var dock = new DockPanel { Margin = new Thickness(6, 4, 6, 6) };
        foreach (var b in new[] { backB, fwdB, reloadB }) { DockPanel.SetDock(b, Dock.Left); dock.Children.Add(b); }
        foreach (var b in new[] { menuB, dlB, shieldB, starB }) { DockPanel.SetDock(b, Dock.Right); dock.Children.Add(b); }
        dock.Children.Add(field);
        var wrap = new Border { Child = dock };
        wrap.SetResourceReference(Border.BackgroundProperty, "Bar");
        return wrap;
    }


    void ShowTabMenu(BrowserTab t)
    {
        int idx = tabs.IndexOf(t);
        VeilMenu.ShowAtMouse(new[]
        {
            MenuEntry.Item("Reload tab", () => t.Reload()),
            MenuEntry.Item("Duplicate tab", () => NewTab(t.Url, t.IsPrivate), "", t.Url.Length > 0),
            MenuEntry.Item(t.Muted ? "Unmute tab" : "Mute tab", () => t.ToggleMute()),
            MenuEntry.Item("Copy address", () => { try { Clipboard.SetText(t.DisplayUrl); } catch { } }, "", t.Url.Length > 0),
            MenuEntry.Sep(),
            MenuEntry.Item("Close tab", () => UserClose(t), "Ctrl+W"),
            MenuEntry.Item("Close other tabs", () => CloseOthers(t), "", tabs.Count > 1),
            MenuEntry.Item("Close tabs to the right", () => CloseRight(t), "", idx >= 0 && idx < tabs.Count - 1),
        });
    }

    void CloseOthers(BrowserTab keep)
    {
        foreach (var x in tabs.ToList()) if (x != keep) CloseTab(x);
        Activate(keep);
    }

    void CloseRight(BrowserTab from)
    {
        int i = tabs.IndexOf(from);
        if (i < 0) return;
        foreach (var x in tabs.Skip(i + 1).ToList()) CloseTab(x);
    }

    void ApplyTitleBar() => TitleBar.Apply(this, Theme.ChromeColor, Theme.IsDark());

    /// Tabs share the strip like on the Mac: they shrink to fit instead of scrolling out of sight.
    /// The "+" sits right after the last tab. When the tabs fill the whole bar it is pinned to the right edge so it never scrolls away.
    void PlaceNewTabButton(bool pinned)
    {
        if (Services.Settings.Bool("verticalTabs")) return;
        if (pinned)
        {
            if (newTabBtn.Parent == tabArea) return;
            (newTabBtn.Parent as Panel)?.Children.Remove(newTabBtn);
            DockPanel.SetDock(newTabBtn, Dock.Right);
            tabArea.Children.Insert(0, newTabBtn);
        }
        else
        {
            if (newTabBtn.Parent == tabStrip) return;
            (newTabBtn.Parent as Panel)?.Children.Remove(newTabBtn);
            tabStrip.Children.Add(newTabBtn);
        }
    }

    void FitTabs()
    {
        bool vert = Services.Settings.Bool("verticalTabs");
        double max = Services.Settings.Str("tabWidth") switch { "compact" => 150, "wide" => 280, _ => 210 };
        double avail = tabScroll.ActualWidth > 80 ? tabScroll.ActualWidth - 44 : max * Math.Max(1, tabs.Count);
        double per = Math.Max(52, Math.Min(max, avail / Math.Max(1, tabs.Count) - 4));
        foreach (var t in tabs)
        {
            if (t.Header == null || !(t.Header.Tag is Parts p)) continue;
            double w = per;
            if (per < 70 && t == active) w = 70;                       // the selected tab always keeps room for its close button
            double want = vert ? double.NaN : w;
            bool same = (double.IsNaN(want) && double.IsNaN(t.Header.Width)) || (!double.IsNaN(want) && !double.IsNaN(t.Header.Width) && Math.Abs(t.Header.Width - want) < 0.5);
            if (same && p.Title.Visibility == (!vert && w < 92 ? Visibility.Collapsed : Visibility.Visible)) continue;
            t.Header.Width = want;
            t.Header.HorizontalAlignment = HorizontalAlignment.Stretch;
            p.Title.Visibility = !vert && w < 92 ? Visibility.Collapsed : Visibility.Visible;   // very narrow tabs show just the icon
            StyleHeader(t);
        }
        PlaceNewTabButton(!vert && tabs.Count * (per + 4) > tabScroll.ActualWidth - 8 && tabScroll.ActualWidth > 80);
    }

    void ToggleVertical() { Services.Settings.Set("verticalTabs", System.Text.Json.Nodes.JsonValue.Create(!Services.Settings.Bool("verticalTabs"))); Services.Notify(); }

    void ToggleBookmark()
    {
        if (active == null || !active.DisplayUrl.StartsWith("http")) return;
        if (Services.Bookmarks.Contains(active.Url)) Services.Bookmarks.Remove(active.Url);
        else Services.Bookmarks.Add(active.Url, active.Title);
        Services.Notify();
    }

    void ToggleShield()
    {
        var host = active == null ? "" : UrlResolver.HostOf(active.Url);
        if (host.Length == 0 || !active.Url.StartsWith("http")) return;
        if (Services.Allowlist.Contains(host)) Services.Allowlist.Remove(host); else Services.Allowlist.Add(host);
        Services.Notify();
        active.Reload();
    }

    // ---------- tabs ----------
    public void OpenInternal(string url)
    {
        var existing = tabs.FirstOrDefault(t => t.Url == url && !t.IsPrivate);
        if (existing != null) { Activate(existing); return; }
        if (active != null && active.Url == UrlResolver.NewTab) active.Navigate(url); else NewTab(url);
    }

    public BrowserTab NewTab(string url = null, bool isPrivate = false, bool activate = true, BrowserTab opener = null)
    {
        if (!string.IsNullOrEmpty(url) && !isPrivate && heldTabs.Count > 0)
        {
            var held = TakeHeld(url);
            if (held != null)
            {
                int hidx = tabs.Count;
                if (opener != null && tabs.Contains(opener) && Services.Settings.Bool("linkTabsNextToOpener")) hidx = tabs.IndexOf(opener) + 1;
                else if (Services.Settings.Bool("newTabNextToCurrent") && active != null && tabs.Contains(active)) hidx = tabs.IndexOf(active) + 1;
                tabs.Insert(hidx, held);
                tabStrip.Children.Insert(hidx, held.Header);
                FitTabs();
                UpdateTabBadge();
                if (BackgroundSites.NeedsNavigation(held.Url, url)) held.Navigate(url);
                Refresh(held);
                if (activate) Activate(held);
                return held;
            }
        }
        var t = new BrowserTab(this, isPrivate) { Url = url ?? UrlResolver.NewTab };
        t.PendingUrl = t.Url;
        t.Header = MakeHeader(t);
        t.Changed += () => Refresh(t);
        int idx = tabs.Count;
        if (opener != null && tabs.Contains(opener) && Services.Settings.Bool("linkTabsNextToOpener")) idx = tabs.IndexOf(opener) + 1;
        else if (Services.Settings.Bool("newTabNextToCurrent") && active != null && tabs.Contains(active)) idx = tabs.IndexOf(active) + 1;
        tabs.Insert(idx, t);
        tabStrip.Children.Insert(idx, t.Header);
        if (Services.Settings.Bool("tabAnimations")) t.Header.BeginAnimation(UIElement.OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
        FitTabs();
        UpdateTabBadge();
        Refresh(t);
        if (activate) Activate(t);
        return t;
    }

    public async Task<BrowserTab> CreatePopupTabAsync(bool priv, BrowserTab opener = null)
    {
        var t = NewTab("", priv, false, opener);
        t.IsPopup = true; t.PendingUrl = null;
        Activate(t);
        await t.EnsureCreatedAsync(content);
        return t;
    }

    public void Activate(BrowserTab t)
    {
        if (splitLeft != null && t != splitLeft && t != splitRight) { splitLeft = null; splitRight = null; }
        if (active != null) active.LastActive = DateTime.Now;
        active = t;
        t.LastActive = DateTime.Now;
        bool ready = t.Host != null;      // a brand new tab has no page yet: keep showing the old one until it does
        foreach (var x in tabs) { if (ready && x.Host != null) x.Host.Visibility = PaneVisible(x, t) ? Visibility.Visible : Visibility.Collapsed; if (x != t) StyleHeader(x); }
        Refresh(t);
        LayoutPanes();
        FitTabs();
        if (tabScroll.ScrollableWidth > 0 || tabScroll.ScrollableHeight > 0)
            Dispatcher.BeginInvoke(new Action(() => { try { t.Header?.BringIntoView(); } catch { } }), System.Windows.Threading.DispatcherPriority.Loaded);
        _ = ShowAsync(t);
        UpdateChrome(true);
        SaveSession();
    }

    async Task ShowAsync(BrowserTab t)
    {
        try { await t.EnsureCreatedAsync(content); }
        catch (Exception ex) { MessageBox.Show("Could not create a browser view:\n" + ex.Message, "Snowflake"); return; }
        if (t.Host == null) return;
        foreach (var x in tabs) { if (x.Host != null) x.Host.Visibility = PaneVisible(x, active) ? Visibility.Visible : Visibility.Collapsed; }
        LayoutPanes();
        if (active != t) return;
        if (t.Url == UrlResolver.NewTab || t.Url == "") { address.Focus(); address.SelectAll(); } else t.FocusPage();
    }

    public void CloseTab(BrowserTab t)
    {
        int i = tabs.IndexOf(t);
        if (i < 0) return;
        if (t == splitLeft || t == splitRight) { splitLeft = null; splitRight = null; }
        if (!t.IsPrivate && t.Url.StartsWith("http")) closed.Push(t.Url);
        tabs.RemoveAt(i);
        tabStrip.Children.Remove(t.Header);
        FitTabs();
        UpdateTabBadge();
        if (!TryHold(t)) t.Dispose(content);
        if (tabs.Count == 0) { Close(); return; }
        if (active == t) Activate(tabs[Math.Min(i, tabs.Count - 1)]);
        else SaveSession();
    }

    Border MakeHeader(BrowserTab t)
    {
        var p = new Parts
        {
            Fav = new Image { Width = 16, Height = 16, Margin = new Thickness(0, 0, 8, 0) },
            Title = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 },
            Audio = Btn("\uE767", "Mute / unmute tab", t.ToggleMute, 11),
            Close = Btn("\uE711", "Close tab (Ctrl+W)", () => UserClose(t), 9),
        };
        foreach (var b in new[] { p.Audio, p.Close }) { b.Width = 22; b.Height = 22; }
        p.Audio.Visibility = Visibility.Collapsed;
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(p.Title, 1); Grid.SetColumn(p.Audio, 2); Grid.SetColumn(p.Close, 3);
        g.Children.Add(p.Fav); g.Children.Add(p.Title); g.Children.Add(p.Audio); g.Children.Add(p.Close);
        var b2 = new Border
        {
            Child = g, CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 0, 4, 0), Margin = new Thickness(2, 0, 2, 4),
            Height = 32, BorderThickness = new Thickness(1), Cursor = Cursors.Hand, Tag = p,
        };
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(b2, true);
        b2.MouseLeftButtonDown += (s, e) => { Activate(t); BeginTabDrag(t, e); };
        b2.MouseDown += (s, e) => { if (e.ChangedButton == MouseButton.Middle) UserClose(t); };
        b2.MouseRightButtonUp += (s, e) => { ShowTabMenu(t); e.Handled = true; };
        b2.MouseEnter += (s, e) => { if (t != active) b2.SetResourceReference(Border.BackgroundProperty, "TabHover"); p.Close.Opacity = 1; p.Close.IsHitTestVisible = true; };
        b2.MouseLeave += (s, e) => StyleHeader(t);
        return b2;
    }

    /// Mac-style tab: soft pill with a thin border; the selected tab gets the accent colour border.
    void StyleHeader(BrowserTab t)
    {
        if (t.Header == null) return;
        var p = (Parts)t.Header.Tag;
        bool on = t == active;
        t.Header.SetResourceReference(Border.BackgroundProperty, on ? "TabActive" : "TabIdle");
        var S = Services.Settings;
        bool outlined = S.Bool("tabBorders");
        t.Header.SetResourceReference(Border.BorderBrushProperty, !outlined ? "TabClear" : (on ? "TabSelBorder" : "TabIdleBorder"));
        var shape = S.Str("tabShape");
        t.Header.CornerRadius = new CornerRadius(shape == "square" ? 3 : shape == "soft" ? 6 : 8);
        p.Title.SetResourceReference(TextBlock.ForegroundProperty, on ? "Text" : "Mute");
        bool narrow = !double.IsNaN(t.Header.Width) && t.Header.Width < 70;
        bool showClose = (on || S.Bool("alwaysShowClose") || t.Header.IsMouseOver) && !(narrow && !on);
        p.Close.Opacity = showClose ? 1 : 0;
        p.Close.IsHitTestVisible = showClose;
    }

    void Refresh(BrowserTab t)
    {
        if (t.Header == null) return;
        var p = (Parts)t.Header.Tag;
        p.Title.Text = (t.IsPrivate ? "🕶 " : "") + t.DisplayTitle;
        p.Fav.Source = t.Favicon;
        p.Audio.Content = t.Muted ? "\uE74F" : "\uE767";
        p.Audio.Visibility = (Services.Settings.Bool("audioIndicator") && t.Audible) || t.Muted ? Visibility.Visible : Visibility.Collapsed;
        StyleHeader(t);
        if (t == active) UpdateChrome(false);
        SaveSession();
    }

    void UpdateChrome(bool force)
    {
        if (active == null) return;
        var url = active.DisplayUrl;
        if (force || !address.IsKeyboardFocusWithin) address.Text = ShownAddress(url);
        backB.IsEnabled = active.CanGoBack;
        fwdB.IsEnabled = active.CanGoForward;
        reloadB.Content = active.Loading ? "\uE711" : "\uE72C";
        bool web = active.Url.StartsWith("http");
        starB.Content = web && Services.Bookmarks.Contains(active.Url) ? "\uE735" : "\uE734";
        starB.SetResourceReference(Control.ForegroundProperty, web && Services.Bookmarks.Contains(active.Url) ? "Accent" : "Text");
        var host = UrlResolver.HostOf(active.Url);
        shieldB.Opacity = web && Services.Allowlist.Contains(host) ? 0.35 : 1.0;
        Title = active.DisplayTitle + (active.IsPrivate ? " (Private)" : "") + " – Snowflake";
    }

    // ---------- settings-driven chrome ----------
    void OnServicesChanged()
    {
        Theme.Apply();
        ApplyTitleBar();
        UpdateTabBadge();
        TitleBar.SetOpacity(this, Services.Settings.Int("windowOpacity"));
        foreach (var tt in tabs) StyleHeader(tt);
        var S = Services.Settings;
        Topmost = S.Bool("alwaysOnTop");
        starB.Visibility = S.Bool("hideBookmarkButton") ? Visibility.Collapsed : Visibility.Visible;
        shieldB.Visibility = S.Bool("hideShieldButton") ? Visibility.Collapsed : Visibility.Visible;
        dlB.Visibility = S.Bool("hideDownloadsButton") ? Visibility.Collapsed : Visibility.Visible;
        try { Native.SetWindowDisplayAffinity(new WindowInteropHelper(this).Handle, S.Bool("hideFromCapture") ? 0x11u : 0u); } catch { }

        bool vert = S.Bool("verticalTabs");
        topWrap.Child = null; sideWrap.Child = null;
        tabStrip.Orientation = vert ? Orientation.Vertical : Orientation.Horizontal;
        tabScroll.HorizontalScrollBarVisibility = vert ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Hidden;
        tabScroll.VerticalScrollBarVisibility = vert ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        // The "+" button sits right after the newest tab (or on top of the list when the tabs are vertical).
        (newTabBtn.Parent as Panel)?.Children.Remove(newTabBtn);
        if (vert) { DockPanel.SetDock(newTabBtn, Dock.Top); newTabBtn.HorizontalAlignment = HorizontalAlignment.Left; tabArea.Children.Insert(0, newTabBtn); }
        else tabStrip.Children.Add(newTabBtn);
        (vert ? sideWrap : topWrap).Child = tabArea;
        sideWrap.Visibility = vert ? Visibility.Visible : Visibility.Collapsed;
        topWrap.Visibility = vert ? Visibility.Collapsed : Visibility.Visible;
        FitTabs();

        RebuildBookmarks();
        foreach (var t in tabs) { _ = t.ApplyScriptsAsync(); Refresh(t); }
        UpdateChrome(false);
    }

    // ---------- settings that need a little native help ----------
    readonly System.Windows.Threading.DispatcherTimer idleTimer = new() { Interval = TimeSpan.FromSeconds(60) };
    readonly System.Windows.Threading.DispatcherTimer cookieTimer = new() { Interval = TimeSpan.FromSeconds(45) };

    /// "Unload tabs you have not used for a while": frees the memory of idle background tabs; they reload when you click them.
    void DiscardIdleTabs()
    {
        int mins = Services.Settings.Int("discardIdleTabsMinutes");
        if (mins <= 0) return;
        foreach (var t in tabs.ToList())
        {
            if (t == active || t.Core == null || t.IsPrivate || t.IsPopup || t.Audible || t.Loading) continue;
            if ((DateTime.Now - t.LastActive).TotalMinutes < mins) continue;
            t.PendingUrl = t.Url;
            t.Dispose(content);
        }
    }

    /// "Keep me signed in across restarts": turns login (session) cookies into 30-day cookies so they survive quitting.
    async Task KeepSessionCookiesAsync()
    {
        try
        {
            if (!Services.Settings.Bool("keepSessionCookies")) return;
            var core = PersistentCore();
            if (core == null) return;
            foreach (var c in await core.CookieManager.GetCookiesAsync(null))
            {
                if (!c.IsSession) continue;
                c.Expires = DateTime.UtcNow.AddDays(30);
                core.CookieManager.AddOrUpdateCookie(c);
            }
        }
        catch { }
    }

    /// "Show tab count": number badge on the taskbar icon.
    void UpdateTabBadge()
    {
        try
        {
            if (TaskbarItemInfo == null) TaskbarItemInfo = new System.Windows.Shell.TaskbarItemInfo();
            if (!Services.Settings.Bool("dockTabCount") || tabs.Count == 0) { TaskbarItemInfo.Overlay = null; return; }
            var accent = ((SolidColorBrush)FindResource("Accent")).Color;
            bool darkAccent = (accent.R * 299 + accent.G * 587 + accent.B * 114) / 1000 < 140;
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawEllipse(new SolidColorBrush(accent), null, new Point(16, 16), 15, 15);
                var ft = new FormattedText(tabs.Count.ToString(), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"), tabs.Count > 9 ? 15 : 19, darkAccent ? Brushes.White : Brushes.Black, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawText(ft, new Point(16 - ft.Width / 2, 16 - ft.Height / 2));
            }
            var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            rtb.Freeze();
            TaskbarItemInfo.Overlay = rtb;
        }
        catch { }
    }

    readonly Dictionary<string, ImageSource> favCache = new();
    readonly HashSet<string> favTried = new();

    ImageSource FaviconFor(string host)
    {
        if (string.IsNullOrEmpty(host)) return null;
        if (favCache.TryGetValue(host, out var cached)) return cached;
        ImageSource src = null;
        var bytes = Services.LoadFavicon(host);
        if (bytes != null && bytes.Length > 0)
        {
            try
            {
                var bi = new System.Windows.Media.Imaging.BitmapImage();
                bi.BeginInit();
                bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bi.StreamSource = new MemoryStream(bytes);
                bi.EndInit();
                bi.Freeze();
                src = bi;
            }
            catch { }
        }
        if (src != null) favCache[host] = src;
        return src;
    }

    /// Bookmarks of sites that were never opened get their icon from the site's own /favicon.ico (once per site).
    async Task FetchFaviconAsync(string host)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
            var bytes = await http.GetByteArrayAsync("https://" + host + "/favicon.ico");
            if (bytes.Length < 100 || bytes.Length > 300000) return;
            var bi = new System.Windows.Media.Imaging.BitmapImage();
            bi.BeginInit();
            bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bi.StreamSource = new MemoryStream(bytes);
            bi.EndInit();                       // throws if the file is not a real image
            Services.SaveFavicon(host, bytes);  // the bar redraws with the icon
        }
        catch { }
    }

    FrameworkElement LetterIcon(string host, string title)
    {
        var t = !string.IsNullOrEmpty(host) ? host : (title ?? "");
        if (t.StartsWith("www.")) t = t.Substring(4);
        var letter = t.Length > 0 ? t.Substring(0, 1).ToUpperInvariant() : "+";
        var tb = new TextBlock { Text = letter, FontSize = 9, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
        var bd = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 6, 0), Child = tb, BorderThickness = new Thickness(1) };
        bd.SetResourceReference(Border.BorderBrushProperty, "Line");
        return bd;
    }

    void RebuildBookmarks()
    {
        bookmarksBar.Children.Clear();
        bool show = Services.Settings.Bool("showBookmarksBar") && Services.Bookmarks.All.Count > 0;
        bookmarksWrap.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show) return;
        foreach (var bm in Services.Bookmarks.All)
        {
            var title = bm.Title.Length > 22 ? bm.Title.Substring(0, 21) + "…" : bm.Title;
            var host = UrlResolver.HostOf(bm.Url);
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            var ico = FaviconFor(host);
            if (ico != null) row.Children.Add(new Image { Source = ico, Width = 16, Height = 16, Margin = new Thickness(0, 0, 6, 0) });
            else
            {
                row.Children.Add(LetterIcon(host, bm.Title));
                if (!string.IsNullOrEmpty(host) && favTried.Add(host) && bm.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) _ = FetchFaviconAsync(host);
            }
            row.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center });
            var b = new Button { Content = row, Template = FlatTemplate, Background = Brushes.Transparent, Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(1, 0, 1, 0), Focusable = false, ToolTip = bm.Url, FontSize = 12 };
            b.SetResourceReference(Control.ForegroundProperty, "Text");
            var url = bm.Url;
            b.Click += (_, __) => active?.Navigate(url);
            b.MouseDown += (s, e) => { if (e.ChangedButton == MouseButton.Middle) NewTab(url); };
            b.MouseRightButtonUp += (s, e) =>
            {
                VeilMenu.ShowAtMouse(new[] { MenuEntry.Item("Remove bookmark", () => { Services.Bookmarks.Remove(url); Services.Notify(); }) });
                e.Handled = true;
            };
            bookmarksBar.Children.Add(b);
        }
    }

    // ---------- shortcuts ----------
    public bool HandleShortcut(Key key, bool ctrl, bool shift, bool alt)
    {
        if (ctrl && alt && key == Key.H) { Panic(); return true; }
        if (HandleExtraShortcut(key, ctrl, shift, alt)) return true;
        if (ctrl && !alt)
        {
            if (key >= Key.D1 && key <= Key.D8) { int i = key - Key.D1; if (i < tabs.Count) Activate(tabs[i]); return true; }
            switch (key)
            {
                case Key.T: if (shift) ReopenClosed(); else NewTab(); return true;
                case Key.W: if (active != null) UserClose(active); return true;
                case Key.N when shift: NewTab(null, true); return true;
                case Key.L: address.Focus(); address.SelectAll(); return true;
                case Key.D: ToggleBookmark(); return true;
                case Key.R: active?.Reload(); return true;
                case Key.Tab: Cycle(shift ? -1 : 1); return true;
                case Key.PageDown: Cycle(1); return true;
                case Key.PageUp: Cycle(-1); return true;
                case Key.H: OpenInternal("veil://history"); return true;
                case Key.J: OpenInternal("veil://downloads"); return true;
                case Key.OemComma: OpenInternal("veil://settings"); return true;
                case Key.OemPipe when shift: ToggleVertical(); return true;
                case Key.D9: if (tabs.Count > 0) Activate(tabs[^1]); return true;
            }
            return false;
        }
        if (alt && !ctrl)
        {
            switch (key)
            {
                case Key.Left: active?.GoBack(); return true;
                case Key.Right: active?.GoForward(); return true;
                case Key.D: address.Focus(); address.SelectAll(); return true;
            }
            return false;
        }
        switch (key)
        {
            case Key.F5: active?.Reload(); return true;
            case Key.F6: address.Focus(); address.SelectAll(); return true;
            case Key.F11: SetFullscreen(!fullscreen); return true;
        }
        return false;
    }

    void Cycle(int d)
    {
        if (tabs.Count == 0 || active == null) return;
        Activate(tabs[(tabs.IndexOf(active) + d + tabs.Count) % tabs.Count]);
    }

    void ReopenClosed() { if (closed.Count > 0) NewTab(closed.Pop()); }

    void Panic()
    {
        foreach (var t in tabs) t.SetMuted(true);
        WindowState = WindowState.Minimized;
    }

    public void SetFullscreen(bool on)
    {
        if (on == fullscreen) return;
        fullscreen = on;
        if (on)
        {
            prevState = WindowState; prevStyle = WindowStyle;
            System.Windows.Shell.WindowChrome.SetWindowChrome(this, null);
            rootGrid.Margin = new Thickness(0);
            WindowStyle = WindowStyle.None; WindowState = WindowState.Normal; WindowState = WindowState.Maximized;
            captionRow.Visibility = sideWrap.Visibility = Visibility.Collapsed;
            chrome.RowDefinitions[1].Height = new GridLength(0);
            bookmarksWrap.Visibility = Visibility.Collapsed;
        }
        else
        {
            WindowStyle = prevStyle; WindowState = prevState;
            System.Windows.Shell.WindowChrome.SetWindowChrome(this, captionChrome);
            captionRow.Visibility = Visibility.Visible;
            chrome.RowDefinitions[1].Height = GridLength.Auto;
            OnServicesChanged();
            Dispatcher.BeginInvoke(new Action(FixMaximizedInset), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }
    }

    // ---------- persistence ----------
    System.Windows.Threading.DispatcherTimer sessionTimer;

    void SaveSession()
    {
        if (sessionTimer == null)
        {
            sessionTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
            sessionTimer.Tick += (s, e) => { sessionTimer.Stop(); DoSaveSession(); };
        }
        sessionTimer.Stop();
        sessionTimer.Start();
    }

    void DoSaveSession()
    {
        if (tabs.Count == 0) return;
        var s = new SessionState();
        foreach (var t in tabs.Where(t => !t.IsPrivate && t.Url.Length > 0))
        {
            if (t == active) s.Active = s.Tabs.Count;
            s.Tabs.Add(new SavedTab { Url = t.Url, Title = t.Title });
        }
        Services.Session.Value = s;
    }

    void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        if (Services.Settings.Bool("confirmCloseWindow") || (Services.Settings.Bool("confirmQuit")))
            if (MessageBox.Show("Close Snowflake?", "Snowflake", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) { e.Cancel = true; return; }
        if (Services.Downloads.HasActive &&
            MessageBox.Show("A download is still running. Quit anyway?", "Snowflake", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) { e.Cancel = true; return; }
        DoSaveSession();
        var rb = RestoreBounds;
        Services.Window.Value = new WindowBounds { Left = rb.Left, Top = rb.Top, Width = rb.Width, Height = rb.Height, Maximized = WindowState == WindowState.Maximized };
        if (Services.Settings.Bool("clearHistoryOnQuit")) Services.History.Clear();
        Services.FlushAll();
    }
}
