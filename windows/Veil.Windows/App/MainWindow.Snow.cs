using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Veil.Core;

namespace Veil;

/// Snowflake extras: undo bar after closing a tab, tab dragging, sites that keep running in the background,
/// and pages that go fullscreen.
public sealed partial class MainWindow
{
    // ---------------- closing tabs: protection and undo bar ----------------
    Popup undoPopup;
    Border undoCard;
    TextBlock undoText;
    DispatcherTimer undoTimer;
    DateTime lastUserClose = DateTime.MinValue;

    /// Closing a tab because the person asked to (button, middle click, Ctrl+W).
    public void UserClose(BrowserTab t)
    {
        bool protect = Services.Settings.Bool("protectTabClose");
        if (protect)
        {
            if ((DateTime.Now - lastUserClose).TotalMilliseconds < 250) return;      // a double click must not close the next tab too
            if (t.Audible && !t.Muted &&
                MessageBox.Show("This tab is playing sound. Close it anyway?", "Snowflake", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        }
        lastUserClose = DateTime.Now;
        string title = t.Title;
        bool worthUndo = !t.IsPrivate && t.Url != null && t.Url.StartsWith("http");
        CloseTab(t);
        if (protect && worthUndo && tabs.Count > 0) ShowUndoToast(title);
    }

    void ShowUndoToast(string title)
    {
        if (undoPopup == null)
        {
            undoText = new TextBlock { FontFamily = SuggestFont, FontSize = 12, MaxWidth = 340, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            undoText.SetResourceReference(TextBlock.ForegroundProperty, "Text");
            var undo = new TextBlock { Text = "Undo", FontFamily = SuggestFont, FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(16, 0, 0, 0), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center };
            undo.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
            undo.MouseLeftButtonUp += (s, e) => { HideUndoToast(); ReopenClosed(); };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(undoText);
            row.Children.Add(undo);
            undoCard = new Border
            {
                CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Padding = new Thickness(14, 8, 14, 8), Child = row, Margin = new Thickness(12),
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Direction = 270, Opacity = 0.35, Color = Colors.Black },
            };
            undoCard.SetResourceReference(Border.BackgroundProperty, "Field");
            undoCard.SetResourceReference(Border.BorderBrushProperty, "Line");
            undoPopup = new Popup { AllowsTransparency = true, StaysOpen = true, Placement = PlacementMode.Relative, PlacementTarget = content, Child = undoCard, PopupAnimation = PopupAnimation.Fade };
            undoTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            undoTimer.Tick += (s, e) => HideUndoToast();
        }
        var name = string.IsNullOrEmpty(title) ? "tab" : (title.Length > 40 ? title.Substring(0, 39) + "…" : title);
        undoText.Text = "Closed “" + name + "”";
        undoCard.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        undoPopup.HorizontalOffset = Math.Max(0, (content.ActualWidth - undoCard.DesiredSize.Width) / 2);
        undoPopup.VerticalOffset = Math.Max(0, content.ActualHeight - undoCard.DesiredSize.Height - 10);
        undoPopup.IsOpen = true;
        undoTimer.Stop();
        undoTimer.Start();
    }

    void HideUndoToast()
    {
        if (undoTimer != null) undoTimer.Stop();
        if (undoPopup != null) undoPopup.IsOpen = false;
    }

    // ---------------- dragging tabs to rearrange them ----------------
    BrowserTab dragTab;
    Point dragStart;
    bool dragMoved;

    void BeginTabDrag(BrowserTab t, MouseButtonEventArgs e)
    {
        dragTab = t;
        dragMoved = false;
        dragStart = e.GetPosition(tabStrip);
    }

    void OnTabDragMove(MouseEventArgs e)
    {
        if (dragTab == null) return;
        if (e.LeftButton != MouseButtonState.Pressed) { EndTabDrag(); return; }
        bool vert = Services.Settings.Bool("verticalTabs");
        var p = e.GetPosition(tabStrip);
        double cur = vert ? p.Y : p.X;
        if (!dragMoved && Math.Abs(cur - (vert ? dragStart.Y : dragStart.X)) < 8) return;
        dragMoved = true;
        int from = tabs.IndexOf(dragTab);
        if (from < 0) { dragTab = null; return; }
        int to = 0;
        for (int i = 0; i < tabs.Count; i++)
        {
            var h = tabs[i].Header;
            if (h == null) continue;
            var pt = h.TranslatePoint(new Point(0, 0), tabStrip);
            double mid = vert ? pt.Y + h.ActualHeight / 2 : pt.X + h.ActualWidth / 2;
            if (cur > mid) to = i;
        }
        if (to == from) return;
        tabs.RemoveAt(from);
        tabs.Insert(to, dragTab);
        foreach (var x in tabs) tabStrip.Children.Remove(x.Header);
        for (int k = 0; k < tabs.Count; k++) tabStrip.Children.Insert(k, tabs[k].Header);
        tabStrip.UpdateLayout();
    }

    void EndTabDrag()
    {
        bool moved = dragMoved;
        dragTab = null;
        dragMoved = false;
        if (moved) { FitTabs(); SaveSession(); }
    }

    // ---------------- sites that keep running after their tab is closed ----------------
    readonly List<BrowserTab> heldTabs = new();

    /// Called when a tab closes. Returns true if the page was kept running (do not shut it down).
    bool TryHold(BrowserTab t)
    {
        var S = Services.Settings;
        if (!S.Bool("siteNotifications") || t.IsPrivate || t.IsPopup || t.Core == null || t.Host == null || string.IsNullOrEmpty(t.Url)) return false;
        var host = UrlResolver.HostOf(t.Url);
        if (!BackgroundSites.Matches(host, S.List("backgroundSites"))) return false;
        var dup = heldTabs.FirstOrDefault(x => BackgroundSites.SameSite(UrlResolver.HostOf(x.Url), host));
        if (dup != null) { heldTabs.Remove(dup); dup.Dispose(content); }
        t.Host.Visibility = Visibility.Collapsed;
        heldTabs.Add(t);
        return true;
    }

    BrowserTab TakeHeld(string url)
    {
        var host = UrlResolver.HostOf(url);
        var t = heldTabs.FirstOrDefault(x => BackgroundSites.SameSite(UrlResolver.HostOf(x.Url), host));
        if (t != null) heldTabs.Remove(t);
        return t;
    }

    // ---------------- pages that go fullscreen ----------------
    bool fullscreenByPage;

    /// A page (video, game, slides) asked to fill the screen: the same window goes fullscreen, like other browsers.
    public void PageFullscreenChanged(BrowserTab t, bool on)
    {
        if (t != active && !(IsSplit && (t == splitLeft || t == splitRight))) return;
        if (on)
        {
            if (!fullscreen) { fullscreenByPage = true; SetFullscreen(true); ShowExitHint(); }
        }
        else if (fullscreenByPage)
        {
            fullscreenByPage = false;
            if (fullscreen) SetFullscreen(false);
        }
    }

    void ShowExitHint()
    {
        try
        {
            var tb = new TextBlock { Text = "Press Esc to exit full screen", Foreground = Brushes.White, FontSize = 13, FontFamily = SuggestFont };
            var card = new Border { Background = new SolidColorBrush(Color.FromArgb(0xC7, 0, 0, 0)), CornerRadius = new CornerRadius(10), Padding = new Thickness(16, 9, 16, 9), Child = tb };
            card.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var pop = new Popup
            {
                AllowsTransparency = true, StaysOpen = true, Placement = PlacementMode.Relative, PlacementTarget = content, Child = card,
                HorizontalOffset = Math.Max(0, (content.ActualWidth - card.DesiredSize.Width) / 2), VerticalOffset = 28,
            };
            pop.IsOpen = true;
            var tm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            tm.Tick += (s, e) => { tm.Stop(); pop.IsOpen = false; };
            tm.Start();
        }
        catch { }
    }
}
