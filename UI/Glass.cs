// WindX² — live glass. Made by Bharath.
// Windows 11 blurs whatever is REALLY behind the dock and cards (apps, video, desktop) in real time
// using its own acrylic system backdrop — GPU composited by Windows, no screen capture, no CPU work.
// WindX² only adds a light tint + rim and clips the window to a rounded shape.
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace WindX2.UI
{
    public static class Glass
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
        [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref Margins m);
        [StructLayout(LayoutKind.Sequential)] struct Margins { public int L, R, T, B; }
        [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int x1, int y1, int x2, int y2, int w, int h);
        [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr rgn, bool redraw);
        [DllImport("user32.dll")] static extern IntPtr DefWindowProc(IntPtr h, int msg, IntPtr wp, IntPtr lp);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr wp, IntPtr lp);
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Window, object> radii = new();
        [StructLayout(LayoutKind.Sequential)] struct AccentPolicy { public int State; public int Flags; public uint Gradient; public int AnimationId; }
        [StructLayout(LayoutKind.Sequential)] struct CompositionData { public int Attribute; public IntPtr Data; public int Size; }
        [DllImport("user32.dll")] static extern int SetWindowCompositionAttribute(IntPtr h, ref CompositionData d);
        /// <summary>Acrylic that stays live while the window is unfocused (used by the dock, which never takes focus).</summary>
        static void Accent(IntPtr h, int state, uint abgr)
        {
            var a = new AccentPolicy { State = state, Flags = 2, Gradient = abgr }; int size = Marshal.SizeOf(a); IntPtr p = Marshal.AllocHGlobal(size);
            try { Marshal.StructureToPtr(a, p, false); var d = new CompositionData { Attribute = 19, Data = p, Size = size }; SetWindowCompositionAttribute(h, ref d); } finally { Marshal.FreeHGlobal(p); }
        }

        /// <summary>A normal (non-layered) borderless window with a transparent client — what the system backdrop needs.</summary>
        public static void Prepare(Window w)
        {
            w.WindowStyle = WindowStyle.None; w.AllowsTransparency = false; w.ResizeMode = ResizeMode.NoResize; w.Background = Brushes.Transparent;
            // keep our rounded clip after every move/resize
            w.LocationChanged += (s, e) => Reclip(w); w.SizeChanged += (s, e) => Reclip(w);
        }

        /// <summary>Call from SourceInitialized.</summary>
        public static void Init(Window w)
        {
            var h = new WindowInteropHelper(w).Handle; var src = HwndSource.FromHwnd(h);
            if (src?.CompositionTarget != null) src.CompositionTarget.BackgroundColor = Colors.Transparent;
            var m = new Margins { L = -1, R = -1, T = -1, B = -1 }; DwmExtendFrameIntoClientArea(h, ref m);
            int dark = 1; DwmSetWindowAttribute(h, 20, ref dark, 4);
            int none = unchecked((int)0xFFFFFFFE); DwmSetWindowAttribute(h, 34, ref none, 4); // no Windows border line
            // always draw as "active" so the acrylic stays live even though the dock never takes focus
            src?.AddHook((IntPtr hw, int msg, IntPtr wp, IntPtr lp, ref bool handled) => { if (msg == 0x0086) { handled = true; return DefWindowProc(hw, msg, new IntPtr(1), lp); } return IntPtr.Zero; });
            SendMessage(h, 0x0086, new IntPtr(1), IntPtr.Zero);
        }

        public static Brush Tint(Look l, bool card)
        {
            if (!l.Glass) return card ? l.CardSolidB : l.SolidB;
            var c = card ? l.CardTint : l.Tint; var b = new SolidColorBrush(c); b.Freeze(); return b;
        }

        /// <summary>Turn on Windows' live acrylic behind <paramref name="w"/> and clip it to a rounded rectangle.</summary>
        public static void Apply(Window w, double radiusDip, Look l, bool card)
        {
            var h = new WindowInteropHelper(w).Handle; if (h == IntPtr.Zero || w.ActualWidth < 2) return;
            if (card) { int backdrop = l.Glass ? 3 : 1; DwmSetWindowAttribute(h, 38, ref backdrop, 4); } // cards get focus: Windows 11 acrylic
            else Accent(h, l.Glass ? 4 : 0, 0x10141414u);                                              // dock never has focus: acrylic accent
            int corner = 1; DwmSetWindowAttribute(h, 33, ref corner, 4); // we clip ourselves (pill shape)
            var dpi = VisualTreeHelper.GetDpi(w);
            int pw = (int)Math.Round(w.ActualWidth * dpi.DpiScaleX), ph = (int)Math.Round(w.ActualHeight * dpi.DpiScaleY), r = (int)Math.Round(radiusDip * 2 * dpi.DpiScaleX);
            radii.AddOrUpdate(w, radiusDip);
            SetWindowRgn(h, CreateRoundRectRgn(0, 0, pw + 1, ph + 1, r, r), true); // the window owns the region afterwards
        }
        static void Reclip(Window w)
        {
            if (!radii.TryGetValue(w, out var rad)) return; var h = new WindowInteropHelper(w).Handle; if (h == IntPtr.Zero || w.ActualWidth < 2) return;
            var dpi = VisualTreeHelper.GetDpi(w); int pw = (int)Math.Round(w.ActualWidth * dpi.DpiScaleX), ph = (int)Math.Round(w.ActualHeight * dpi.DpiScaleY), r = (int)Math.Round((double)rad * 2 * dpi.DpiScaleX);
            SetWindowRgn(h, CreateRoundRectRgn(0, 0, pw + 1, ph + 1, r, r), true);
        }
    }
}
