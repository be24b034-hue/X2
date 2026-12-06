// WindX² — live system data, collected gently in the background. Made by Bharath.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;
using System.Windows;

namespace WindX2.Core
{
    public class WinInfo { public IntPtr Hwnd; public string Title; public uint Pid; public string Path; public bool Active; public bool Min; }
    public class DriveSnap { public string Name; public string Label; public long Total; public long Free; }

    /// <summary>Everything the UI shows comes from here. Updates are raised on the UI thread.</summary>
    public static class Hub
    {
        // ---- system ----
        public static double Cpu, MemPct; public static ulong MemUsed, MemTotal;
        public static int Battery = -1; public static bool Charging, OnAc = true;
        public static double NetDown, NetUp; public static readonly List<double> CpuHist = new();
        public static List<DriveSnap> Drives = new();
        public static string FgPath = "", FgTitle = ""; public static bool FgMax, Fullscreen;
        public static List<WinInfo> Windows = new();
        public static event Action SystemTick, WindowsChanged, FullscreenChanged;

        static Timer sysTimer, winTimer;
        static ulong lastIdle, lastKernel, lastUser; static long lastRx = -1, lastTx = -1; static DateTime lastNet;
        static string lastWinKey = "";
        static int selfPid = Environment.ProcessId;

        public static void Start()
        {
            sysTimer = new Timer(_ => SafeRun(SampleSystem), null, 500, 2000);
            winTimer = new Timer(_ => SafeRun(SampleWindows), null, 300, 1000);
        }

        static void SafeRun(Action a) { try { a(); } catch { } }
        static void UI(Action a) { var d = Application.Current?.Dispatcher; if (d != null) d.BeginInvoke(a); }

        static void SampleSystem()
        {
            // CPU from system idle/kernel/user times (no per-process scanning: cheap)
            if (Native.GetSystemTimes(out var i, out var k, out var u))
            {
                ulong idle = i.Value, kernel = k.Value, user = u.Value;
                if (lastKernel != 0)
                {
                    ulong total = (kernel - lastKernel) + (user - lastUser), id = idle - lastIdle;
                    if (total > 0) Cpu = Math.Clamp((1.0 - (double)id / total) * 100, 0, 100);
                }
                lastIdle = idle; lastKernel = kernel; lastUser = user;
            }
            CpuHist.Add(Cpu); if (CpuHist.Count > 60) CpuHist.RemoveAt(0);
            var m = new Native.MEMORYSTATUSEX { dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Native.MEMORYSTATUSEX>() };
            if (Native.GlobalMemoryStatusEx(ref m)) { MemTotal = m.ullTotalPhys; MemUsed = m.ullTotalPhys - m.ullAvailPhys; MemPct = m.dwMemoryLoad; }
            if (Native.GetSystemPowerStatus(out var p))
            {
                OnAc = p.ACLineStatus == 1;
                Battery = (p.BatteryFlag & 128) != 0 || p.BatteryLifePercent == 255 ? -1 : p.BatteryLifePercent;
                Charging = (p.BatteryFlag & 8) != 0 || (OnAc && Battery >= 0 && Battery < 100);
            }
            long rx = 0, tx = 0;
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                try { var st = ni.GetIPStatistics(); rx += st.BytesReceived; tx += st.BytesSent; } catch { }
            }
            double secs = Math.Max(0.5, (DateTime.UtcNow - lastNet).TotalSeconds);
            if (lastRx >= 0) { NetDown = Math.Max(0, (rx - lastRx) / secs); NetUp = Math.Max(0, (tx - lastTx) / secs); }
            lastRx = rx; lastTx = tx; lastNet = DateTime.UtcNow;
            Drives = DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed).Select(d => new DriveSnap { Name = d.Name.TrimEnd('\\'), Label = d.VolumeLabel, Total = d.TotalSize, Free = d.AvailableFreeSpace }).ToList();

            var fg = Native.GetForegroundWindow();
            Native.GetWindowThreadProcessId(fg, out uint fpid);
            FgPath = fpid == selfPid ? "" : ProcPath(fpid);
            FgTitle = Native.TitleOf(fg);
            FgMax = fpid != selfPid && Native.IsZoomed(fg);
            ScreenTime.Track(FgPath, FgTitle);
            UI(() => SystemTick?.Invoke());
        }

        static void SampleWindows()
        {
            var list = new List<WinInfo>();
            var fg = Native.GetForegroundWindow();
            Native.EnumWindows((h, _) =>
            {
                if (!Native.IsWindowVisible(h) || Native.GetWindow(h, 4) != IntPtr.Zero) return true;
                long ex = Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE).ToInt64();
                if ((ex & 0x80) != 0 && (ex & 0x40000) == 0) return true;
                if ((ex & 0x08000000) != 0 && (ex & 0x40000) == 0) return true;
                Native.DwmGetWindowAttribute(h, 14, out int cloaked, 4); if (cloaked != 0) return true;
                string title = Native.TitleOf(h); if (title.Length == 0) return true;
                Native.GetWindowThreadProcessId(h, out uint pid); if (pid == selfPid) return true;
                string cls = Native.ClassOf(h);
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd") return true;
                string path = ProcPath(pid);
                if (cls == "ApplicationFrameWindow")
                    Native.EnumChildWindows(h, (c, __) => { Native.GetWindowThreadProcessId(c, out uint cp); if (cp != pid) { pid = cp; path = ProcPath(cp); return false; } return true; }, IntPtr.Zero);
                list.Add(new WinInfo { Hwnd = h, Title = title, Pid = pid, Path = path, Active = h == fg, Min = Native.IsIconic(h) });
                return true;
            }, IntPtr.Zero);
            var key = string.Join("|", list.Select(w => $"{w.Hwnd}:{w.Active}:{w.Min}:{w.Title}"));
            if (key != lastWinKey) { lastWinKey = key; Windows = list; UI(() => WindowsChanged?.Invoke()); }

            // fullscreen: a borderless, non-maximized window covering the whole monitor (games, F11 video)
            bool full = false;
            if (fg != IntPtr.Zero)
            {
                Native.GetWindowThreadProcessId(fg, out uint fpid);
                string c = Native.ClassOf(fg);
                long style = Native.GetWindowLongPtr(fg, Native.GWL_STYLE).ToInt64();
                bool caption = (style & 0x00C00000) == 0x00C00000;
                if (fpid != selfPid && c != "Progman" && c != "WorkerW" && !caption && !Native.IsZoomed(fg) && Native.GetWindowRect(fg, out var wr))
                {
                    var mi = new Native.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<Native.MONITORINFO>() };
                    if (Native.GetMonitorInfo(Native.MonitorFromWindow(fg, 2), ref mi))
                        full = wr.Left <= mi.rcMonitor.Left && wr.Top <= mi.rcMonitor.Top && wr.Right >= mi.rcMonitor.Right && wr.Bottom >= mi.rcMonitor.Bottom;
                }
            }
            if (full != Fullscreen) { Fullscreen = full; UI(() => FullscreenChanged?.Invoke()); }
        }

        static readonly Dictionary<uint, string> pathCache = new();
        public static string ProcPath(uint pid)
        {
            lock (pathCache)
            {
                if (pathCache.TryGetValue(pid, out var c)) return c;
                string path = "";
                var hp = Native.OpenProcess(0x1000, false, pid);
                if (hp != IntPtr.Zero) { var sb = new StringBuilder(1024); int n = sb.Capacity; if (Native.QueryFullProcessImageName(hp, 0, sb, ref n)) path = sb.ToString(); Native.CloseHandle(hp); }
                if (pathCache.Count > 400) pathCache.Clear();
                pathCache[pid] = path; return path;
            }
        }

        // ---- window actions ----
        public static void Activate(IntPtr h)
        {
            if (Native.GetForegroundWindow() == h && !Native.IsIconic(h)) { Native.ShowWindow(h, 6); return; }
            if (Native.IsIconic(h)) Native.ShowWindow(h, 9);
            Native.keybd_event(0x12, 0, 1, UIntPtr.Zero); Native.keybd_event(0x12, 0, 3, UIntPtr.Zero);
            Native.SetForegroundWindow(h);
        }
        public static void CloseWindow(IntPtr h) => Native.PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero);
        public static void Launch(string target, string args = null)
        {
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true, Arguments = args ?? "" }); } catch { }
        }
    }
}
