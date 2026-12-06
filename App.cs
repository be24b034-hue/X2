// WindX² — a smart dock and living notch for Windows. Made by Bharath.
using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using WindX2.Core;
using WindX2.UI;

namespace WindX2
{
    public class App : Application
    {
        static Mutex single;
        static DockWindow dock; static NotchWindow notch; static System.Windows.Forms.NotifyIcon tray;
        static DispatcherTimer clock, slow;
        static int lastBattery = -2; static bool lastCharging;

        [STAThread]
        public static void Main()
        {
            single = new Mutex(true, "WindX2.SingleInstance.Bharath", out bool first);
            if (!first) return;
            // never compete with the user's work
            try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
            AppDomain.CurrentDomain.UnhandledException += (s, e) => { try { dock?.ReleaseSpace(); } catch { } Taskbar.Restore(); Store.SaveNow(); };
            var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.DispatcherUnhandledException += (s, e) => { e.Handled = true; LogError(e.Exception); };
            app.Startup += (s, e) => Boot();
            app.Exit += (s, e) => { dock?.ReleaseSpace(); Taskbar.Restore(); Store.SaveNow(); ScreenTime.Save(); tray?.Dispose(); };
            SystemEvents.SessionEnding += (s, e) => { dock?.ReleaseSpace(); Taskbar.Restore(); Store.SaveNow(); };
            app.Run();
        }

        static void Boot()
        {
            try { BootInner(); } catch (Exception ex) { LogError(ex); }
        }
        static void BootInner()
        {
            Store.Load(); ScreenTime.Load(); Timers.Init();
            Hub.Start(); Media.Start(); _ = Radios.Refresh(); Audio.Read();
            var b = ScreenBounds(); var dpi = DpiScale();

            dock = new DockWindow(); notch = new NotchWindow();
            ApplyVisibility(); ApplyTaskbar();

            // events → UI
            Hub.SystemTick += () =>
            {
                dock?.RefreshTiles(false); dock?.RenderApps();
                if (Hub.Battery != lastBattery || Hub.Charging != lastCharging)
                {
                    if (lastBattery != -2 && Hub.Battery >= 0 && Hub.Charging != lastCharging) notch?.Charging(Hub.Charging, Hub.Battery);
                    lastBattery = Hub.Battery; lastCharging = Hub.Charging;
                }
                Taskbar.Guard();
            };
            Hub.WindowsChanged += () => dock?.RenderApps();
            Hub.FullscreenChanged += ApplyVisibility;
            Media.Changed += () => { dock?.RefreshTiles(false); notch?.Tick(); };
            Timers.Tick += () => { dock?.RefreshTiles(true); };
            Weather.Changed += () => { dock?.RefreshTiles(false); notch?.Tick(); };
            Radios.Changed += () => dock?.RefreshTiles(false);
            SystemEvents.DisplaySettingsChanged += (s, e) => { dock?.Place(); notch?.Place(); dock?.RebakeSoon(); };

            clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            clock.Tick += (s, e) => { dock?.RefreshTiles(true); notch?.Tick(); dock?.RefreshCard(); };
            clock.Start();
            slow = new DispatcherTimer { Interval = TimeSpan.FromMinutes(2) };
            slow.Tick += async (s, e) => { if (NeedsClaude()) await System.Threading.Tasks.Task.Run(ClaudeUsage.Scan); _ = Radios.Refresh(); if (++slowCount % 10 == 0) _ = Weather.Load(); Native.TrimMemory(); };
            slow.Start();
            _ = Weather.Load();
            System.Threading.Tasks.Task.Run(() => { if (NeedsClaude()) ClaudeUsage.Scan(); Ui.Post(() => dock?.RefreshTiles(false)); });

            BuildTray();
            notch.Tick(); notch.Greet();
            var shot = Environment.GetEnvironmentVariable("WINDX2_SHOT"); if (!string.IsNullOrEmpty(shot)) SelfTest.Run(shot);
            if (Environment.GetEnvironmentVariable("WINDX2_LIVE") == "1") SelfTest.Live();
            // give back startup memory once everything has settled
            var trim = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) }; trim.Tick += (s, e) => { trim.Stop(); Native.TrimMemory(); }; trim.Start();
        }
        static int slowCount;
        public static void LogError(Exception ex) { try { System.IO.Directory.CreateDirectory(Store.Dir); System.IO.File.AppendAllText(System.IO.Path.Combine(Store.Dir, "error.log"), DateTime.Now + " " + ex + Environment.NewLine); } catch { } }
        static bool NeedsClaude() => Store.S.Left.Contains("claude") || Store.S.Right.Contains("claude");

        // ---------------- helpers used by the UI ----------------
        public static Rect WorkArea() => SystemParameters.WorkArea;
        public static Rect ScreenBounds() => new(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
        public static double DpiScale()
        {
            System.Windows.Media.Visual v = dock;
            if (v != null) { var src = PresentationSource.FromVisual(v); if (src?.CompositionTarget != null) return src.CompositionTarget.TransformToDevice.M11; }
            return System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width / SystemParameters.PrimaryScreenWidth;
        }

        public static void ApplyVisibility()
        {
            bool full = Hub.Fullscreen;
            if (dock != null) { if (Store.S.DockEnabled && !full) { dock.Show(); dock.Place(); dock.RebakeSoon(); } else { dock.ReleaseSpace(); dock.Hide(); } }
            if (notch != null) { if (Store.S.NotchEnabled && Store.S.DockPosition != "top" && !full) { notch.Show(); notch.Place(); } else notch.Hide(); }
        }
        public static void ApplyTaskbar() { Taskbar.Apply(Store.S.DockEnabled ? Store.S.Taskbar : "keep"); dock?.Place(); notch?.Place(); }
        public static void ApplyLook() { CloseCard(); dock?.Build(); notch?.ApplyLook(); ApplyVisibility(); }
        public static void TickAll() { dock?.RefreshTiles(false); notch?.Tick(); }
        static void CloseCard() => DockWindow.Instance?.CloseCard();
        public static void ShowSettings() { CloseCard(); SettingsWindow.ShowOrFocus(); }
        public static void ApplyStartup()
        {
            try
            {
                using var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
                if (Store.S.StartWithWindows) k.SetValue("WindX2", $"\"{Environment.ProcessPath}\""); else k.DeleteValue("WindX2", false);
            }
            catch { }
        }
        public static void Quit() { dock?.ReleaseSpace(); Taskbar.Restore(); Store.SaveNow(); ScreenTime.Save(); tray?.Dispose(); Current.Shutdown(); }

        static void BuildTray()
        {
            tray = new System.Windows.Forms.NotifyIcon { Text = "WindX² — made by Bharath", Visible = true };
            try { tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath); } catch { }
            var m = new System.Windows.Forms.ContextMenuStrip();
            m.Items.Add("WindX² settings", null, (s, e) => ShowSettings());
            m.Items.Add("Show / hide dock", null, (s, e) => { Store.S.DockEnabled = !Store.S.DockEnabled; Store.Save(); ApplyVisibility(); ApplyTaskbar(); });
            m.Items.Add("Show / hide notch", null, (s, e) => { Store.S.NotchEnabled = !Store.S.NotchEnabled; Store.Save(); ApplyVisibility(); });
            m.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            m.Items.Add("Quit WindX² (gives the taskbar back)", null, (s, e) => Quit());
            tray.ContextMenuStrip = m;
            tray.DoubleClick += (s, e) => ShowSettings();
        }
    }
}
