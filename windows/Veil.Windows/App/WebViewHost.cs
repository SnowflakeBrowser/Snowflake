using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;

namespace Veil;

/// Hosts one WebView2 controller in a child window. (We own the controller so we can receive
/// AcceleratorKeyPressed for browser shortcuts, which the stock WPF control does not expose.)
public sealed class WebViewHost : HwndHost
{
    IntPtr hwnd;
    readonly TaskCompletionSource<IntPtr> created = new();
    public CoreWebView2Controller Controller;
    public Task<IntPtr> HandleReady => created.Task;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateWindowEx(int exStyle, string cls, string name, int style, int x, int y, int w, int h,
                                        IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr hwnd);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WNDCLASSEX
    {
        public int cbSize, style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra, cbWndExtra;
        public IntPtr hInstance, hIcon, hCursor, hbrBackground;
        public string lpszMenuName, lpszClassName;
        public IntPtr hIconSm;
    }
    delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassEx(ref WNDCLASSEX wc);
    [DllImport("user32.dll")] static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("gdi32.dll")] static extern IntPtr CreateSolidBrush(uint colorRef);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    static readonly WndProcDelegate DefProc = (h, m, w, l) => DefWindowProc(h, m, w, l);
    static readonly HashSet<string> registered = new();

    /// A window class whose background is the app colour, so a new tab never shows a white rectangle while the page is starting.
    static string BackgroundClass()
    {
        try
        {
            var b = System.Windows.Application.Current.TryFindResource("Bg") as System.Windows.Media.SolidColorBrush;
            if (b == null) return "static";
            uint colorRef = (uint)(b.Color.R | (b.Color.G << 8) | (b.Color.B << 16));
            var name = "SnowflakeHost_" + colorRef.ToString("X6");
            lock (registered)
            {
                if (registered.Contains(name)) return name;
                var wc = new WNDCLASSEX
                {
                    cbSize = Marshal.SizeOf(typeof(WNDCLASSEX)), hInstance = GetModuleHandle(null), lpfnWndProc = Marshal.GetFunctionPointerForDelegate(DefProc),
                    hbrBackground = CreateSolidBrush(colorRef), lpszClassName = name,
                };
                if (RegisterClassEx(ref wc) == 0) return "static";
                registered.Add(name);
                return name;
            }
        }
        catch { return "static"; }
    }

    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        const int WS_CHILD = 0x40000000, WS_VISIBLE = 0x10000000, WS_CLIPCHILDREN = 0x02000000, WS_CLIPSIBLINGS = 0x04000000;
        var module = GetModuleHandle(null);
        hwnd = CreateWindowEx(0, BackgroundClass(), "", WS_CHILD | WS_VISIBLE | WS_CLIPCHILDREN | WS_CLIPSIBLINGS, 0, 0, 0, 0,
                              hwndParent.Handle, IntPtr.Zero, module, IntPtr.Zero);
        if (hwnd == IntPtr.Zero)
            hwnd = CreateWindowEx(0, "static", "", WS_CHILD | WS_VISIBLE | WS_CLIPCHILDREN | WS_CLIPSIBLINGS, 0, 0, 0, 0,
                                  hwndParent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        created.TrySetResult(hwnd);
        return new HandleRef(this, hwnd);
    }

    protected override void DestroyWindowCore(HandleRef hwnd_)
    {
        try { Controller?.Close(); } catch { }
        Controller = null;
        DestroyWindow(hwnd_.Handle);
    }

    protected override void OnWindowPositionChanged(Rect rc)
    {
        base.OnWindowPositionChanged(rc);
        if (Controller != null)
            Controller.Bounds = new System.Drawing.Rectangle(0, 0, Math.Max(1, (int)rc.Width), Math.Max(1, (int)rc.Height));
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == UIElement.IsVisibleProperty && Controller != null) Controller.IsVisible = (bool)e.NewValue;
    }
}
