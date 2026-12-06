// WindX² — developer self-test: WINDX2_SHOT=<folder> renders each surface to PNG, logs memory, then quits.
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WindX2.UI;

namespace WindX2.Core
{
    static class SelfTest
    {
        public static bool Active;
        /// <summary>WINDX2_LIVE=1: open a card for a few seconds so the real screen (with the live blur) can be captured, then quit.</summary>
        public static async void Live()
        {
            Active = true;
            await Task.Delay(4000);
            await Task.Delay(1000);
            var t = Tiles.Make("screentime"); t.Setup(40); DockWindow.Instance.ToggleCard(t, DockWindow.Instance.Content as FrameworkElement);
            await Task.Delay(9000); DockWindow.Instance.CloseCard(); await Task.Delay(2000);
            var p = Process.GetCurrentProcess(); p.Refresh(); File.WriteAllText(Path.Combine(Store.Dir, "mem.txt"), $"workingSet={p.WorkingSet64 / 1048576}MB private={p.PrivateMemorySize64 / 1048576}MB");
            App.Quit();
        }

        public static async void Run(string dir)
        {
            Directory.CreateDirectory(dir);
            var log = new System.Text.StringBuilder();
            async Task Wait(int ms) => await Task.Delay(ms);
            void Shot(Visual v, string name)
            {
                try
                {
                    if (v is not FrameworkElement fe || fe.ActualWidth < 1) { log.AppendLine($"{name}: not visible"); return; }
                    var rtb = new RenderTargetBitmap((int)Math.Ceiling(fe.ActualWidth * 1.25), (int)Math.Ceiling(fe.ActualHeight * 1.25), 120, 120, PixelFormats.Pbgra32);
                    var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) { dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(60, 60, 70)), null, new Rect(0, 0, fe.ActualWidth, fe.ActualHeight)); dc.DrawRectangle(new VisualBrush(fe), null, new Rect(0, 0, fe.ActualWidth, fe.ActualHeight)); }
                    rtb.Render(dv);
                    var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
                    using var fs = File.Create(Path.Combine(dir, name + ".png")); enc.Save(fs);
                }
                catch (Exception e) { log.AppendLine($"{name}: {e.Message}"); }
            }
            string Mem() { var p = Process.GetCurrentProcess(); p.Refresh(); return $"workingSet={p.WorkingSet64 / 1048576}MB private={p.PrivateMemorySize64 / 1048576}MB threads={p.Threads.Count}"; }

            await Wait(6000);
            log.AppendLine("startup " + Mem());
            Shot(DockWindow.Instance.Content as Visual, "dock-" + Store.S.Look);
            foreach (var look in new[] { "ios", "glass", "midnight", "black", "white", "liquid" })
            {
                Store.S.Look = look; App.ApplyLook(); await Wait(900);
                Shot(DockWindow.Instance.Content as Visual, "dock-" + look);
            }
            Shot(NotchWindow.Instance.Content as Visual, "notch-collapsed");
            NotchWindow.Instance.GetType().GetMethod("SetState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(NotchWindow.Instance, new object[] { "expanded" });
            await Wait(1200); Shot(NotchWindow.Instance.Content as Visual, "notch-expanded");
            NotchWindow.Instance.GetType().GetMethod("SetState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(NotchWindow.Instance, new object[] { "collapsed" });
            foreach (var id in new[] { "screentime", "nowplaying", "toggles", "stats", "pomodoro", "claude" })
            {
                var t = Tiles.Make(id); t.Setup(40);
                // open the card anchored to the dock itself
                DockWindow.Instance.ToggleCard(t, DockWindow.Instance.Content as FrameworkElement); await Wait(900);
                foreach (Window w in Application.Current.Windows) if (w is CardWindow) Shot(w.Content as Visual, "card-" + id);
                DockWindow.Instance.CloseCard(); await Wait(300);
            }
            await Wait(4000); Native.TrimMemory(); await Wait(2000);
            log.AppendLine("settled " + Mem());
            File.WriteAllText(Path.Combine(dir, "log.txt"), log.ToString());
            App.Quit();
        }
    }
}
