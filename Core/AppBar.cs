// WindX² — reserve screen space for the dock the official Windows way (an "app bar", like the taskbar).
// Maximized apps then stop just above the dock instead of hiding behind it. Made by Bharath.
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace WindX2.Core
{
    internal class AppBar
    {
        const uint ABM_NEW = 0, ABM_REMOVE = 1, ABM_QUERYPOS = 2, ABM_SETPOS = 3;
        const int ABE_TOP = 1, ABE_BOTTOM = 3;
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);

        readonly IntPtr hwnd; readonly uint callback; bool registered;
        /// <summary>The strip Windows gave us, in physical pixels (valid while registered).</summary>
        public Native.RECT Rect;
        public bool Registered => registered;
        public event Action Changed;

        public AppBar(Window w)
        {
            hwnd = new WindowInteropHelper(w).Handle;
            callback = RegisterWindowMessage("WindX2.AppBar");
            HwndSource.FromHwnd(hwnd)?.AddHook(Hook);
        }

        Native.APPBARDATA Data() => new() { cbSize = Marshal.SizeOf<Native.APPBARDATA>(), hWnd = hwnd, uCallbackMessage = callback };

        /// <summary>Reserve <paramref name="thicknessPx"/> physical pixels along the top or bottom of the primary screen.</summary>
        public void Reserve(bool top, int thicknessPx)
        {
            if (thicknessPx <= 0) { Release(); return; }
            var d = Data();
            if (!registered) { Native.SHAppBarMessage(ABM_NEW, ref d); registered = true; }
            var mi = new Native.MONITORINFO { cbSize = Marshal.SizeOf<Native.MONITORINFO>() };
            Native.GetMonitorInfo(Native.MonitorFromWindow(hwnd, 1), ref mi);
            var m = mi.rcMonitor;
            d.uEdge = (uint)(top ? ABE_TOP : ABE_BOTTOM);
            d.rc = new Native.RECT { Left = m.Left, Right = m.Right, Top = top ? m.Top : m.Bottom - thicknessPx, Bottom = top ? m.Top + thicknessPx : m.Bottom };
            Native.SHAppBarMessage(ABM_QUERYPOS, ref d);           // Windows may move us next to other bars (e.g. a kept taskbar)
            if (top) d.rc.Bottom = d.rc.Top + thicknessPx; else d.rc.Top = d.rc.Bottom - thicknessPx;
            Native.SHAppBarMessage(ABM_SETPOS, ref d);
            Rect = d.rc;
        }

        public void Release()
        {
            if (!registered) return;
            var d = Data(); Native.SHAppBarMessage(ABM_REMOVE, ref d); registered = false;
        }

        IntPtr Hook(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool handled)
        {
            if (registered && msg == callback && wp.ToInt32() == 1 /*ABN_POSCHANGED*/) Changed?.Invoke();
            return IntPtr.Zero;
        }
    }
}
