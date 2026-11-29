using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Veil;

/// Custom title bar: the tabs sit in the title bar and the window buttons (minimize, maximize, close) are in the top-right corner.
public sealed partial class MainWindow
{
    TextBlock maxGlyph;

    Border CaptionButton(string glyph, string tip, Action click, bool isClose, bool isMax)
    {
        var tb = new TextBlock { Text = glyph, FontFamily = IconFont, FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "Text");
        if (isMax) maxGlyph = tb;
        var bd = new Border { Width = 46, Height = 32, Background = Brushes.Transparent, Child = tb, ToolTip = tip };
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(bd, true);
        bd.MouseEnter += (s, e) =>
        {
            if (isClose) { bd.Background = new SolidColorBrush(Color.FromRgb(0xE8, 0x11, 0x23)); tb.Foreground = Brushes.White; }
            else bd.SetResourceReference(Border.BackgroundProperty, "TabHover");
        };
        bd.MouseLeave += (s, e) =>
        {
            bd.Background = Brushes.Transparent;
            tb.SetResourceReference(TextBlock.ForegroundProperty, "Text");
        };
        bd.MouseLeftButtonUp += (s, e) => click();
        return bd;
    }

    void UpdateCaptionButtons()
    {
        if (maxGlyph != null) maxGlyph.Text = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }

    /// A maximized window without a system title bar sticks out past the screen edges; pull the content back in.
    void FixMaximizedInset()
    {
        if (fullscreen || WindowState != WindowState.Maximized) { rootGrid.Margin = new Thickness(0); return; }
        rootGrid.Margin = TitleBar.MaximizedOverhang(this);
    }
}
